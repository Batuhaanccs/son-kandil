using UnityEngine;

namespace SonKandil.Economy
{
    /// <summary>A powder keg, delivered next to the stall: carry it, throw it from the wall, shoot it.</summary>
    [CreateAssetMenu(menuName = "Son Kandil/Shop/Powder Keg", fileName = "Shop_Barrel")]
    public sealed class BarrelItem : ShopItem
    {
        public override bool CanApply(ShopContext c, out string reason)
        {
            reason = c.Barrels == null ? "-" : null;
            return reason == null;
        }

        public override void Apply(ShopContext c) => c.Barrels.Spawn();
    }
}
