namespace SonKandil.AI.Agents.Tepegoz
{
    /// <summary>
    /// Shot in the eye enough times: it drops to one knee clutching its face. A window for the player
    /// (and the guards) to pour fire into it, and a visible reward for aiming at the weak point.
    /// </summary>
    public sealed class TepegozStaggerState : TepegozState
    {
        private float _timer;

        public TepegozStaggerState(TepegozBrain brain) : base(brain) { }
        public override string Name => "Stagger";

        public override void Enter()
        {
            Motor.Stop();
            _timer = 0f;
            Brain.Sprite.SpeedFactor = 1f;
            Brain.Sprite.Play(Data.staggerFrames, 1f, loop: true);
            Brain.PlaySound(Data.roarCue, 1f);
        }

        public override void Tick(float dt)
        {
            _timer += dt;
            if (_timer >= Data.staggerDuration) Brain.Machine.ChangeState(Brain.AtGate ? Brain.Smash : Brain.Approach);
        }
    }
}
