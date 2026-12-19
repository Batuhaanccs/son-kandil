using UnityEngine;

namespace SonKandil.Economy
{
    /// <summary>Iron bands on the gate: raises its maximum health and adds the same amount now.</summary>
    [CreateAssetMenu(menuName = "Son Kandil/Shop/Gate Reinforcement", fileName = "Shop_Gate")]
    public sealed class GateReinforceItem : ShopItem
    {
        [Min(1)] public float extraHealth = 500f;

        public override bool CanApply(ShopContext c, out string reason)
        {
            reason = c.GateHealth == null || !c.GateHealth.IsAlive ? "-" : null;
            return reason == null;
        }

        public override void Apply(ShopContext c)
        {
            c.GateHealth.SetMax(c.GateHealth.Max + extraHealth, refill: false);
            c.GateHealth.Heal(extraHealth);
        }
    }
}
