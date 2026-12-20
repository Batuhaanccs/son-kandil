using SonKandil.Core.Audio;
using SonKandil.Core.Omens;
using UnityEngine;

namespace SonKandil.Rendering
{
    /// <summary>
    /// Plays particles and a sound when an omen moment happens (a gust's dust sheet and howl,
    /// thunder some time after the flash, the eclipse sting). Data-driven: one component per
    /// moment, filtered by signal type and optionally by omen.
    /// </summary>
    public sealed class OmenMomentFx : MonoBehaviour
    {
        [SerializeField] private OmenEventChannel omenChannel;
        [SerializeField] private OmenSignalType moment = OmenSignalType.Gust;
        [Tooltip("Only for this omen (empty = any omen).")]
        [SerializeField] private NightOmen onlyFor;

        [SerializeField] private ParticleSystem[] bursts = System.Array.Empty<ParticleSystem>();
        [SerializeField] private SoundEventChannel soundChannel;
        [Tooltip("One is picked at random each time.")]
        [SerializeField] private SoundCue[] cues = System.Array.Empty<SoundCue>();
        [Tooltip("Where the sound plays (empty = this transform). Use the player for weather heard everywhere.")]
        [SerializeField] private Transform soundAt;
        [Tooltip("Random delay before the sound, in seconds (thunder after lightning).")]
        [SerializeField] private Vector2 soundDelay = Vector2.zero;

        private float _soundAt = -1f;

        private void OnEnable() { if (omenChannel != null) omenChannel.Raised += OnOmen; }

        private void OnDisable()
        {
            if (omenChannel != null) omenChannel.Raised -= OnOmen;
            _soundAt = -1f;
        }

        private void OnOmen(OmenSignal signal)
        {
            if (signal.Type == OmenSignalType.End) { _soundAt = -1f; return; }
            if (signal.Type != moment || (onlyFor != null && signal.Omen != onlyFor)) return;
            if (bursts != null) foreach (ParticleSystem p in bursts) if (p != null) p.Play(true);
            if (cues == null || cues.Length == 0) return;
            float delay = Random.Range(Mathf.Min(soundDelay.x, soundDelay.y), Mathf.Max(soundDelay.x, soundDelay.y));
            if (delay <= 0f) PlaySound();
            else _soundAt = Time.time + delay;
        }

        private void Update()
        {
            if (_soundAt < 0f || Time.time < _soundAt) return;
            _soundAt = -1f;
            PlaySound();
        }

        private void PlaySound()
        {
            if (soundChannel == null || cues == null || cues.Length == 0) return;
            Transform at = soundAt != null ? soundAt : transform;
            soundChannel.Play(cues[Random.Range(0, cues.Length)], at.position);
        }
    }
}
