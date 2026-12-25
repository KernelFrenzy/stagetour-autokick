using System;
using System.Runtime.InteropServices;
using Il2CppInterop.Runtime.InteropTypes;

namespace RebirthCommon.Parsing
{
    [StructLayout(LayoutKind.Explicit, Size = 8)]
    public struct Microseconds
    {
        [FieldOffset(0)]
        public long _Value_k__BackingField;

        public long Value => _Value_k__BackingField;

        public static Microseconds FromMicroseconds(long microseconds) => new Microseconds { _Value_k__BackingField = microseconds };
    }

    [StructLayout(LayoutKind.Explicit, Size = 16)]
    public struct ChartTime
    {
        [FieldOffset(0)]
        public long Ticks;

        [FieldOffset(8)]
        public Microseconds Microseconds;
    }

    public class TimedCollection<T> : Il2CppObjectBase where T : new()
    {
        public TimedCollection(IntPtr pointer) : base(pointer)
        {
        }

        public int Length => 0;
    }
}

namespace RebirthCommon.Parsing.Drums
{
    [Flags]
    public enum DrumLaneMask : byte
    {
        None = 0,
        Kick = 1,
        Snare = 2,
        YellowPad = 4,
        BluePad = 8,
        GreenPad = 0x10,
        YellowCymbal = 0x20,
        BlueCymbal = 0x40,
        GreenCymbal = 0x80
    }
}

namespace RebirthCommon.Engine.Drums
{
    [StructLayout(LayoutKind.Explicit, Size = 12)]
    public struct DrumNoteGroup
    {
        [FieldOffset(0)]
        public RebirthCommon.Parsing.Drums.DrumLaneMask Lanes;

        [FieldOffset(1)]
        public byte Dynamics;

        [FieldOffset(2)]
        public RebirthCommon.Parsing.Drums.DrumLaneMask Flam;

        [FieldOffset(3)]
        public RebirthCommon.Parsing.Drums.DrumLaneMask Activation;

        [FieldOffset(4)]
        public int OverdriveIndex;

        [FieldOffset(8)]
        public int SoloIndex;
    }

    public class DrumTrack : Il2CppObjectBase
    {
        public DrumTrack(IntPtr pointer) : base(pointer)
        {
        }

        public RebirthCommon.Parsing.TimedCollection<DrumNoteGroup> Notes => null;
    }
}

namespace RebirthCommon.Engine.Events
{
    public class DrumsEngineEvents : Il2CppObjectBase
    {
        public DrumsEngineEvents(IntPtr pointer) : base(pointer)
        {
        }
    }
}

namespace RebirthCommon.Info
{
    public enum GameplayType : byte
    {
        Quickplay,
        Practice,
        Campaign,
        Karaoke
    }

    public enum GameplayMode : byte
    {
        Standard,
        Judgements
    }
}

namespace RebirthCommon.Engine
{
    public class Engine<TNote, TTrack, TEngineEvents> : Il2CppObjectBase
    {
        public Engine(IntPtr pointer) : base(pointer)
        {
        }

        public RebirthCommon.Parsing.ChartTime CurrentTime => default;
    }

    public class EngineConfig : Il2CppObjectBase
    {
        public EngineConfig(IntPtr pointer) : base(pointer)
        {
        }

        public bool IsBot => false;

        public bool IsReplay => false;

        public bool IsRemotePlayer => false;

        public RebirthCommon.Info.GameplayType GameType => default;

        public RebirthCommon.Info.GameplayMode GameMode => default;
    }
}

namespace RebirthCommon.Input
{
    public enum DrumsAction : byte
    {
        Kick,
        RedPad,
        YellowPad,
        BluePad,
        GreenPad,
        YellowCymbal,
        BlueCymbal,
        GreenCymbal
    }

    [StructLayout(LayoutKind.Explicit, Size = 16)]
    public struct GameInput
    {
        [FieldOffset(0)]
        public RebirthCommon.Parsing.Microseconds Time;

        [FieldOffset(8)]
        public int Action;

        [FieldOffset(12)]
        public float Value;

        public GameInput(RebirthCommon.Parsing.Microseconds time, int action, bool pressed)
        {
            Time = time;
            Action = action;
            Value = pressed ? 1f : 0f;
        }
    }
}
