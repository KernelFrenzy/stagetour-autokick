using System;
using BepInEx;
using BepInEx.Configuration;
using BepInEx.Logging;
using BepInEx.Unity.IL2CPP;
using HarmonyLib;
using UnityEngine.InputSystem;

namespace StageTourAutoKick;

[BepInPlugin(Guid, Name, Version)]
public sealed class Plugin : BasePlugin
{
    public const string Guid = "local.stagetour.autokick";
    public const string Name = "Stage Tour Auto Kick";
    public const string Version = BuildInfo.Version;

    internal static new ManualLogSource Log;
    internal static new ConfigFile Config;

    internal static ConfigEntry<bool> AutoKickEnabled;
    internal static ConfigEntry<int> TriggerLeadMs;
    internal static ConfigEntry<int> MaxLateMs;
    internal static ConfigEntry<string> ToggleKey;
    internal static ConfigEntry<bool> LogKickEvents;

    private Harmony _harmony;

    public override void Load()
    {
        Log = base.Log;
        Config = base.Config;
        Log.LogInfo($"{Name} {Version} starting from {typeof(Plugin).Assembly.Location}");

        AutoKickEnabled = Config.Bind("General", "AutoKick", true,
            new ConfigDescription(
                "Automatically hit kick-drum notes. Turn off to practice the kick pedal yourself. Toggle in game with the hotkey (default F8).",
                null,
                "ModSettings.PauseMenu"));

        TriggerLeadMs = Config.Bind("General", "TriggerLeadMs", 8,
            new ConfigDescription(
                "How many milliseconds before a kick note the auto-kick fires (0-50).",
                new AcceptableValueRange<int>(0, 50),
                "ModSettings.PauseMenu"));

        MaxLateMs = Config.Bind("General", "MaxLateMs", 70,
            new ConfigDescription(
                "If a frame hitch makes the auto-kick late, it gives up on a kick note later than this many milliseconds (0-100).",
                new AcceptableValueRange<int>(0, 100)));

        ToggleKey = Config.Bind("General", "ToggleKey", "F8",
            new ConfigDescription(
                "Input System key that turns the auto-kick on/off in game (for example F8).",
                null,
                "ModSettings.Key"));

        LogKickEvents = Config.Bind("Debug", "LogKickEvents", false,
            "Log every kick note the Auto Kick hits, plus its timing, to the BepInEx log.");

        _harmony = new Harmony(Guid);
        // Resolve the patch classes inside the try as well: if a game interop type
        // cannot be loaded, report it here instead of aborting the whole plugin load.
        TryPatch(() => typeof(GameplayUpdatePatch));
        TryPatch(() => typeof(DrumsInitializePatch));
        TryPatch(() => typeof(QueueInputPatch));
        TryPatch(() => typeof(InputUpdateHook));

        Log.LogInfo($"{Name} {Version} loaded. Auto kick is {(AutoKickEnabled.Value ? "ON" : "OFF")}. " +
                    $"Press {ToggleKey.Value} in game to toggle.");
    }

    private void TryPatch(Func<Type> resolvePatchClass)
    {
        try
        {
            var patchClass = resolvePatchClass();
            _harmony.CreateClassProcessor(patchClass).Patch();
            Log.LogInfo($"Installed patches from {patchClass.Name}");
        }
        catch (Exception e)
        {
            Log.LogError($"Could not install a patch class: {e}");
        }
    }

    public override bool Unload()
    {
        try { _harmony?.UnpatchSelf(); } catch { }
        return true;
    }

    internal static void Toggle()
    {
        AutoKickEnabled.Value = !AutoKickEnabled.Value;
        Config.Save();
        Log.LogInfo($"Auto kick {(AutoKickEnabled.Value ? "ON" : "OFF")} (hotkey).");
    }

    internal static void SaveConfigQuietly()
    {
        try { Config.Save(); } catch { }
    }
}

/// <summary>
/// F8 hotkey. Checked from InputManager.OnAfterInputUpdate (works in menus and pause)
/// and also from the gameplay update patch as a fallback. The frame guard prevents
/// the same key press from toggling twice.
/// </summary>
internal static class Hotkey
{
    private static int _lastFrame = -1;

    internal static void Check()
    {
        try
        {
            // Harmony may call us more than once inside the same Unity frame.
            if (UnityEngine.Time.frameCount == _lastFrame) return;

            var keyboard = Keyboard.current;
            if (keyboard == null) return;

            var name = Plugin.ToggleKey.Value?.Trim();
            if (string.IsNullOrEmpty(name) || !Enum.TryParse<Key>(name, true, out var key) || key == Key.None) return;

            var control = keyboard[key];
            if (control == null || !control.wasPressedThisFrame) return;

            _lastFrame = UnityEngine.Time.frameCount;
            Plugin.Toggle();
        }
        catch (Exception e)
        {
            KickAssist.ReportError("hotkey check", e);
        }
    }
}

[HarmonyPatch(typeof(RebirthClient.Common.Input.InputManager), nameof(RebirthClient.Common.Input.InputManager.OnAfterInputUpdate))]
internal static class InputUpdateHook
{
    private static void Postfix()
    {
        Hotkey.Check();
        KickAssist.TickRegistered();
    }
}
