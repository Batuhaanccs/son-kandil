using System;
using UnityEngine;

namespace SonKandil.Journey
{
    /// <summary>Crossfades between the walking theme and the fighting theme as encounters begin and end.</summary>
    public sealed class JourneyMusic : MonoBehaviour
    {
        [SerializeField] private Encounter[] encounters = Array.Empty<Encounter>();
        [SerializeField] private JourneyDirector director;
        [SerializeField] private AudioSource calm, fight;
        [SerializeField, Range(0, 1)] private float calmVolume = .5f, fightVolume = .62f;
        [SerializeField, Min(.1f)] private float fadeSeconds = 2f;
        private int _fights;

        private void OnEnable()
        {
            foreach (Encounter e in encounters) { e.Began += OnBegan; e.Won += OnWon; }
            director.PhaseChanged += OnPhase;
        }

        private void OnDisable()
        {
            foreach (Encounter e in encounters) { e.Began -= OnBegan; e.Won -= OnWon; }
            director.PhaseChanged -= OnPhase;
        }

        private void Start()
        {
            calm.volume = fight.volume = 0f;
            calm.Play();
        }

        private void OnBegan(Encounter e) { if (_fights++ == 0 && !fight.isPlaying) fight.Play(); }
        private void OnWon(Encounter e) => _fights = Mathf.Max(0, _fights - 1);
        private void OnPhase(JourneyPhase phase) { if (phase == JourneyPhase.Fallen) _fights = 0; }

        private void Update()
        {
            float step = Time.unscaledDeltaTime / fadeSeconds;
            calm.volume = Mathf.MoveTowards(calm.volume, _fights > 0 ? 0f : calmVolume, step);
            fight.volume = Mathf.MoveTowards(fight.volume, _fights > 0 ? fightVolume : 0f, step);
            if (_fights == 0 && fight.isPlaying && fight.volume <= 0f) fight.Stop();
        }
    }
}
