using UnityEngine;

namespace SonKandil.Combat
{
    /// <summary>Everything a damage receiver needs to react to a hit.</summary>
    public readonly struct DamageInfo
    {
        public readonly float Amount;
        public readonly DamageType Type;
        public readonly Vector3 Point;
        public readonly Vector3 Direction;
        public readonly GameObject Source;
        public readonly bool IsCritical;

        public DamageInfo(float amount, DamageType type, Vector3 point, Vector3 direction, GameObject source, bool isCritical = false)
        {
            Amount = amount;
            Type = type;
            Point = point;
            Direction = direction;
            Source = source;
            IsCritical = isCritical;
        }

        public DamageInfo Scaled(float multiplier, bool critical) =>
            new DamageInfo(Amount * multiplier, Type, Point, Direction, Source, IsCritical || critical);
    }
}
