using SonKandil.Combat;
using UnityEngine;

namespace SonKandil.Economy
{
    /// <summary>A tier of a weapon upgrade: more damage and a faster reload. Each tier costs more (priceStep).</summary>
    [CreateAssetMenu(menuName = "Son Kandil/Shop/Weapon Upgrade", fileName = "Shop_Upgrade")]
    public sealed class WeaponUpgradeItem : ShopItem
    {
        public WeaponData weapon;
        [Tooltip("Damage gained per tier (0.2 = +20%).")]
        [Range(0, 1)] public float damageBonus = 0.2f;
        [Tooltip("Reload time removed per tier (0.15 = 15% faster).")]
        [Range(0, 0.5f)] public float reloadReduction = 0.15f;

        [Header("Engraving after the standard tiers")]
        [Range(0.01f, 1f)] public float engravingDamage = 0.2f;
        [Min(1)] public int extraPenetration = 1;
        [Range(0f, 0.5f)] public float intervalReduction = 0.15f;
        [Range(0f, 0.9f)] public float spreadReduction = 0.25f;
        public override bool HasMastery => maxPurchases > 0;

        public override bool CanApply(ShopContext c, out string reason)
        {
            reason = c.Weapons == null || weapon == null ? "-" : !c.Weapons.IsUnlocked(weapon) ? "Önce silahı al" : null;
            return reason == null;
        }

        public override void Apply(ShopContext c)
        {
            // The context has already counted this purchase.
            int rank = c.Granted(this) - maxPurchases;
            if (!HasMastery || rank <= 0)
            {
                c.Weapons.UpgradeWeapon(weapon, damageBonus, reloadReduction);
                return;
            }
            c.Weapons.EngraveWeapon(weapon, engravingDamage, extraPenetration,
                rank >= 2 ? 1f - intervalReduction : 1f,
                rank >= 3 ? 1f - spreadReduction : 1f);
        }
    }
}
