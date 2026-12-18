using System;
using System.Collections;
using UnityEngine;
using UnityEngine.AI;

namespace SonKandil.AI.Agents
{
    /// <summary>
    /// Thin layer over NavMeshAgent shared by elite agents: move/stop with a speed, arrival check,
    /// a hand-animated climb over NavMesh links (walls), and a stuck watchdog so an agent never
    /// stands still against geometry: if it makes no progress it reports <see cref="Stuck"/>.
    /// </summary>
    [RequireComponent(typeof(NavMeshAgent))]
    public sealed class NavAgentMotor : MonoBehaviour
    {
        [SerializeField, Min(0.1f)] private float climbDuration = 1.2f;
        [SerializeField, Min(0f)] private float climbArcHeight = 0.6f;
        [Tooltip("No progress for this long while having a path = stuck.")]
        [SerializeField, Min(0.2f)] private float stuckTime = 1.5f;
        [SerializeField, Min(0.01f)] private float stuckSpeed = 0.15f;

        private NavMeshAgent _agent;
        private float _noProgress;
        private bool _climbing;

        public NavMeshAgent Agent => _agent;
        public bool IsClimbing => _climbing;
        /// <summary>0..1 of the current max speed, for animation.</summary>
        public float SpeedFraction => _agent.speed > 0.01f ? Mathf.Clamp01(_agent.velocity.magnitude / _agent.speed) : 0f;
        public Vector3 Velocity => _agent.velocity;

        public event Action Stuck;

        private void Awake()
        {
            _agent = GetComponent<NavMeshAgent>();
            _agent.autoTraverseOffMeshLink = false; // we animate link traversal ourselves
        }

        public bool Warp(Vector3 position, float searchRadius = 4f)
        {
            if (!NavMesh.SamplePosition(position, out NavMeshHit hit, searchRadius, NavMesh.AllAreas)) return false;
            return _agent.Warp(hit.position);
        }

        public bool MoveTo(Vector3 destination, float speed)
        {
            if (!_agent.isOnNavMesh) return false;
            _agent.isStopped = false;
            _agent.speed = speed;
            if (NavMesh.SamplePosition(destination, out NavMeshHit hit, 3f, NavMesh.AllAreas)) destination = hit.position;
            return _agent.SetDestination(destination);
        }

        public void Stop()
        {
            if (!_agent.isOnNavMesh) return;
            _agent.isStopped = true;
            _agent.ResetPath();
        }

        public bool HasArrived(float tolerance = 0.3f) =>
            _agent.isOnNavMesh && !_agent.pathPending && !_climbing &&
            _agent.remainingDistance <= _agent.stoppingDistance + tolerance;

        public void FaceTowards(Vector3 point, float degreesPerSecond = 540f)
        {
            Vector3 d = point - transform.position; d.y = 0f;
            if (d.sqrMagnitude < 0.0001f) return;
            transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(d), degreesPerSecond * Time.deltaTime);
        }

        private void Update()
        {
            if (!_agent.isOnNavMesh) return;
            if (_agent.isOnOffMeshLink && !_climbing) StartCoroutine(Climb());

            // Stuck watchdog
            bool moving = _agent.hasPath && !_agent.isStopped && !_climbing && !HasArrived();
            if (moving && _agent.velocity.sqrMagnitude < stuckSpeed * stuckSpeed) _noProgress += Time.deltaTime;
            else _noProgress = 0f;
            if (_noProgress >= stuckTime)
            {
                _noProgress = 0f;
                _agent.ResetPath();
                Stuck?.Invoke();
            }
        }

        /// <summary>Climb up or down a wall along the link: straight line with a small arc, facing the wall.</summary>
        private IEnumerator Climb()
        {
            _climbing = true;
            OffMeshLinkData link = _agent.currentOffMeshLinkData;
            Vector3 start = transform.position;
            Vector3 end = link.endPos + Vector3.up * _agent.baseOffset;
            Vector3 flat = end - start; flat.y = 0f;
            if (flat.sqrMagnitude > 0.0001f) transform.rotation = Quaternion.LookRotation(flat);
            float t = 0f;
            while (t < 1f)
            {
                t += Time.deltaTime / climbDuration;
                Vector3 p = Vector3.Lerp(start, end, t);
                p.y += Mathf.Sin(t * Mathf.PI) * climbArcHeight;
                transform.position = p;
                yield return null;
            }
            _agent.CompleteOffMeshLink();
            _climbing = false;
        }

        private void OnDisable()
        {
            _climbing = false;
            StopAllCoroutines();
        }
    }
}
