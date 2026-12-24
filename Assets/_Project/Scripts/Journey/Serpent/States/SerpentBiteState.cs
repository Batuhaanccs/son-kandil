using UnityEngine;

namespace SonKandil.Journey
{
    /// <summary>Rears, marks the ground and snaps down on it. If the player has left the mark its jaw is stuck in the stone.</summary>
    public sealed class SerpentBiteState : SerpentState
    {
        private const float Rear = .4f, Snap = .17f;
        private Vector3 _spot, _away;
        private bool _marked, _landed;
        private FireMark _mark;

        public SerpentBiteState(SerpentLord me) : base(me) { }
        public override string Name => "Bite";

        public override void Enter()
        {
            base.Enter();
            _marked = _landed = false;
            Me.Pose(SerpentPose.Snarl);
            Context.Play(Data.roarCue, Me.HeadPosition, .55f);
        }

        protected override void Run(float dt)
        {
            Me.Cruise(Data.attackSpeed * .5f, dt);
            if (Elapsed < Rear)
            {
                _away = Me.Away();
                Me.HeadGoal = Feet + _away * 9f + Vector3.up * 8f;
                Me.LookGoal = Toward(Context.PlayerChest);
                return;
            }
            if (!_marked)
            {
                _marked = true;
                Me.TryGround(Feet + Context.PlayerVelocity * .3f, out _spot);
                _mark = Context.Pool.Spawn(Data.mark, _spot, Quaternion.identity);
                _mark.Launch(Context, Me.gameObject, Data.biteRadius, Data.biteDelay, Data.biteDamage);
            }
            float left = Rear + Data.biteDelay - Elapsed;
            if (left > Snap)
            {
                Me.HeadGoal = _spot + _away * 10.5f + Vector3.up * 9.5f;
                Me.LookGoal = Toward(_spot);
                return;
            }
            Me.HeadSmooth = .05f;
            Me.HeadGoal = _spot + _away * 2.4f + Vector3.up * 2.3f;
            Me.LookGoal = (-_away + Vector3.down * .25f).normalized;
            if (left > 0f) return;
            if (!_landed)
            {
                _landed = true;
                Me.Stunned = true;
                Me.Pose(SerpentPose.Hurt);
                Context.Effect(Data.dust, _spot + Vector3.up * .3f, Quaternion.identity);
                Context.Play(Data.biteCue, _spot);
                Context.Shake(_spot, 2.2f);
            }
            if (left < -Data.stuckSeconds) Me.Go(Me.Circle);
        }

        public override void Exit()
        {
            Me.Stunned = false;
            if (_marked && !_landed) _mark.Cancel(Me.gameObject);
        }
    }
}
