using UnityEngine;

namespace SonKandil.Journey
{
    /// <summary>At the bottom only: the tail beats the middle of the floor and rings of fire run outward. Jump.</summary>
    public sealed class SerpentTailState : SerpentState
    {
        private int _blow;

        public SerpentTailState(SerpentLord me) : base(me) { }
        public override string Name => "Tail";

        public override void Enter()
        {
            base.Enter();
            _blow = 0;
            Me.Pose(SerpentPose.Snarl);
            Context.Play(Data.roarCue, Me.HeadPosition, .8f);
        }

        protected override void Run(float dt)
        {
            Me.Cruise(Data.attackSpeed * 2f, dt, 3f);
            Me.LeadWithHead(.8f);
            float next = Data.tailWindup + _blow * Data.tailEvery;
            // Up slowly, down in a fifth of a second.
            float left = next - Elapsed, raised = Mathf.Clamp01(left / .2f) * 9f;
            bool done = _blow >= Data.tailBlows;
            Me.Body.Whip(Me.Floor + Vector3.up * (.8f + (done ? 0f : raised)), done ? Mathf.Clamp01(1f + left - Data.tailEvery) : Mathf.Clamp01(Elapsed / (Data.tailWindup * .6f)));
            if (left > 0f) return;
            if (done) { Me.Go(Me.Circle); return; }
            _blow++;
            Context.Pool.Spawn(Data.ring, Me.Floor, Quaternion.identity).Launch(Context, Me.gameObject, Data.ringReach, Data.ringSpeed, Data.ringDamage);
            Context.Effect(Data.dust, Me.Floor + Vector3.up * .3f, Quaternion.identity);
            Context.Play(Data.biteCue, Me.Floor);
            Context.Shake(Me.Floor, 2f, true);
        }

        public override void Exit() => Me.Body.Whip(Vector3.zero, 0f);
    }
}
