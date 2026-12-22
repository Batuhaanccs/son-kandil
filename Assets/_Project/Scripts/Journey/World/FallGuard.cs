using SonKandil.Combat;
using SonKandil.Player;
using UnityEngine;
using UnityEngine.AI;

namespace SonKandil.Journey
{
    /// <summary>
    /// Remembers the last solid ground under the player. Anyone squeezed into the rock or dropped out of
    /// the world comes back there for a little health instead of falling for ever.
    /// </summary>
    public sealed class FallGuard : MonoBehaviour
    {
        [SerializeField] private PlayerMotor motor;
        [SerializeField] private Health health;
        [SerializeField] private LayerMask ground = 1 << 6;
        [SerializeField, Min(.1f)] private float rememberEvery = .5f;
        [Tooltip("Falling this long with nothing below means the player has left the level.")]
        [SerializeField, Min(.1f)] private float graceSeconds = .35f;
        [SerializeField, Min(1)] private float probeDepth = 120f;
        [SerializeField, Min(0)] private float toll = 10f;
        [Tooltip("Only ground this far from an edge is remembered.")]
        [SerializeField, Min(0)] private float edgeMargin = .6f;

        // The two latest footholds: the newest one may already be the crack the player slipped through.
        private Vector3 _older, _newer;
        private float _next, _lost;

        private void Start() => _older = _newer = motor.transform.position;

        private void FixedUpdate()
        {
            Vector3 at = motor.transform.position;
            bool below = Physics.Raycast(at + Vector3.up * .6f, Vector3.down, probeDepth, ground, QueryTriggerInteraction.Ignore);
            if (below)
            {
                _lost = 0f;
                if (!motor.IsGrounded || Time.time < _next) return;
                _next = Time.time + rememberEvery;
                if ((at - _newer).sqrMagnitude < 4f || !IsFirm(at)) return;
                _older = _newer;
                _newer = at;
                return;
            }
            _lost += Time.fixedDeltaTime;
            if (_lost < graceSeconds) return;
            _lost = 0f;
            _newer = _older;
            motor.Warp(_older + Vector3.up * .1f);
            if (health.IsAlive && health.Current > toll) health.TakeDamage(new DamageInfo(toll, DamageType.Bullet, at, Vector3.up, gameObject));
        }

        private bool IsFirm(Vector3 at) =>
            NavMesh.SamplePosition(at, out NavMeshHit foot, .7f, NavMesh.AllAreas) &&
            (!NavMesh.FindClosestEdge(foot.position, out NavMeshHit edge, NavMesh.AllAreas) || edge.distance >= edgeMargin);

        /// <summary>Puts the player back on the last firm ground, after a fall into water, fire or the dark.</summary>
        public void Return() => motor.Warp(_newer + Vector3.up * .1f);
    }
}
