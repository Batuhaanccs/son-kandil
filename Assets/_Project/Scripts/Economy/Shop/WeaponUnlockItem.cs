using SonKandil.Combat;
using UnityEngine;

namespace SonKandil.Economy
{
    [CreateAssetMenu(menuName = "Son Kandil/Shop/Weapon Unlock", fileName = "Shop_Unlock")]
    public sealed class WeaponUnlockItem : ShopItem
    {
        public WeaponData weapon;

        public override bool CanApply(ShopContext c, out string reason)
        {
            reason = c.Weapons != null && c.Weapons.IsUnlocked(weapon) ? "Alındı" : null;
            return reason == null && c.Weapons != null;
        }

        public override void Apply(ShopContext c) => c.Weapons.UnlockWeapon(weapon);
    }
}
