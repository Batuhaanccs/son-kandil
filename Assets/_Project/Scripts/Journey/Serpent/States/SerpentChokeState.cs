using UnityEngine;

namespace SonKandil.Journey
{
    /// <summary>Its own fire burst in its throat, or the kandil blinded it: the head sinks beside the player.</summary>
    public sealed class SerpentChokeState : SerpentState
    {
        private Vector3 _rest;

        public SerpentChokeState(SerpentLord me) : base(me) { }
        public override string Name => "Choke";

        public override void Enter()
        {
            base.Enter();
            Me.Stunned = true;
            Me.Throat = 0f;
            Me.Pose(SerpentPose.Hurt);
            Context.Effect(Data.blast, Me.Mouth, Quaternion.identity);
            Context.Play(Data.chokeCue, Me.HeadPosition);
            Context.Shake(Me.HeadPosition, 1.8f, true);
            Context.DropEmbers(Me.Mouth, Data.chokeEmbers, Data.emberFlame);
            Context.DropAmmo(Me.Mouth);
            // Within reach of the blade, on the nearest ground on its own side.
            Vector3 away = Me.Away();
            _rest = Me.HeadPosition;
            for (float d = 6.5f; d > 2f; d -= 1.2f)
                if (Me.TryGround(Feet + away * d, out Vector3 at)) { _rest = at + Vector3.up * 2.2f; break; }
        }

        protected override void Run(float dt)
        {
            Me.Cruise(Data.attackSpeed * .4f, dt);
            Me.HeadSmooth = .22f;
            Me.HeadGoal = _rest + Vector3.up * (Mathf.Sin(Elapsed * 5f) * .25f);
            Me.LookGoal = Toward(Context.PlayerChest);
            if (Elapsed > Data.chokeSeconds) Me.Go(Me.Circle);
        }

        public override void Exit() => Me.Stunned = false;
    }
}
