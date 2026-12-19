using System;

namespace SonKandil.Economy
{
    /// <summary>A blessing that grants bazaar items for free (a guard, a gate reinforcement, an upgrade tier...).</summary>
    [UnityEngine.CreateAssetMenu(menuName = "Son Kandil/Blessings/Item Blessing", fileName = "Blessing_")]
    public sealed class ItemBlessing : Blessing
    {
        public ShopItem[] items = Array.Empty<ShopItem>();

        public override bool CanApply(ShopContext context)
        {
            if (context == null || items == null || items.Length == 0) return false;
            for (int i = 0; i < items.Length; i++)
            {
                // A bundle may contain multiple copies of one item, e.g. two powder kegs.
                int quantity = 1;
                for (int j = 0; j < i; j++)
                    if (items[j] == items[i]) quantity++;
                if (!context.CanGrant(items[i], out _, quantity)) return false;
            }
            return true;
        }

        public override void Apply(ShopContext context)
        {
            if (!CanApply(context)) return;
            foreach (var item in items) context.Grant(item);
        }
    }
}
