using UnityEngine;

namespace SonKandil.Economy
{
    /// <summary>A temporary timber brace, consumed when the next night ends.</summary>
    [CreateAssetMenu(menuName = "Son Kandil/Shop/Night Brace", fileName = "Shop_Brace")]
    public sealed class NightBraceItem : ShopItem
    {
        [Range(0.05f, 0.8f)] public float reduction = 0.3f;

        public override bool CanApply(ShopContext c, out string reason)
        {
            reason = c.GateHealth == null || !c.GateHealth.IsAlive ? "Kapı yıkıldı"
                : c.Braced ? "Kuruldu" : null;
            return reason == null;
        }

        public override void Apply(ShopContext c)
        {
            if (CanApply(c, out _)) c.ReserveBrace(reduction);
        }
    }
}
