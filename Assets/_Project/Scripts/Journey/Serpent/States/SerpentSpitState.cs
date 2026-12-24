using UnityEngine;

namespace SonKandil.Journey
{
    /// <summary>Spits fans of embers without leaving its path. The yatagan can send them back.</summary>
    public sealed class SerpentSpitState : SerpentState
    {
        private const float Aim = .55f;
        private int _shot;

        public SerpentSpitState(SerpentLord me) : base(me) { }
        public override string Name => "Spit";

        public override void Enter()
        {
            base.Enter();
            _shot = 0;
            Me.Pose(SerpentPose.Snarl);
        }

        protected override void Run(float dt)
        {
            Me.Cruise(Data.circleSpeed * .45f, dt);
            Me.LeadWithHead(1f);
            Me.LookGoal = Toward(Context.PlayerChest);
            float t = Elapsed - Aim - _shot * Data.spitEvery;
            Me.Throat = _shot < Data.spitVolleys ? Mathf.Clamp01(1f + t * 3f) * .6f : 0f;
            if (t < 0f) return;
            if (_shot >= Data.spitVolleys) { Me.Go(Me.Circle); return; }
            _shot++;
            Me.Pose(SerpentPose.Open);
            Vector3 mouth = Me.Mouth, way = Context.PlayerChest + Context.PlayerVelocity * (Vector3.Distance(mouth, Context.PlayerChest) / Data.spitSpeed * .5f) - mouth;
            for (int i = 0; i < Data.spitCount; i++)
            {
                float turn = (i - (Data.spitCount - 1) * .5f) * Data.spitSpread;
                Quaternion q = Quaternion.AngleAxis(turn, Vector3.up) * Quaternion.LookRotation(way);
                Context.Pool.Spawn(Data.bolt, mouth, q).Launch(Context, Me.gameObject, Data.spitSpeed, Data.spitDamage);
            }
        }

        public override void Exit() => Me.Throat = 0f;
    }
}
