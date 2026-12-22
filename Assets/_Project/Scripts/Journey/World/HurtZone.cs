using SonKandil.Combat;
using UnityEngine;

namespace SonKandil.Journey
{
    /// <summary>Lava, tar or a bottomless drop. A deadly fall returns the player to firm ground with a wound.</summary>
    [RequireComponent(typeof(Collider))]
    public sealed class HurtZone : MonoBehaviour
    {
        [SerializeField, Min(0)] private float damage = 12f;
        [SerializeField, Min(.1f)] private float interval = .5f;
        [Tooltip("If set, whoever falls in is taken out again: the player to the last firm ground, others to this point.")]
        [SerializeField] private Transform returnPoint;
        private float _next;

        private void OnTriggerStay(Collider other)
        {
            if (Time.time < _next || !other.TryGetComponent(out Health health)) return;
            _next = Time.time + interval;
            health.TakeDamage(new DamageInfo(damage, DamageType.Fire, other.transform.position, Vector3.up, gameObject));
            if (returnPoint == null || !health.IsAlive) return;
            if (other.TryGetComponent(out FallGuard guard)) guard.Return();
            else if (other.TryGetComponent(out SonKandil.Player.PlayerMotor motor)) motor.Warp(returnPoint.position);
        }
    }
}
