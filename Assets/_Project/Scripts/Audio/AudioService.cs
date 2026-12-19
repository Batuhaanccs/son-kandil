using System.Collections.Generic;
using SonKandil.Core.Audio;
using UnityEngine;

namespace SonKandil.Audio
{
    /// <summary>
    /// Plays every <see cref="SoundRequest"/> raised on the sound channel from a fixed pool of
    /// AudioSources (no allocation while playing). Applies each cue's 3D settings, mixer group,
    /// random pitch/volume and rate limit. When every voice is busy the request steals the voice
    /// that is closest to finishing, unless the new cue is less important.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class AudioService : MonoBehaviour
    {
        [SerializeField] private SoundEventChannel channel;
        [SerializeField, Range(4, 64)] private int voices = 24;

        private AudioSource[] _sources;
        private readonly Dictionary<SoundCue, float> _lastPlayed = new();

        private void Awake()
        {
            _sources = new AudioSource[voices];
            for (int i = 0; i < voices; i++)
            {
                var go = new GameObject("Voice " + i);
                go.transform.SetParent(transform, false);
                var s = go.AddComponent<AudioSource>();
                s.playOnAwake = false;
                s.rolloffMode = AudioRolloffMode.Logarithmic;
                s.dopplerLevel = 0f;
                _sources[i] = s;
            }
        }

        private void OnEnable() { if (channel != null) channel.Raised += Play; }
        private void OnDisable() { if (channel != null) channel.Raised -= Play; }

        private void Play(SoundRequest r)
        {
            var cue = r.Cue;
            if (cue == null) return;
            float now = Time.unscaledTime;
            if (cue.minInterval > 0f && _lastPlayed.TryGetValue(cue, out float last) && now - last < cue.minInterval) return;

            AudioClip clip = cue.PickClip();
            if (clip == null) return;

            AudioSource s = PickVoice(cue.priority);
            if (s == null) return;
            _lastPlayed[cue] = now;

            s.transform.position = r.Position;
            s.clip = clip;
            s.outputAudioMixerGroup = cue.output;
            s.spatialBlend = cue.spatialBlend;
            s.minDistance = cue.minDistance;
            s.maxDistance = cue.maxDistance;
            s.priority = cue.priority;
            s.ignoreListenerPause = cue.ignorePause;
            s.volume = Random.Range(cue.volume.x, cue.volume.y) * r.VolumeScale;
            s.pitch = Random.Range(cue.pitch.x, cue.pitch.y);
            s.Play();
        }

        private AudioSource PickVoice(int priority)
        {
            AudioSource best = null;
            float bestRemaining = float.MaxValue;
            foreach (var s in _sources)
            {
                if (!s.isPlaying) return s;
                if (s.priority < priority) continue; // never cut a more important sound
                float remaining = s.clip == null ? 0f : (s.clip.length - s.time) / Mathf.Max(0.01f, Mathf.Abs(s.pitch));
                if (remaining < bestRemaining) { bestRemaining = remaining; best = s; }
            }
            return best;
        }
    }
}
