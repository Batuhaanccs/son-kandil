using SonKandil.Combat;
using UnityEngine;

namespace SonKandil.Economy
{
    [CreateAssetMenu(menuName = "Son Kandil/Shop/Ammo", fileName = "Shop_Ammo")]
    public sealed class AmmoItem : ShopItem
    {
        public WeaponData weapon;
        [Min(1)] public int amount = 8;

        public override bool CanApply(ShopContext c, out string reason)
        {
            reason = null;
            if (c.Weapons == null || !c.Weapons.IsUnlocked(weapon)) reason = "Önce silahı al";
            else if (c.Weapons.ReserveOf(weapon) >= weapon.maxReserve) reason = "Dolu";
            return reason == null;
        }

        public override void Apply(ShopContext c) => c.Weapons.AddReserveAmmo(weapon, amount);
    }
}
