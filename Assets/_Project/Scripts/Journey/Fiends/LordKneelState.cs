namespace SonKandil.Journey
{
    /// <summary>On one knee and beyond harm, then up again with a roar that opens the next phase.</summary>
    public sealed class LordKneelState : FiendState
    {
        private readonly LordMind _lord;
        private bool _roared;
        public LordKneelState(Fiend me, LordMind lord) : base(me) => _lord = lord;
        public override string Name => "Diz çöküş";

        public override void Enter()
        {
            _roared = false;
            Me.Stop();
            Me.Health.Invulnerable = true;
            Me.View.Hold(_lord.Data.kneelFrame);
            Me.Voice(Data.hurtCue);
        }

        public override void Tick(float dt)
        {
            if (!_roared && Elapsed >= _lord.Data.kneelSeconds)
            {
                _roared = true;
                Me.View.Hold(_lord.Data.roarFrame);
                Me.Voice(Data.alertCue);
                _lord.Roar();
            }
            if (Elapsed >= _lord.Data.kneelSeconds + _lord.Data.roarSeconds) Me.Machine.ChangeState(Me.Chase);
        }

        public override void Exit()
        {
            Me.Health.Invulnerable = false;
            Me.View.Release();
        }
    }
}
