using UnityEngine;

namespace SonKandil.Economy
{
    /// <summary>The player takes less damage from everything for the rest of the run.</summary>
    [CreateAssetMenu(menuName = "Son Kandil/Blessings/Resilience Blessing", fileName = "Blessing_")]
    public sealed class ResilienceBlessing : Blessing
    {
        [Tooltip("Incoming damage is multiplied by this (0.85 = 15% less).")]
        [Range(0.3f, 1f)] public float damageTakenFactor = 0.85f;

        public override bool CanApply(ShopContext context) => context.PlayerHealth != null;
        public override void Apply(ShopContext context) => context.PlayerHealth.DamageTakenMultiplier *= damageTakenFactor;
    }
}
