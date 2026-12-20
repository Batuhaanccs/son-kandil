using System;
using SonKandil.AI.Agents.Tepegoz;
using SonKandil.Core.GameFlow;
using SonKandil.Core.Omens;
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

        [Header("Dynamic Combat Tension (Music only)")]
        [SerializeField] private bool reactToCombatTension;
        [SerializeField] private OmenEventChannel omenChannel;
        [SerializeField, Range(1f, 1.15f)] private float eclipsePitch = 1.035f;
        [SerializeField, Range(1f, 1.15f)] private float enragePitch = 1.055f;
        [SerializeField, Range(1f, 1.3f)] private float tensionVolumeBoost = 1.12f;

        private AudioSource _a, _b;
        private AudioSource _active;
        private float _targetVolume;
        private bool _inEclipse;
        private bool _bossEnraged;
        private float _currentPitch = 1f;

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
            if (reactToCombatTension)
            {
                if (omenChannel != null) omenChannel.Raised += OnOmen;
                TepegozBrain.AnyEnraged += OnBossEnraged;
            }
            if (stateChannel == null) return;
            stateChannel.Raised += OnState;
            if (stateChannel.HasValue) OnState(stateChannel.Last);
        }

        private void OnDisable()
        {
            if (stateChannel != null) stateChannel.Raised -= OnState;
            if (omenChannel != null) omenChannel.Raised -= OnOmen;
            TepegozBrain.AnyEnraged -= OnBossEnraged;
        }

        private void OnOmen(OmenSignal signal)
        {
            if (signal.Type == OmenSignalType.PeakBegin) _inEclipse = true;
            else if (signal.Type == OmenSignalType.PeakEnd || signal.Type == OmenSignalType.End) _inEclipse = false;
        }

        private void OnBossEnraged(TepegozBrain _) => _bossEnraged = true;

        private void OnState(GameStateChange c)
        {
            if (c.Paused) return; // keep the music under the pause menu
            if (c.Current != GameState.Night) { _inEclipse = false; _bossEnraged = false; }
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
            float volBoost = reactToCombatTension && (_inEclipse || _bossEnraged) ? tensionVolumeBoost : 1f;
            float desiredVol = _active.clip != null ? Mathf.Clamp01(_targetVolume * volBoost) : 0f;
            _active.volume = Mathf.MoveTowards(_active.volume, desiredVol, step);
            other.volume = Mathf.MoveTowards(other.volume, 0f, step);
            if (other.isPlaying && other.volume <= 0f) other.Stop();

            if (reactToCombatTension)
            {
                float targetPitch = _bossEnraged ? enragePitch : _inEclipse ? eclipsePitch : 1f;
                _currentPitch = Mathf.MoveTowards(_currentPitch, targetPitch, Time.unscaledDeltaTime * 0.08f);
                _a.pitch = _b.pitch = _currentPitch;
            }
        }
    }
}
