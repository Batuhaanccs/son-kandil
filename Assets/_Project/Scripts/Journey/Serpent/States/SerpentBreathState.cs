using UnityEngine;

namespace SonKandil.Journey
{
    /// <summary>
    /// Draws a long breath with its throat open (the time to shoot into it), then sweeps fire across the
    /// place where the player stood. Stone is shelter; so is running ahead of the flame.
    /// </summary>
    public sealed class SerpentBreathState : SerpentState
    {
        private Vector3 _middle, _side;
        private bool _blowing;
        private float _nextShake;

        public SerpentBreathState(SerpentLord me) : base(me) { }
        public override string Name => "Breath";

        public override void Enter()
        {
            base.Enter();
            _blowing = false;
            _nextShake = 0f;
            Context.Play(Data.inhaleCue, Me.HeadPosition);
        }

        protected override void Run(float dt)
        {
            Me.Cruise(Data.attackSpeed, dt);
            Vector3 away = Me.Away();
            Vector3 aim = _blowing ? _middle : Feet;
            Me.HeadGoal = aim + away * Data.breathDistance + Vector3.up * (Data.breathRise + 1.2f);

            float blown = Elapsed - Data.inhale;
            if (blown < 0f)
            {
                Me.LookGoal = Toward(Context.PlayerChest);
                Me.Throat = Mathf.Clamp01(Elapsed / Data.inhale * 1.2f - .15f);
                Me.Pose(Me.Throat > .2f ? SerpentPose.Open : SerpentPose.Snarl);
                return;
            }
            if (!_blowing)
            {
                _blowing = true;
                _middle = Feet;
                _side = Vector3.Cross(Vector3.up, away) * (Random.value < .5f ? -1f : 1f);
                Me.Jet.Begin(Context, Me.gameObject, Data.breathDamage);
                Context.Play(Data.breathCue, Me.HeadPosition);
            }
            float k = blown / Data.blow;
            if (k < 1f)
            {
                Vector3 spot = _middle + _side * (Mathf.Lerp(-1f, 1f, k) * Data.sweep);
                Me.TryGround(spot, out spot);
                Me.LookGoal = Toward(spot);
                Me.Throat = 1f;
                Me.Jet.Aim(Me.Mouth, spot);
                if (Elapsed >= _nextShake)
                {
                    _nextShake = Elapsed + .3f;
                    Context.Shake(spot, .5f);
                }
                return;
            }
            Me.Jet.End();
            Me.Throat = Mathf.MoveTowards(Me.Throat, 0f, dt * 3f);
            Me.Pose(SerpentPose.Snarl);
            if (k > 1.25f) Me.Go(Me.Circle);
        }

        public override void Exit()
        {
            Me.Jet.End();
            Me.Throat = 0f;
        }
    }
}
