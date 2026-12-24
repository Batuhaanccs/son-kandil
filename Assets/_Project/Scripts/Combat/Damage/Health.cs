using System;
using UnityEngine;

namespace SonKandil.Combat
{
    /// <summary>
    /// Hit points for anything destructible: player, enemies, allies, the gate, barrels.
    /// It only counts; reactions (death animation, explosion, game over) are other components
    /// listening to <see cref="Damaged"/> and <see cref="Died"/>.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class Health : MonoBehaviour, IDamageable
    {
        [SerializeField, Min(1)] private float maxHealth = 100f;
        [Tooltip("Refill when the object is (re)enabled. Needed for pooled enemies.")]
        [SerializeField] private bool resetOnEnable = true;
        [Tooltip("Seconds of invulnerability after a hit (0 = none). Useful for the player.")]
        [SerializeField, Min(0)] private float invulnerabilityAfterHit;
        [Tooltip("Optional global broadcast used by damage numbers and hit markers.")]
        [SerializeField] private DamageEventChannel damageReportChannel;

        /// <summary>Raised after damage was applied, before death is processed.</summary>
        public event Action<DamageInfo> Damaged;
        public event Action<DamageInfo> Died;
        /// <summary>(current, max) after any change. Drives health bars without polling.</summary>
        public event Action<float, float> Changed;

        public float Current { get; private set; }
        public float Max => maxHealth;
        public float Normalized => maxHealth > 0f ? Current / maxHealth : 0f;
        public bool IsAlive => Current > 0f;
        public bool Invulnerable { get; set; }
        /// <summary>Scales incoming damage (1 = normal). Blessings lower it for the player.</summary>
        public float DamageTakenMultiplier { get; set; } = 1f;
        /// <summary>Extra damage taken while the wicket beside this gate stands open (1 = normal).</summary>
        public float WicketDamageMultiplier { get; set; } = 1f;

        /// <summary>Protection for body shots only. Critical regions and non-bullet damage bypass it.</summary>
        public float BulletResistance { get; set; }
        public float ArmorReduction { get; set; }

        public bool CanTakeDamage => IsAlive && !Invulnerable && Time.time >= _invulnerableUntil;
        public int OwnerId => GetInstanceID();

        private float _invulnerableUntil;

        private void Awake() => Current = maxHealth;

        private void OnEnable()
        {
            if (resetOnEnable) ResetHealth();
        }

        /// <summary>Used by spawners to apply ScriptableObject stats to a pooled instance.</summary>
        public void SetMax(float max, bool refill = true)
        {
            maxHealth = Mathf.Max(1f, max);
            Current = refill ? maxHealth : Mathf.Min(Current, maxHealth);
            Changed?.Invoke(Current, maxHealth);
        }

        /// <summary>Puts life at an exact value, e.g. when a fight is taken up where it was left.</summary>
        public void SetCurrent(float value)
        {
            Current = Mathf.Clamp(value, 0f, maxHealth);
            Changed?.Invoke(Current, maxHealth);
        }

        public void ResetHealth()
        {
            Current = maxHealth;
            _invulnerableUntil = 0f;
            Changed?.Invoke(Current, maxHealth);
        }

        public void TakeDamage(in DamageInfo info)
        {
            if (!CanTakeDamage || info.Amount <= 0f) return;

            float dealt = info.Amount * DamageTakenMultiplier * WicketDamageMultiplier * (1f - Mathf.Clamp01(ArmorReduction));
            if (info.Type == DamageType.Bullet && !info.IsCritical)
                dealt *= 1f - Mathf.Clamp01(BulletResistance);
            float applied = Mathf.Min(Current, dealt);
            Current -= applied;
            if (invulnerabilityAfterHit > 0f) _invulnerableUntil = Time.time + invulnerabilityAfterHit;

            bool killed = Current <= 0f;
            Damaged?.Invoke(info);
            Changed?.Invoke(Current, maxHealth);
            if (damageReportChannel != null)
                damageReportChannel.Raise(new DamageReport(info.Point, dealt, info.IsCritical, killed, info.Source));
            if (killed) Died?.Invoke(info);
        }

        public void Heal(float amount)
        {
            if (!IsAlive || amount <= 0f) return;
            Current = Mathf.Min(maxHealth, Current + amount);
            Changed?.Invoke(Current, maxHealth);
        }
    }
}
