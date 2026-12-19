using UnityEngine.AI;
using UnityEngine;

namespace SonKandil.AI.Agents.Traveler
{
    internal sealed class TravelerRoute
    {
        private readonly NavMeshPath _path = new();
        private readonly TravelerBrain _brain;
        private NavMeshAgent Agent => _brain.Motor.Agent;
        private int _stalls;
        private bool _retry;
        private Vector3 _destination;

        public TravelerRoute(TravelerBrain brain) => _brain = brain;
        public void OnStuck() => _retry = true;

        public bool CanReach(Vector3 p) => Agent.isOnNavMesh &&
            NavMesh.SamplePosition(p, out NavMeshHit hit, _brain.Data.sampleRadius, Agent.areaMask) &&
            Agent.CalculatePath(hit.position, _path) && _path.status == NavMeshPathStatus.PathComplete;

        public void Stop()
        {
            _retry = false;
            _stalls = 0;
            _brain.Motor.Stop();
        }

        public bool Move(Vector3 target, float speed)
        {
            if (_brain.Motor.IsClimbing) return true;
            if (!Agent.isOnNavMesh && !_brain.Motor.Warp(_brain.transform.position, _brain.Data.sampleRadius))
                return false;
            if (!_retry && Agent.hasPath && !Agent.isPathStale &&
                Agent.pathStatus == NavMeshPathStatus.PathComplete &&
                (target - _destination).sqrMagnitude < 0.01f)
            {
                Agent.speed = speed;
                return true;
            }
            if (!CanReach(target)) return false;
            if (_retry)
            {
                _retry = false;
                if (++_stalls >= _brain.Data.retriesBeforeRecovery)
                {
                    _stalls = 0;
                    Vector3[] corners = _path.corners;
                    if (corners.Length < 2) return false;
                    Vector3 step = Vector3.MoveTowards(Agent.nextPosition, corners[1], _brain.Data.sampleRadius);
                    if (Agent.Raycast(step, out _) || !Agent.Warp(step)) return false;
                    if (!CanReach(target)) return false;
                }
                else return false;
            }
            Agent.speed = speed;
            Agent.isStopped = false;
            if (!Agent.SetPath(_path)) return false;
            _destination = target;
            return true;
        }
    }
}
