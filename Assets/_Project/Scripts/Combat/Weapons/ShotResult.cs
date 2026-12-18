using UnityEngine;

namespace SonKandil.Combat
{
    /// <summary>Where a single ray ended and what it hit, for effects.</summary>
    public struct ShotResult
    {
        public Vector3 EndPoint;
        public Vector3 Normal;
        /// <summary>The ray stopped on a solid surface (wall, floor, prop).</summary>
        public bool HitSurface;
        /// <summary>At least one damageable target was hit.</summary>
        public bool HitDamageable;
        public Vector3 LastDamagePoint;
    }
}
