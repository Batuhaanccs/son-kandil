using UnityEngine;

namespace SonKandil.Economy
{
    /// <summary>Lights one more lantern in the courtyard: the Al karısı's dark route to the kandil gets longer.</summary>
    [CreateAssetMenu(menuName = "Son Kandil/Shop/Lantern", fileName = "Shop_Lantern")]
    public sealed class LanternItem : ShopItem
    {
        public override bool CanApply(ShopContext c, out string reason)
        {
            reason = c.Lanterns == null ? "-" : !c.Lanterns.CanPlace ? "Yer kalmadı" : null;
            return reason == null;
        }

        public override void Apply(ShopContext c) => c.Lanterns.Place();
    }
}
