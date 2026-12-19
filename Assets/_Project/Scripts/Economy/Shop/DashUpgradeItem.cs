using UnityEngine;

namespace SonKandil.Economy
{
    [CreateAssetMenu(menuName = "Son Kandil/Shop/Dash Upgrade", fileName = "Shop_Dash")]
    public sealed class DashUpgradeItem : ShopItem
    {
        [Min(0.1f)] public float cooldownReduction = 0.5f;
        [Min(0.2f)] public float minimumCooldown = 1.5f;

        public override bool CanApply(ShopContext c, out string reason)
        {
            reason = c.Dash == null ? "-" : c.Dash.Cooldown <= minimumCooldown + 0.01f ? "En kısa" : null;
            return reason == null;
        }

        public override void Apply(ShopContext c) => c.Dash.ReduceCooldown(cooldownReduction, minimumCooldown);
    }
}
