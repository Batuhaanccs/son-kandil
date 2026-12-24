using UnityEngine;

namespace SonKandil.Journey
{
    /// <summary>Between two parts of the fight: it stops, burns brighter and roars.</summary>
    public sealed class SerpentRoarState : SerpentState
    {
        public SerpentRoarState(SerpentLord me) : base(me) { }
        public override string Name => "Roar";

        public override void Enter()
        {
            base.Enter();
            Me.Pose(SerpentPose.Open);
            Context.Play(Data.roarCue, Me.HeadPosition);
            Context.Shake(Feet, 2.6f, true);
        }

        protected override void Run(float dt)
        {
            Me.Cruise(Data.attackSpeed, dt, 4f);
            Me.HeadGoal = Feet + Me.Away() * 13f + Vector3.up * 8f;
            Me.LookGoal = Toward(Context.PlayerChest);
            if (Elapsed > Data.roarSeconds) Me.Go(Me.Circle);
        }
    }
}
