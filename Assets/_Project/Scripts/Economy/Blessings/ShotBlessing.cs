using UnityEngine;

namespace SonKandil.Economy
{
    [CreateAssetMenu(menuName = "Son Kandil/Blessings/Shot Blessing", fileName = "Blessing_")]
    public sealed class ShotBlessing : Blessing
    {
        public enum Kind { Ricochet, Refund }
        public Kind kind;
        [Range(1, 3)] public int rank = 1;
        [Min(1)] public int firstDawn = 1;

        [Header("Refund")]
        [Min(1)] public int killsPerRound = 3;

        [Header("Ricochet")]
        [Min(0.1f)] public float radius = 5f;
        [Range(0f, 1f)] public float damageFraction = .45f;
        [Range(0f, 1f)] public float retention = .75f;
        [Min(1)] public int pelletLimit = 4;

        public override string Effect
        {
            get
            {
                if (kind == Kind.Ricochet)
                    return $"Kurşun {radius:0.#} m içindeki {rank} ek hedefe seker. İlk sekme %{damageFraction * 100:0} hasar verir.";
                return killsPerRound == 1
                    ? "Öldüren her atışta silahına 1 fişek geri döner."
                    : $"Silahla öldürdüğün her {killsPerRound} düşman için hazneye 1 fişek döner.";
            }
        }

        public override bool Available(int nightsSurvived, bool endless) =>
            nightsSurvived >= firstDawn && (rank == 1 || endless);

        public override bool CanApply(ShopContext context)
        {
            if (context == null || context.Weapons == null) return false;
            var active = context.Weapons.Blessings;
            int current = kind == Kind.Ricochet ? active.RicochetRank : active.RefundRank;
            return rank == current + 1;
        }

        public override void Apply(ShopContext context)
        {
            if (!CanApply(context)) return;
            var active = context.Weapons.Blessings;
            if (kind == Kind.Ricochet) active.SetRicochet(rank, radius, damageFraction, retention, pelletLimit);
            else active.SetRefund(rank, killsPerRound);
        }
    }
}
