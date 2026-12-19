using SonKandil.Combat;
using SonKandil.Core.Audio;
using UnityEngine;

namespace SonKandil.Audio
{
    /// <summary>
    /// Voices a <see cref="Health"/>: a hurt sound when it takes damage (rate-limited by the cue)
    /// and a death sound when it dies. Works for the player, the elites and anything else with Health.
    /// </summary>
    public sealed class HealthAudio : MonoBehaviour
    {
        [SerializeField] private Health health;
        [SerializeField] private SoundEventChannel channel;
        [SerializeField] private SoundCue hurtCue;
        [SerializeField] private SoundCue deathCue;
        [Tooltip("Damage below this does not make a hurt sound.")]
        [SerializeField, Min(0f)] private float minDamage = 1f;

        private void Reset() => health = GetComponent<Health>();

        private void OnEnable()
        {
            if (health == null) return;
            health.Damaged += OnDamaged;
            health.Died += OnDied;
        }

        private void OnDisable()
        {
            if (health == null) return;
            health.Damaged -= OnDamaged;
            health.Died -= OnDied;
        }

        private void OnDamaged(DamageInfo info)
        {
            if (info.Amount < minDamage || health.Current <= 0f) return;
            channel.Play(hurtCue, transform.position + Vector3.up);
        }

        private void OnDied(DamageInfo info) => channel.Play(deathCue, transform.position + Vector3.up);
    }
}
