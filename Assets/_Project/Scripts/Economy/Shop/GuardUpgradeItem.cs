using UnityEngine;

namespace SonKandil.Economy
{
    /// <summary>A tier of guard training: more health and faster shooting for every guard, hired now or later.</summary>
    [CreateAssetMenu(menuName = "Son Kandil/Shop/Guard Upgrade", fileName = "Shop_GuardUpgrade")]
    public sealed class GuardUpgradeItem : ShopItem
    {
        [Tooltip("Max health gained per tier (0.4 = +40%).")]
        [Range(0, 2)] public float healthBonus = 0.4f;
        [Tooltip("Time between shots removed per tier (0.15 = 15% faster).")]
        [Range(0, 0.5f)] public float fireIntervalReduction = 0.15f;

        public override bool CanApply(ShopContext c, out string reason)
        {
            reason = c.Guards == null ? "-" : null;
            return reason == null;
        }

        public override void Apply(ShopContext c) => c.Guards.Upgrade(healthBonus, fireIntervalReduction);
    }
}
