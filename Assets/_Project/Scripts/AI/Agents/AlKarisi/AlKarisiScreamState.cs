using SonKandil.Core.Noise;

namespace SonKandil.AI.Agents.AlKarisi
{
    /// <summary>
    /// Caught: a shriek that alarms every hunter within earshot (a Scream noise event: the
    /// Gulyabani hears it and goes for the player), then it flees.
    /// </summary>
    public sealed class AlKarisiScreamState : AlKarisiState
    {
        private float _timer;

        public AlKarisiScreamState(AlKarisiBrain brain) : base(brain) { }
        public override string Name => "Scream";

        public override void Enter()
        {
            Motor.Stop();
            _timer = 0f;
            Brain.Sprite.SpeedFactor = 1f;
            Brain.Sprite.Play(Data.screamFrames, 1f, loop: true);
            Brain.RaiseNoise(NoiseType.Scream, Data.screamRadius);
            Brain.PlaySound(Data.screamCue);
        }

        public override void Tick(float dt)
        {
            if (Brain.Player != null) Motor.FaceTowards(Brain.Player.position);
            _timer += dt;
            if (_timer >= Data.screamDuration) Brain.Machine.ChangeState(Brain.Flee);
        }
    }
}
