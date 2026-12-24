using System;
using UnityEngine;

namespace SonKandil.Journey
{
    /// <summary>One theme at a time: walking, fighting, the lord's own and the dawn after the last page. Crossfades between them.</summary>
    public sealed class JourneyMusic : MonoBehaviour
    {
        [SerializeField] private Encounter[] encounters = Array.Empty<Encounter>();
        [SerializeField] private JourneyDirector director;
        [SerializeField] private JourneyContext context;
        [SerializeField] private AudioSource calm, fight, lord, dawn;
        [SerializeField, Range(0, 1)] private float calmVolume = .5f, fightVolume = .62f, lordVolume = .7f, dawnVolume = .7f;
        [SerializeField, Min(.1f)] private float fadeSeconds = 2f;

        private AudioSource[] _tracks;
        private float[] _volumes;
        private int _fights;
        private Lord _lord;

        /// <summary>The lord's own theme goes on without him while everything comes down.</summary>
        public bool Chase { get; set; }
        /// <summary>The sun has come up.</summary>
        public bool Morning { get; set; }

        private void Awake()
        {
            _tracks = new[] { calm, fight, lord, dawn };
            _volumes = new[] { calmVolume, fightVolume, lordVolume, dawnVolume };
            foreach (AudioSource t in _tracks) t.volume = 0f;
        }

        private void OnEnable()
        {
            foreach (Encounter e in encounters) { e.Began += OnBegan; e.Won += OnWon; }
            director.PhaseChanged += OnPhase;
            context.LordRose += OnLordRose;
            context.LordFell += OnLordFell;
        }

        private void OnDisable()
        {
            foreach (Encounter e in encounters) { e.Began -= OnBegan; e.Won -= OnWon; }
            director.PhaseChanged -= OnPhase;
            context.LordRose -= OnLordRose;
            context.LordFell -= OnLordFell;
        }

        private void OnBegan(Encounter e) => _fights++;
        private void OnWon(Encounter e) => _fights = Mathf.Max(0, _fights - 1);
        private void OnPhase(JourneyPhase phase) { if (phase == JourneyPhase.Fallen) _fights = 0; }
        private void OnLordRose(Lord mind) => _lord = mind;
        private void OnLordFell(Lord mind) => _lord = null;

        private AudioSource Wanted =>
            director.Phase == JourneyPhase.Epilogue || Morning ? dawn : Chase && director.Phase is not (JourneyPhase.Finished or JourneyPhase.Tale) || _lord != null && _lord.IsPresent && _lord.IsAlive ? lord : _fights > 0 ? fight : calm;

        private void Update()
        {
            AudioSource wanted = Wanted;
            float step = Time.unscaledDeltaTime / fadeSeconds;
            for (int i = 0; i < _tracks.Length; i++)
            {
                AudioSource t = _tracks[i];
                if (t == wanted && !t.isPlaying) t.Play();
                t.volume = Mathf.MoveTowards(t.volume, t == wanted ? _volumes[i] : 0f, step);
                if (t != wanted && t != calm && t.isPlaying && t.volume <= 0f) t.Stop();
            }
        }
    }
}
