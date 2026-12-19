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
            if (items.Length == 0) return false;
            foreach (var item in items) if (item == null || !item.CanApply(context, out _)) return false;
            return true;
        }

        public override void Apply(ShopContext context)
        {
            foreach (var item in items) item.Apply(context);
        }
    }
}
