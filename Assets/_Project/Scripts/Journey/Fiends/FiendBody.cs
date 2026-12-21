using SonKandil.Combat;
using UnityEngine;

namespace SonKandil.Journey
{
    /// <summary>A hit region of a creature: head shots count double, frontal armour eats bullets until it burns.</summary>
    [RequireComponent(typeof(Collider))]
    public sealed class FiendBody : MonoBehaviour, IDamageable
    {
        [SerializeField] private Fiend fiend;
        [SerializeField, Min(0)] private float multiplier = 1f;
        [SerializeField] private bool critical;

        public bool CanTakeDamage => fiend.Health != null && fiend.Health.CanTakeDamage;
        public int OwnerId => fiend.Health.OwnerId;

        public void TakeDamage(in DamageInfo info)
        {
            float m = multiplier;
            if (info.Type == DamageType.Bullet) m *= 1f - fiend.ArmorAgainst(info.Direction);
            fiend.Health.TakeDamage(info.Scaled(m, critical));
        }
    }
}
