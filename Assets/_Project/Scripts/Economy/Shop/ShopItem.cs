using UnityEngine;

namespace SonKandil.Economy
{
    /// <summary>
    /// One thing for sale. Each kind of item is a small subclass (unlock a weapon, ammo, health...),
    /// each concrete item an asset: a new item is a new asset, not new code.
    /// </summary>
    public abstract class ShopItem : ScriptableObject
    {
        public string displayName = "Item";
        [TextArea] public string description;
        [Min(0)] public int price = 10;
        [Tooltip("How many times it can be bought in one run (0 = no limit).")]
        [Min(0)] public int maxPurchases;
        [Tooltip("Added to the price after every purchase (upgrade tiers get dearer).")]
        [Min(0)] public int priceStep;

        /// <summary>Price after <paramref name="bought"/> earlier purchases.</summary>
        public int PriceFor(int bought) => price + priceStep * bought;

        /// <summary>False with a short reason (shown on the button) when buying makes no sense right now.</summary>
        public abstract bool CanApply(ShopContext context, out string reason);

        public abstract void Apply(ShopContext context);
    }
}
