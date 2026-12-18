using UnityEngine;

namespace SonKandil.Combat
{
    /// <summary>
    /// A collider region that forwards hits to a <see cref="Health"/> with a multiplier,
    /// e.g. a head hitbox with 2x damage that counts as critical.
    /// </summary>
    [RequireComponent(typeof(Collider))]
    public sealed class Hitbox : MonoBehaviour, IDamageable
    {
        [SerializeField] private Health health;
        [SerializeField, Min(0)] private float damageMultiplier = 1f;
        [SerializeField] private bool isCritical;

        public bool CanTakeDamage => health != null && health.CanTakeDamage;
        public int OwnerId => health != null ? health.OwnerId : GetInstanceID();

        public void TakeDamage(in DamageInfo info)
        {
            if (health != null) health.TakeDamage(info.Scaled(damageMultiplier, isCritical));
        }

        private void Reset() => health = GetComponentInParent<Health>();
    }
}
