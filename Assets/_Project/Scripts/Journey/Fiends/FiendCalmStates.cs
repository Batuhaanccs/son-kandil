using UnityEngine;

namespace SonKandil.Journey
{
    /// <summary>Unaware: stands, or walks between nearby points, until it sees or hears something.</summary>
    public sealed class FiendPatrolState : FiendState
    {
        private float _wait;
        public FiendPatrolState(Fiend me) : base(me) { }
        public override string Name => "Devriye";
        public override void Enter() => _wait = Random.Range(.5f, 3f);

        public override void Tick(float dt)
        {
            if (Me.SeesPlayer) { Me.NoticePlayer(); return; }
            if (Me.Data.patrolSpeed <= 0f || !Me.HasArrived) return;
            _wait -= dt;
            if (_wait > 0f) return;
            _wait = Random.Range(2f, 5f);
            Vector2 r = Random.insideUnitCircle * 5f;
            Me.MoveTo(Me.Home + new Vector3(r.x, 0f, r.y), Data.patrolSpeed);
        }

        public override void Exit() => Me.Stop();
    }

    /// <summary>Heard a noise or lost sight: goes to the place, looks around, then gives up.</summary>
    public sealed class FiendSearchState : FiendState
    {
        private float _look;
        public FiendSearchState(Fiend me) : base(me) { }
        public override string Name => "Arama";

        public override void Enter()
        {
            _look = 2.5f;
            Me.MoveTo(Me.LastKnown, Mathf.Lerp(Data.patrolSpeed, Data.chaseSpeed, .55f));
        }

        public override void Tick(float dt)
        {
            if (Me.SeesPlayer) { Me.NoticePlayer(); return; }
            if (!Me.HasArrived && Elapsed < 9f) return;
            _look -= dt;
            Me.transform.Rotate(0f, Mathf.Sin(Elapsed * 2.2f) * 95f * dt, 0f);
            if (_look <= 0f) Me.Machine.ChangeState(Me.Patrol);
        }
    }
}
