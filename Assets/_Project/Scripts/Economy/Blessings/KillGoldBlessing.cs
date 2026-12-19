using UnityEngine;

namespace SonKandil.Economy
{
    /// <summary>More gold from every kill for the rest of the run.</summary>
    [CreateAssetMenu(menuName = "Son Kandil/Blessings/Kill Gold Blessing", fileName = "Blessing_")]
    public sealed class KillGoldBlessing : Blessing
    {
        [Tooltip("Added to the kill gold multiplier (0.3 = +30%).")]
        [Min(0.01f)] public float bonus = 0.3f;

        public override bool CanApply(ShopContext context) => context.Wallet != null;
        public override void Apply(ShopContext context) => context.Wallet.KillGoldMultiplier += bonus;
    }
}
