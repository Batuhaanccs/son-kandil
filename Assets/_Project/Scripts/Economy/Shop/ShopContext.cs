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
    }
}
