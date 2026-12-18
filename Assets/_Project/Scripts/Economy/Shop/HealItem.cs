using UnityEngine;

namespace SonKandil.Economy
{
    /// <summary>Heals the player, or raises their maximum health (and heals by the same amount).</summary>
    [CreateAssetMenu(menuName = "Son Kandil/Shop/Health", fileName = "Shop_Health")]
    public sealed class HealItem : ShopItem
    {
        [Tooltip("Added to the maximum (0 = plain heal).")]
        [Min(0)] public float maxHealthBonus;
        [Tooltip("Health restored (ignored when raising the maximum: heals by the bonus).")]
        [Min(0)] public float heal = 100f;

        public override bool CanApply(ShopContext c, out string reason)
        {
            reason = null;
            if (c.PlayerHealth == null) reason = "-";
            else if (maxHealthBonus <= 0f && c.PlayerHealth.Current >= c.PlayerHealth.Max) reason = "Canın dolu";
            return reason == null;
        }

        public override void Apply(ShopContext c)
        {
            if (maxHealthBonus > 0f)
            {
                c.PlayerHealth.SetMax(c.PlayerHealth.Max + maxHealthBonus, refill: false);
                c.PlayerHealth.Heal(maxHealthBonus);
            }
            else c.PlayerHealth.Heal(heal);
        }
    }
}
