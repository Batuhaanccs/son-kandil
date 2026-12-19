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

        public override bool CanApply(ShopContext c, out string reason)
        {
            reason = c.Weapons == null || weapon == null ? "-" : !c.Weapons.IsUnlocked(weapon) ? "Önce silahı al" : null;
            return reason == null;
        }

        public override void Apply(ShopContext c) => c.Weapons.UpgradeWeapon(weapon, damageBonus, reloadReduction);
    }
}
