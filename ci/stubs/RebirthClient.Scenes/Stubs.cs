using System;
using RebirthCommon.Engine;
using RebirthCommon.Engine.Drums;
using RebirthCommon.Engine.Events;
using RebirthCommon.Input;

namespace RebirthClient.Gameplay.Controllers
{
    public class PlayerController : UnityEngine.Object
    {
        public PlayerController(IntPtr pointer) : base(pointer)
        {
        }

        public virtual void GameplayUpdate()
        {
        }

        public virtual void QueueInput(ref GameInput input)
        {
        }
    }

    public class HighwayController : PlayerController
    {
        public HighwayController(IntPtr pointer) : base(pointer)
        {
        }

        public EngineConfig EngineConfig => null;

        public override void GameplayUpdate()
        {
        }
    }

    public class FourLaneDrumsController : HighwayController
    {
        public FourLaneDrumsController(IntPtr pointer) : base(pointer)
        {
        }

        public Engine<DrumNoteGroup, DrumTrack, DrumsEngineEvents> _engine => null;

        public DrumTrack _noteTrack => null;

        public void Initialize()
        {
        }

        public override void QueueInput(ref GameInput input)
        {
        }
    }
}
