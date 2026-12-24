using UnityEngine;

namespace SonKandil.Journey
{
    /// <summary>Wounded, it runs down the shaft and through the floor with its whole length behind it.</summary>
    public sealed class SerpentDiveState : SerpentState
    {
        private const float Seconds = 6.5f;
        private bool _through;

        public SerpentDiveState(SerpentLord me) : base(me) { }
        public override string Name => "Dive";

        public override void Enter()
        {
            base.Enter();
            _through = false;
            Me.Untouchable = true;
            Me.Pose(SerpentPose.Hurt);
            Context.Play(Data.roarCue, Me.HeadPosition);
            Context.DropEmbers(Me.Mouth, Data.chokeEmbers, Data.emberFlame);
            Me.Spoils();
        }

        protected override void Run(float dt)
        {
            if (Elapsed > .5f) Me.Pose(SerpentPose.Snarl);
            Me.Orbit.Step(dt, Data.riseSpeed, 60f, Data.shaftRadius.x, Me.Floor.y - Data.depth, Data.riseSpeed);
            Me.LeadWithHead(0f);
            if (!_through && Me.HeadPosition.y < Me.Floor.y + 1f)
            {
                _through = true;
                Context.Effect(Data.dust, Me.HeadPosition + Vector3.up, Quaternion.identity);
                Context.Effect(Data.blast, Me.HeadPosition + Vector3.up, Quaternion.identity);
                Context.Play(Data.burrowCue, Me.HeadPosition);
                Context.Shake(Feet, 1.6f, true);
            }
            if (Elapsed > Seconds) Me.Burrow();
        }

        public override void Exit() => Me.Untouchable = false;
    }
}
