using System.Collections.Generic;
using SonKandil.AI.Agents.Guard;
using SonKandil.Combat;
using SonKandil.Interaction;
using SonKandil.Player;

namespace SonKandil.Economy
{
    /// <summary>What shop items may act on. Filled by the <see cref="Shop"/> from its scene references.</summary>
    public sealed class ShopContext
    {
        public GoldWallet Wallet;
        public PlayerWeaponController Weapons;
        public Health PlayerHealth;
        public PlayerDash Dash;
        public Health GateHealth;
        public GuardRoster Guards;
        public BarrelSupply Barrels;
        public SonKandil.AI.Core.LanternSupply Lanterns;

        // The bazaar and dawn gifts share the same tiers. Keep counts on the run, never the asset.
        private readonly Dictionary<ShopItem, int> _granted = new();

        internal int Granted(ShopItem item) => _granted.TryGetValue(item, out int n) ? n : 0;

        internal bool CanGrant(ShopItem item, out string reason, int quantity = 1)
        {
            if (item == null || (item.maxPurchases > 0 && Granted(item) + quantity > item.maxPurchases))
            {
                reason = "Tükendi";
                return false;
            }
            if (item.CanApply(this, out reason)) return true;
            if (string.IsNullOrEmpty(reason)) reason = "Kullanılamıyor";
            return false;
        }

        // Validate the entire gift or purchase before committing its first effect.
        internal void Grant(ShopItem item)
        {
            _granted[item] = Granted(item) + 1;
            item.Apply(this);
        }
    }
}
