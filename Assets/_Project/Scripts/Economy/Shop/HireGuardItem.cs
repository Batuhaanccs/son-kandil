using UnityEngine;

namespace SonKandil.Economy
{
    /// <summary>Hires a crossbowman who takes the next free post behind the gate (limited by the posts).</summary>
    [CreateAssetMenu(menuName = "Son Kandil/Shop/Hire Guard", fileName = "Shop_Guard")]
    public sealed class HireGuardItem : ShopItem
    {
        public override bool CanApply(ShopContext c, out string reason)
        {
            reason = c.Guards == null ? "-" : c.Guards.CanHire ? null : "Nöbet yeri yok";
            return reason == null;
        }

        public override void Apply(ShopContext c) => c.Guards.Hire();
    }
}
