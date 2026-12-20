using SonKandil.Core.Pooling;
using UnityEngine;

namespace SonKandil.Combat
{
    public enum WeaponAltFireMode
    {
        None = 0,
        /// <summary>Rapidly fans the remaining shots in the magazine with wider spread (Kubur).</summary>
        RapidFan = 1,
        /// <summary>Discharges both barrels at once with a close-range shockwave knockback (Alaybozan).</summary>
        DoubleShock = 2
    }

    /// <summary>
    /// Every number and asset that defines a weapon. Shared by the player and by allied guards;
    /// a new weapon is a new asset, not new code.
    /// </summary>
    [CreateAssetMenu(menuName = "Son Kandil/Combat/Weapon Data", fileName = "WeaponData")]
    public sealed class WeaponData : ScriptableObject
    {
        [Header("Identity")]
        public string displayName = "Weapon";
        public Sprite icon;

        [Header("Damage")]
        [Min(0)] public float damage = 25f;
        public DamageType damageType = DamageType.Bullet;
        [Tooltip("Rays per shot. More than 1 makes it a scattergun.")]
        [Min(1)] public int pellets = 1;
        [Min(1)] public float range = 60f;
        [Tooltip("Damage multiplier by distance / range (0..1).")]
        public AnimationCurve damageFalloff = AnimationCurve.Linear(0f, 1f, 1f, 0.6f);
        [Tooltip("How many enemies one ray can pass through after the first.")]
        [Min(0)] public int penetration;
        [Tooltip("Impulse applied to rigidbodies that are hit.")]
        [Min(0)] public float impactForce = 4f;
        public LayerMask hitMask = ~0;

        [Header("Availability")]
        [Tooltip("Carried from the start. Otherwise it is bought in the shop first.")]
        public bool unlockedAtStart = true;

        [Header("Firing")]
        [Min(1)] public float roundsPerMinute = 240f;
        public bool automatic;
        [Min(1)] public int magazineSize = 6;
        [Tooltip("Spare ammo at start. Negative means infinite.")]
        public int startingReserve = -1;
        [Tooltip("Most spare ammo that can be carried (limited weapons only).")]
        [Min(0)] public int maxReserve = 24;
        [Tooltip("Each dawn the spare ammo refills up to this fraction of the maximum; more is bought in the shop.")]
        [Range(0, 1)] public float dawnRefillFraction = 0.5f;
        [Min(0)] public float reloadTime = 1.3f;
        [Min(0)] public float equipTime = 0.35f;

        [Header("Accuracy (degrees)")]
        [Min(0)] public float baseSpread = 0.4f;
        [Tooltip("Extra spread multiplier at full sprint speed.")]
        [Min(0)] public float movingSpreadMultiplier = 2f;
        [Min(1)] public float airborneSpreadMultiplier = 2.5f;

        [Header("Feel")]
        [Tooltip("x = upward kick, y = max random sideways kick (degrees).")]
        public Vector2 recoil = new Vector2(2f, 0.6f);
        [Min(0)] public float screenShake = 0.3f;
        [Tooltip("Viewmodel kick back distance (m).")]
        [Min(0)] public float viewmodelKick = 0.06f;

        [Header("AI")]
        [Tooltip("How far enemies hear the shot.")]
        [Min(0)] public float noiseRadius = 30f;

        [Header("Alternate Fire (RMB)")]
        public WeaponAltFireMode altFireMode = WeaponAltFireMode.None;
        [Tooltip("Fire interval multiplier for RapidFan (lower = faster).")]
        [Min(0.1f)] public float altFireIntervalMultiplier = 0.36f;
        [Tooltip("Spread multiplier during alternate fire.")]
        [Min(0.1f)] public float altFireSpreadMultiplier = 2.1f;
        [Tooltip("Per-pellet damage multiplier during alternate fire.")]
        [Min(0.1f)] public float altFireDamageMultiplier = 0.88f;
        [Tooltip("Recoil and shake multiplier during alternate fire.")]
        [Min(0.1f)] public float altFireRecoilMultiplier = 1.2f;
        [Tooltip("Shock cone range (m) for DoubleShock.")]
        [Min(0f)] public float altFireShockRange = 7.5f;
        [Tooltip("Shock cone half-angle (degrees) for DoubleShock.")]
        [Range(5f, 90f)] public float altFireShockAngle = 35f;
        [Tooltip("Knockback speed applied to enemies caught in DoubleShock.")]
        [Min(0f)] public float altFireShockForce = 13f;
        [Tooltip("Stun duration (s) applied to enemies caught in DoubleShock.")]
        [Min(0f)] public float altFireShockStun = 1.1f;
        [Tooltip("Backward recoil impulse pushed onto the player during DoubleShock.")]
        [Min(0f)] public float altFireSelfImpulse = 3.5f;

        [Header("Presentation")]
        public GameObject viewmodelPrefab;
        public PooledObject impactEffect;
        public PooledObject fleshImpactEffect;
        public PooledObject tracerEffect;
        [Tooltip("Optional: variants for the shot. When set it is used instead of Fire Sound.")]
        public SonKandil.Core.Audio.SoundCue fireCue;
        public AudioClip fireSound;
        public AudioClip reloadSound;
        public AudioClip dryFireSound;
        public AudioClip equipSound;

        public float FireInterval => 60f / roundsPerMinute;
        public bool InfiniteReserve => startingReserve < 0;
    }
}
