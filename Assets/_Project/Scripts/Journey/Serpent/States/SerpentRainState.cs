using UnityEngine;

namespace SonKandil.Journey
{
    /// <summary>Its last strength: it breathes upward and the sky comes down in burning marks.</summary>
    public sealed class SerpentRainState : SerpentState
    {
        private const float Aim = .9f;
        private int _volley;

        public SerpentRainState(SerpentLord me) : base(me) { }
        public override string Name => "Rain";

        public override void Enter()
        {
            base.Enter();
            _volley = 0;
            Me.Pose(SerpentPose.Open);
            Context.Play(Data.inhaleCue, Me.HeadPosition);
            Context.Play(Data.roarCue, Me.HeadPosition);
        }

        protected override void Run(float dt)
        {
            Me.Cruise(Data.attackSpeed * 1.5f, dt, 2f);
            Me.LeadWithHead(1f);
            Me.LookGoal = (Toward(Context.PlayerChest) + Vector3.up * .5f).normalized;
            Me.Throat = Mathf.Clamp01(Elapsed / Aim);
            if (Elapsed < Aim + _volley * Data.rainEvery) return;
            if (_volley >= Data.rainVolleys) { Me.Go(Me.Circle); return; }
            _volley++;
            for (int i = 0; i < Data.rainCount; i++)
            {
                // The first one is always underfoot, so standing still is never the answer.
                Vector2 s = i == 0 ? Vector2.zero : Random.insideUnitCircle * Data.rainScatter;
                if (!Me.TryGround(Feet + Context.PlayerVelocity * .4f + new Vector3(s.x, 0f, s.y), out Vector3 spot)) continue;
                Context.Pool.Spawn(Data.mark, spot, Quaternion.identity).Launch(Context, Me.gameObject, Data.rainRadius, Data.rainDelay, Data.rainDamage);
            }
        }

        public override void Exit() => Me.Throat = 0f;
    }
}
