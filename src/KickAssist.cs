using System;
using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using Il2CppInterop.Runtime;
using RebirthClient.Gameplay.Controllers;
using RebirthCommon.Engine;
using RebirthCommon.Engine.Drums;
using RebirthCommon.Engine.Events;
using RebirthCommon.Input;
using RebirthCommon.Parsing;
using RebirthCommon.Parsing.Drums;

namespace StageTourAutoKick;

/// <summary>
/// Hook A: game logic update for the highway controller. This is where the engine
/// usually advances the song, so an input queued in the prefix is handled this frame.
/// </summary>
[HarmonyPatch(typeof(HighwayController), nameof(HighwayController.GameplayUpdate))]
internal static class GameplayUpdatePatch
{
    private static void Prefix(HighwayController __instance)
    {
        Hotkey.Check();
        KickAssist.TickIfDrums(__instance);
    }
}

[HarmonyPatch(typeof(FourLaneDrumsController), nameof(FourLaneDrumsController.Initialize))]
internal static class DrumsInitializePatch
{
    private static void Postfix(FourLaneDrumsController __instance)
    {
        KickAssist.Register(__instance);
    }
}

[HarmonyPatch(typeof(FourLaneDrumsController), nameof(FourLaneDrumsController.QueueInput))]
internal static class QueueInputPatch
{
    // While the auto-kick is on, ignore real kick inputs so a stray pedal/kick press
    // cannot double-hit or overhit the automatically played kick note.
    private static bool Prefix(FourLaneDrumsController __instance, ref GameInput __0)
    {
        try
        {
            if (KickAssist.Injecting) return true;
            if (!Plugin.AutoKickEnabled.Value) return true;
            if (__0.Action != (int)DrumsAction.Kick) return true;
            if (!KickAssist.IsEligible(__instance)) return true;
            return false;
        }
        catch (Exception e)
        {
            KickAssist.ReportError("queue input", e);
            return true;
        }
    }
}

internal static class KickAssist
{
    private sealed class State
    {
        public IntPtr Engine;
        public IntPtr Track;
        public bool KickDown;
        public bool WasEnabled;
        public bool SummaryLogged;
        public bool MissingLogged;
        public int LastTickFrame = -1;
        public float LastHeartbeatRealtime = -100f;
        public long LastTimeUs = long.MinValue;
        public readonly HashSet<int> Fired = new();
    }

    private static readonly Dictionary<IntPtr, State> States = new();
    private static readonly Dictionary<IntPtr, FourLaneDrumsController> Controllers = new();
    private static long _lastErrorFrame = -100000;
    private static int _errorsLogged;

    [ThreadStatic]
    private static bool _injecting;

    internal static bool Injecting
    {
        get => _injecting;
    }

    internal static bool IsEligible(FourLaneDrumsController controller)
    {
        if (controller == null) return false;
        var config = controller.EngineConfig;
        if (config == null) return false;
        // Never touch bots, replays, or other network players' engines.
        return !config.IsBot && !config.IsReplay && !config.IsRemotePlayer;
    }

    internal static void Register(FourLaneDrumsController controller)
    {
        if (controller == null) return;
        try
        {
            Controllers[controller.Pointer] = controller;
            Plugin.Log.LogInfo("[AutoKick] drum controller initialized");
        }
        catch (Exception e)
        {
            ReportError("register", e);
        }
    }

    internal static void Unregister(FourLaneDrumsController controller)
    {
        if (controller == null) return;
        try
        {
            var key = controller.Pointer;
            Controllers.Remove(key);
            States.Remove(key);
        }
        catch (Exception e)
        {
            ReportError("unregister", e);
        }
    }

    // Driven from InputManager.OnAfterInputUpdate (every frame, for every registered
    // drum controller), independent of how the game updates PlayerControllers.
    internal static void TickRegistered()
    {
        if (Controllers.Count == 0) return;
        List<KeyValuePair<IntPtr, FourLaneDrumsController>> snapshot;
        try { snapshot = new List<KeyValuePair<IntPtr, FourLaneDrumsController>>(Controllers); }
        catch (Exception e) { ReportError("controller list", e); return; }

        foreach (var pair in snapshot)
        {
            try
            {
                Tick(pair.Value);
            }
            catch (Exception e)
            {
                // A destroyed controller wrapper can throw; drop it from the registry
                // and keep ticking the remaining players.
                ReportError("registered tick", e);
                Controllers.Remove(pair.Key);
                States.Remove(pair.Key);
            }
        }
    }

    internal static void TickIfDrums(PlayerController controller)
    {
        try
        {
            // Plain managed type test; does not touch IL2CPP class metadata.
            if (controller is FourLaneDrumsController drums) Tick(drums);
        }
        catch (Exception e)
        {
            ReportError("controller update", e);
        }
    }

    internal static unsafe void Tick(FourLaneDrumsController controller)
    {
        if (controller == null) return;

        var key = controller.Pointer;
        if (!States.TryGetValue(key, out var state))
            States[key] = state = new State();

        // Hook A and Hook B can both fire in the same frame; only tick once.
        int frame = UnityEngine.Time.frameCount;
        if (state.LastTickFrame == frame) return;
        state.LastTickFrame = frame;

        var engine = controller._engine;
        var track = controller._noteTrack;
        if (engine == null || track == null)
        {
            LogMissing(state, engine == null ? "engine" : "note track");
            return;
        }

        var config = controller.EngineConfig;
        if (config == null)
        {
            LogMissing(state, "engine config");
            return;
        }
        if (config.IsBot || config.IsReplay || config.IsRemotePlayer) return;

        bool firstSeen = state.Engine != engine.Pointer || state.Track != track.Pointer;
        if (firstSeen)
        {
            // New song/engine (or a recycled controller object).
            state.Engine = engine.Pointer;
            state.Track = track.Pointer;
            state.KickDown = false;
            state.WasEnabled = false;
            state.SummaryLogged = false;
            state.MissingLogged = false;
            state.LastHeartbeatRealtime = -100f;
            state.LastTimeUs = long.MinValue;
            state.Fired.Clear();
        }

        long nowUs = engine.CurrentTime.Microseconds.Value;

        var notes = track.Notes;
        if (notes == null) return;
        int length = notes.Length;
        if (!NotesAccessor.TryRead(notes.Pointer, length, out long* times, out DrumNoteGroup* elements))
        {
            LogMissing(state, "note data");
            return;
        }
        if (!state.SummaryLogged && length > 0)
        {
            state.SummaryLogged = true;
            LogTrackSummary(controller, length, times, elements, nowUs);
        }

        // Rewinds / practice loops move the song clock backwards.
        if (state.LastTimeUs != long.MinValue && nowUs < state.LastTimeUs - 20_000L)
        {
            if (state.KickDown)
            {
                SendKick(controller, nowUs, false);
                state.KickDown = false;
            }
            state.Fired.Clear();
        }
        state.LastTimeUs = nowUs;

        bool enabled = Plugin.AutoKickEnabled.Value;

        if (Plugin.LogKickEvents.Value && UnityEngine.Time.realtimeSinceStartup - state.LastHeartbeatRealtime >= 2f)
        {
            state.LastHeartbeatRealtime = UnityEngine.Time.realtimeSinceStartup;
            int nextIndex = LowerBound(times, length, nowUs);
            long nextUs = nextIndex < length ? times[nextIndex] : -1;
            Plugin.Log.LogInfo(
                $"[AutoKick] tick: engine time {nowUs / 1000.0:F0} ms, notes {length}, " +
                $"next #{nextIndex} at {nextUs / 1000.0:F1} ms, on={enabled}, fired={state.Fired.Count}");
        }

        if (!enabled)
        {
            if (state.KickDown || state.WasEnabled)
            {
                SendKick(controller, nowUs, false);
                state.KickDown = false;
            }
            state.WasEnabled = false;
            return;
        }

        if (!state.WasEnabled)
        {
            // Clear any kick press the engine still remembers from before the toggle.
            SendKick(controller, nowUs, false);
            state.KickDown = false;
            state.WasEnabled = true;
        }

        if (length <= 0) return;

        long leadUs = Math.Clamp(Plugin.TriggerLeadMs.Value, 0, 50) * 1000L;
        long lateUs = Math.Clamp(Plugin.MaxLateMs.Value, 0, 100) * 1000L;

        // Finish the previous pulse first so every note gets its own press edge.
        if (state.KickDown)
        {
            SendKick(controller, nowUs, false);
            state.KickDown = false;
        }

        // Ignore notes older than this window; scan forward to the due range.
        const long SearchBackUs = 100_000L;
        int start = LowerBound(times, length, nowUs - SearchBackUs);

        for (int i = start; i < length; i++)
        {
            long noteTime = times[i];
            if (noteTime > nowUs + leadUs) break;

            var lanes = elements[i].Lanes;
            if ((lanes & DrumLaneMask.Kick) == 0) continue;
            if (!state.Fired.Add(i)) continue;

            if (noteTime < nowUs - lateUs)
            {
                // Too late after a hitch; don't fire into a note that is already gone.
                if (Plugin.LogKickEvents.Value)
                    Plugin.Log.LogInfo($"[AutoKick] skipped late note {i} at {noteTime / 1000.0:F1} ms (now {nowUs / 1000.0:F1} ms)");
                continue;
            }

            SendKick(controller, nowUs, true);
            state.KickDown = true;

            if (Plugin.LogKickEvents.Value)
                Plugin.Log.LogInfo($"[AutoKick] hit note {i} at {noteTime / 1000.0:F1} ms, " +
                                   $"input {nowUs / 1000.0:F1} ms ({(nowUs - noteTime) / 1000.0:+0.0;-0.0} ms), lanes {lanes}");

            // One pulse per frame keeps press/release edges simple.
            break;
        }
    }

    private static void LogMissing(State state, string what)
    {
        if (state.MissingLogged) return;
        state.MissingLogged = true;
        Plugin.Log.LogInfo($"[AutoKick] drum controller update seen, but its {what} is not ready yet");
    }

    private static unsafe void LogTrackSummary(FourLaneDrumsController controller, int total, long* times,
        DrumNoteGroup* elements, long nowUs)
    {
        try
        {
            int kicks = 0;
            for (int i = 0; i < total; i++)
                if ((elements[i].Lanes & DrumLaneMask.Kick) != 0) kicks++;

            long firstUs = total > 0 ? times[0] : 0;
            long lastUs = total > 0 ? times[total - 1] : 0;
            var config = controller.EngineConfig;
            Plugin.Log.LogInfo($"[AutoKick] tracking drum controller: {total} notes, {kicks} kick notes, " +
                               $"note times {firstUs / 1000.0:F0}-{lastUs / 1000.0:F0} ms, " +
                               $"engine time {nowUs / 1000.0:F0} ms, mode {config?.GameType}/{config?.GameMode}");
        }
        catch (Exception e)
        {
            ReportError("track summary", e);
        }
    }

    private static unsafe int LowerBound(long* times, int length, long targetUs)
    {
        int lo = 0, hi = length;
        while (lo < hi)
        {
            int mid = lo + ((hi - lo) >> 1);
            if (times[mid] < targetUs) lo = mid + 1;
            else hi = mid;
        }
        return lo;
    }

    /// <summary>
    /// Reads TimedCollection&lt;T&gt;'s native arrays directly from its backing fields.
    /// The generated GetMicroseconds/GetElement interop methods return by ref through
    /// il2cpp_runtime_invoke and gave garbage values here.
    /// </summary>
    private static class NotesAccessor
    {
        private static bool _initialized;
        private static bool _ok;
        private static uint _timesOffset;
        private static uint _elementsOffset;
        private static uint _lengthOffset;

        private static void Init()
        {
            try
            {
                var type = typeof(TimedCollection<DrumNoteGroup>);
                const BindingFlags flags = BindingFlags.NonPublic | BindingFlags.Static;
                var fTimes = type.GetField("NativeFieldInfoPtr__Microseconds_k__BackingField", flags);
                var fElements = type.GetField("NativeFieldInfoPtr__Elements_k__BackingField", flags);
                var fLength = type.GetField("NativeFieldInfoPtr__Length_k__BackingField", flags);
                var pTimes = fTimes?.GetValue(null);
                var pElements = fElements?.GetValue(null);
                var pLength = fLength?.GetValue(null);
                if (pTimes is IntPtr ft && ft != IntPtr.Zero &&
                    pElements is IntPtr fe && fe != IntPtr.Zero &&
                    pLength is IntPtr fl && fl != IntPtr.Zero)
                {
                    _timesOffset = IL2CPP.il2cpp_field_get_offset(ft);
                    _elementsOffset = IL2CPP.il2cpp_field_get_offset(fe);
                    _lengthOffset = IL2CPP.il2cpp_field_get_offset(fl);
                    _ok = true;
                    Plugin.Log.LogInfo($"[AutoKick] note field offsets: times={_timesOffset}, elements={_elementsOffset}, length={_lengthOffset}");
                }
                else
                {
                    Plugin.Log.LogError("[AutoKick] could not resolve TimedCollection field metadata");
                }
            }
            catch (Exception e)
            {
                Plugin.Log.LogError($"[AutoKick] note accessor init failed: {e}");
            }
        }

        internal static unsafe bool TryRead(IntPtr notesPointer, int length, out long* times, out DrumNoteGroup* elements)
        {
            times = null;
            elements = null;
            if (!_initialized)
            {
                _initialized = true;
                Init();
            }
            if (!_ok || notesPointer == IntPtr.Zero || length < 0 || length > 1_000_000) return false;
            byte* obj = (byte*)notesPointer;
            times = *(long**)(obj + _timesOffset);
            elements = *(DrumNoteGroup**)(obj + _elementsOffset);
            if ((ulong)times < 0x10000UL || (ulong)elements < 0x10000UL) return false;
            return true;
        }
    }

    private static void SendKick(FourLaneDrumsController controller, long timeUs, bool pressed)
    {
        var input = new GameInput(Microseconds.FromMicroseconds(timeUs), (int)DrumsAction.Kick, pressed);
        _injecting = true;
        try
        {
            controller.QueueInput(ref input);
        }
        finally
        {
            _injecting = false;
        }
    }

    internal static void ReportError(string where, Exception e)
    {
        // Never let a per-frame problem flood the log.
        int frame = UnityEngine.Time.frameCount;
        if (frame - _lastErrorFrame < 300 && _errorsLogged >= 3) return;
        _lastErrorFrame = frame;
        _errorsLogged++;
        Plugin.Log.LogError($"[AutoKick] {where}: {e}");
    }
}
