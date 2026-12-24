using UnityEngine;

namespace SonKandil.Journey
{
    /// <summary>Bursts out of the floor, winds upward around the shaft, stops before the player and roars its name.</summary>
    public sealed class SerpentRiseState : SerpentState
    {
        // Metres between the roaring head and the player.
        private const float Stand = 17f;
        private bool _broke, _roared;
        private float _top, _roarAt;

        public SerpentRiseState(SerpentLord me) : base(me) { }
        public override string Name => "Rise";

        public override void Enter()
        {
            base.Enter();
            _broke = _roared = false;
            _roarAt = float.MaxValue;
            Me.Untouchable = true;
            Vector3 d = Feet - Me.Floor;
            float start = Mathf.Atan2(d.z, d.x) + Mathf.PI * .6f;
            float low = Me.Floor.y - Data.depth;
            Me.Orbit.Place(start, 7f, low);
            Me.Body.Restore(Me.Orbit.Position);
            Me.SnapHead(Me.Orbit.Position + Vector3.up * Data.neckLength, Vector3.up);
            _top = Me.Stage == SerpentStage.Pit ? Me.Floor.y + Data.heightInPit + 3f : Feet.y + Data.riseAbove;
            Context.Play(Data.burrowCue, Me.Floor);
            Context.Shake(Feet, 1.6f, true);
        }

        protected override void Run(float dt)
        {
            Me.Orbit.Step(dt, _roared ? Data.attackSpeed : Data.riseSpeed * .55f, 60f, Data.shaftRadius.x, _top, Data.riseSpeed);
            if (!_broke && Me.HeadPosition.y > Me.Floor.y)
            {
                _broke = true;
                Context.Effect(Data.blast, Me.HeadPosition, Quaternion.identity);
                Context.Effect(Data.dust, Me.HeadPosition, Quaternion.identity);
                Context.Shake(Feet, 2.4f, true);
            }
            if (!_roared)
            {
                Me.LeadWithHead(.1f);
                Me.Pose(SerpentPose.Snarl);
                if (Me.Orbit.Height < _top - 2f && Elapsed < 6f) return;
                _roared = true;
                _roarAt = Elapsed + .35f;
            }
            // The head stops between the player and the dark sun.
            Vector3 middle = Me.Floor;
            middle.y = _top;
            Vector3 flat = new(middle.x - Feet.x, 0f, middle.z - Feet.z);
            Me.HeadGoal = Feet + flat.normalized * Mathf.Min(flat.magnitude, Stand) + Vector3.up * (Me.Stage == SerpentStage.Pit ? 7f : 5.5f);
            Me.LookGoal = Toward(Context.PlayerChest);
            if (Elapsed < _roarAt) return;
            if (Elapsed - dt < _roarAt)
            {
                Me.Pose(SerpentPose.Open);
                Context.Play(Data.roarCue, Me.HeadPosition);
                Context.Shake(Feet, 2.2f, true);
                Me.Announce();
            }
            if (Elapsed > _roarAt + Data.roarSeconds) Me.Go(Me.Circle);
        }

        public override void Exit() => Me.Untouchable = false;
    }
}
