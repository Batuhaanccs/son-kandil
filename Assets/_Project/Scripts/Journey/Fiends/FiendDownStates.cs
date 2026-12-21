using UnityEngine;

namespace SonKandil.Journey
{
    /// <summary>Interrupted for a moment by a heavy blow.</summary>
    public sealed class FiendFlinchState : FiendState
    {
        public FiendFlinchState(Fiend me) : base(me) { }
        public override string Name => "Sarsılma";
        public override void Enter() { Me.Stop(); Me.View.Hold(Data.hurtFrame); }
        public override void Tick(float dt)
        {
            if (Elapsed >= .32f) Me.Machine.ChangeState(Me.Chase);
        }
        public override void Exit() => Me.View.Release();
    }

    /// <summary>Badly hurt: reels with a glowing outline. A yatagan blow finishes it and restores health.</summary>
    public sealed class FiendReelState : FiendState
    {
        public FiendReelState(Fiend me) : base(me) { }
        public override string Name => "Sersem";
        public override void Enter()
        {
            Me.Stop();
            Me.View.Hold(Data.hurtFrame);
            Me.View.Glow(true);
        }
        public override void Tick(float dt)
        {
            if (Elapsed >= Data.reelSeconds) Me.Machine.ChangeState(Me.Chase);
        }
        public override void Exit()
        {
            Me.View.Glow(false);
            Me.View.Release();
        }
    }

    /// <summary>Falls, lies for a while, then burns away.</summary>
    public sealed class FiendDeadState : FiendState
    {
        public FiendDeadState(Fiend me) : base(me) { }
        public override string Name => "Ölü";
        public override void Enter()
        {
            Me.View.Hold(Data.hurtFrame);
        }
        public override void Tick(float dt)
        {
            if (Elapsed > .16f) Me.View.Hold(Data.deadFrame);
            float burn = Elapsed - Data.corpseSeconds;
            if (burn > 0f) Me.View.Dissolve(burn / .9f);
            if (burn > 1f) Object.Destroy(Me.gameObject);
        }
    }
}
