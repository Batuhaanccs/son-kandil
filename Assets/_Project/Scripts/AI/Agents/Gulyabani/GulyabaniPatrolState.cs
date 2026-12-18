using UnityEngine;

namespace SonKandil.AI.Agents.Gulyabani
{
    /// <summary>Walks between random patrol points inside the walls, pausing and looking around at each.</summary>
    public sealed class GulyabaniPatrolState : GulyabaniState
    {
        private int _lastPoint = -1;
        private float _waitTimer;
        private bool _waiting;

        public GulyabaniPatrolState(GulyabaniBrain brain) : base(brain) { }
        public override string Name => "Patrol";

        public override void Enter()
        {
            Brain.PlayWalk();
            PickNext();
        }

        public void PickNext()
        {
            Transform[] points = Brain.Context.patrolPoints;
            if (points == null || points.Length == 0) return;
            int i = Random.Range(0, points.Length);
            if (points.Length > 1 && i == _lastPoint) i = (i + 1) % points.Length;
            _lastPoint = i;
            _waiting = false;
            Motor.MoveTo(points[i].position, Data.patrolSpeed);
        }

        public override void Tick(float dt)
        {
            if (!_waiting && Motor.HasArrived())
            {
                _waiting = true;
                _waitTimer = Data.patrolWaitTime;
                Motor.Stop();
            }
            if (!_waiting) return;
            Brain.transform.Rotate(0f, 60f * dt, 0f); // slow look-around while waiting
            _waitTimer -= dt;
            if (_waitTimer <= 0f) PickNext();
        }
    }
}
