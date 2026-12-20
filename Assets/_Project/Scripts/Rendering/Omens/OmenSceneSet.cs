using System;
using SonKandil.Core.Omens;
using UnityEngine;

namespace SonKandil.Rendering
{
    /// <summary>
    /// Switches an omen's scene dressing on and off: fog banks, rain around the player, the
    /// looping weather bed. Objects appear at nightfall under their omen; particles stop emitting
    /// and loops fade out when the night ends, then the objects switch off.
    /// </summary>
    public sealed class OmenSceneSet : MonoBehaviour
    {
        [Serializable]
        private struct Entry
        {
            public NightOmen omen;
            [Tooltip("Switched on for the night (particle systems inside are stopped gracefully at the end).")]
            public GameObject[] objects;
            [Tooltip("Looping weather beds, faded in and out.")]
            public AudioSource[] loops;
            [Range(0f, 1f)] public float loopVolume;
        }

        [SerializeField] private OmenEventChannel omenChannel;
        [SerializeField] private Entry[] entries = Array.Empty<Entry>();
        [SerializeField, Min(0.01f)] private float fadeInSeconds = 4f;
        [SerializeField, Min(0.01f)] private float fadeOutSeconds = 5f;

        private int _active = -1;
        private int _fading = -1;
        private float _fadeLeft;

        private void Awake()
        {
            for (int i = 0; i < entries.Length; i++)
            {
                SetObjects(i, false);
                SetLoops(i, 0f, false);
            }
        }

        private void OnEnable()
        {
            if (omenChannel == null) return;
            omenChannel.Raised += OnOmen;
            // Sync to the channel either way: an End may have been missed while disabled.
            Activate(IndexOf(omenChannel.Current));
        }

        private void OnDisable()
        {
            if (omenChannel != null) omenChannel.Raised -= OnOmen;
        }

        private void OnOmen(OmenSignal signal)
        {
            if (signal.Type == OmenSignalType.Begin) Activate(IndexOf(signal.Omen));
            else if (signal.Type == OmenSignalType.End) Activate(-1);
        }

        private int IndexOf(NightOmen omen)
        {
            if (omen == null) return -1;
            for (int i = 0; i < entries.Length; i++) if (entries[i].omen == omen) return i;
            return -1;
        }

        private void Activate(int index)
        {
            if (index == _active) return;
            if (_fading >= 0) { SetObjects(_fading, false); SetLoops(_fading, 0f, false); }
            _fading = _active;
            _fadeLeft = fadeOutSeconds;
            if (_fading >= 0) StopParticles(_fading);
            _active = index;
            if (_active >= 0) { SetObjects(_active, true); SetLoops(_active, 0f, true); }
        }

        private void Update()
        {
            float dt = Time.unscaledDeltaTime;
            if (_active >= 0)
            {
                Entry e = entries[_active];
                if (e.loops != null)
                foreach (AudioSource a in e.loops)
                    if (a != null) a.volume = Mathf.MoveTowards(a.volume, e.loopVolume, e.loopVolume * dt / fadeInSeconds);
            }
            if (_fading < 0) return;
            _fadeLeft -= dt;
            float k = Mathf.Clamp01(_fadeLeft / fadeOutSeconds);
            // Fade down from wherever the bed had got to (a night can end before its fade-in did).
            if (entries[_fading].loops != null)
            foreach (AudioSource a in entries[_fading].loops) if (a != null) a.volume = Mathf.Min(a.volume, entries[_fading].loopVolume * k);
            if (_fadeLeft > 0f) return;
            SetObjects(_fading, false);
            SetLoops(_fading, 0f, false);
            _fading = -1;
        }

        private void SetObjects(int i, bool on)
        {
            if (entries[i].objects == null) return;
            foreach (GameObject go in entries[i].objects) if (go != null) go.SetActive(on);
        }

        private void StopParticles(int i)
        {
            if (entries[i].objects == null) return;
            foreach (GameObject go in entries[i].objects)
            {
                if (go == null) continue;
                foreach (ParticleSystem p in go.GetComponentsInChildren<ParticleSystem>())
                    p.Stop(true, ParticleSystemStopBehavior.StopEmitting);
            }
        }

        private void SetLoops(int i, float volume, bool playing)
        {
            if (entries[i].loops == null) return;
            foreach (AudioSource a in entries[i].loops)
            {
                if (a == null) continue;
                a.volume = volume;
                if (playing && !a.isPlaying) a.Play();
                else if (!playing && a.isPlaying) a.Stop();
            }
        }
    }
}
