using System;
using SonKandil.Core.GameFlow;
using SonKandil.Waves;
using UnityEngine;
using UnityEngine.Audio;

namespace SonKandil.Audio
{
    /// <summary>
    /// Music or ambience that follows the game state: each state names a looping clip and a volume,
    /// and a change cross-fades between two sources. One instance runs the score (Music group),
    /// another the night ambience (Ambience group). A night can override the clip (the final night
    /// gets the boss theme). Unscaled time, so the dawn summary does not freeze a fade.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class StateAudioLoops : MonoBehaviour
    {
        [Serializable]
        private struct Entry
        {
            public GameState state;
            public AudioClip clip;
            [Range(0f, 1f)] public float volume;
            [Tooltip("-1 = every night. Otherwise this entry only applies on that 0-based night.")]
            public int nightIndex;
        }

        [SerializeField] private GameStateEventChannel stateChannel;
        [Tooltip("Use the same night sequence as the director for recurring tracks in endless mode.")]
        [SerializeField] private RunData run;
        [SerializeField] private AudioMixerGroup output;
        [SerializeField] private Entry[] entries;
        [SerializeField, Min(0f)] private float fadeSeconds = 2.5f;
        [Tooltip("Keep playing the current clip when the new state asks for the same one.")]
        [SerializeField] private bool continueSameClip = true;

        private AudioSource _a, _b;
        private AudioSource _active;
        private float _targetVolume;

        private void Awake()
        {
            _a = MakeSource("Loop A");
            _b = MakeSource("Loop B");
            _active = _a;
        }

        private AudioSource MakeSource(string n)
        {
            var go = new GameObject(n);
            go.transform.SetParent(transform, false);
            var s = go.AddComponent<AudioSource>();
            s.loop = true; s.playOnAwake = false; s.spatialBlend = 0f; s.volume = 0f;
            s.ignoreListenerPause = true; // the score carries on under the pause menu
            s.outputAudioMixerGroup = output;
            return s;
        }

        private void OnEnable()
        {
            if (stateChannel == null) return;
            stateChannel.Raised += OnState;
            if (stateChannel.HasValue) OnState(stateChannel.Last);
        }

        private void OnDisable() { if (stateChannel != null) stateChannel.Raised -= OnState; }

        private void OnState(GameStateChange c)
        {
            if (c.Paused) return; // keep the music under the pause menu
            int night = run != null ? run.TemplateIndex(c.NightIndex, c.Endless) : c.NightIndex;
            Entry? pick = null;
            foreach (var e in entries)
            {
                if (e.state != c.Current) continue;
                if (e.nightIndex >= 0 && e.nightIndex != night) continue;
                // A night-specific entry beats a generic one.
                if (pick == null || (e.nightIndex >= 0 && pick.Value.nightIndex < 0)) pick = e;
            }
            AudioClip clip = pick?.clip;
            _targetVolume = pick?.volume ?? 0f;

            if (clip != null && continueSameClip && _active.clip == clip && _active.isPlaying) return;
            var next = _active == _a ? _b : _a;
            // Quick A -> B -> A: the clip still fading out is the one we want; bring it back up.
            if (clip != null && next.clip == clip && next.isPlaying) { _active = next; return; }
            next.clip = clip;
            next.volume = 0f;
            if (clip != null) next.Play(); else next.Stop();
            _active = next;
        }

        private void Update()
        {
            float step = fadeSeconds <= 0f ? 1f : Time.unscaledDeltaTime / fadeSeconds;
            var other = _active == _a ? _b : _a;
            _active.volume = Mathf.MoveTowards(_active.volume, _active.clip != null ? _targetVolume : 0f, step);
            other.volume = Mathf.MoveTowards(other.volume, 0f, step);
            if (other.isPlaying && other.volume <= 0f) other.Stop();
        }
    }
}
