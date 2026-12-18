using UnityEngine;

namespace SonKandil.Combat
{
    /// <summary>Broadcast after damage was applied (damage numbers, hit markers, stats).</summary>
    public readonly struct DamageReport
    {
        public readonly Vector3 Point;
        public readonly float Amount;
        public readonly bool IsCritical;
        public readonly bool Killed;
        public readonly GameObject Source;

        public DamageReport(Vector3 point, float amount, bool isCritical, bool killed, GameObject source)
        {
            Point = point;
            Amount = amount;
            IsCritical = isCritical;
            Killed = killed;
            Source = source;
        }
    }
}
