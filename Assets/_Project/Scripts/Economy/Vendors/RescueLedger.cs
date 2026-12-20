using System;
using System.Collections.Generic;
using SonKandil.AI.Agents.Traveler;
using UnityEngine;

namespace SonKandil.Economy.Vendors
{
    /// <summary>
    /// Who has been brought in from the dark this run. Listens to the "profile rescued" channel and
    /// remembers each profile once; vendors and the ending read it. Lives in the scene, so restarting
    /// a run (which reloads the scene) clears it.
    /// </summary>
    public sealed class RescueLedger : MonoBehaviour
    {
        [SerializeField] private ProfileEventChannel profileRescued, profileLostForGood;
        [Tooltip("Optional: also counts nameless travelers (they open no stall but count for the ending).")]
        [SerializeField] private TravelerEventChannel travelerRescued;

        private readonly HashSet<TravelerProfile> _lost = new();
        private readonly List<TravelerProfile> _profiles = new();

        /// <summary>A new profile was rescued (raised once per profile).</summary>
        public event Action<TravelerProfile> Added;
        public event Action<TravelerProfile> LostForGood;

        public bool IsLostForGood(TravelerProfile profile) => profile != null && _lost.Contains(profile);

        public int ProfileCount => _profiles.Count;
        /// <summary>Every traveler that reached shelter, named or not.</summary>
        public int TravelersRescued { get; private set; }
        /// <summary>Only those brought through the wicket before sunrise can serve the guns.</summary>
        public int PowderCrew { get; private set; }
        public IReadOnlyList<TravelerProfile> Profiles => _profiles;

        public bool Has(TravelerProfile profile) => profile != null && _profiles.Contains(profile);

        private void OnEnable()
        {
            if (profileRescued != null) profileRescued.Raised += OnProfileRescued;
            if (profileLostForGood != null) profileLostForGood.Raised += OnProfileLost;
            if (travelerRescued != null) travelerRescued.Raised += OnTravelerRescued;
        }

        private void OnDisable()
        {
            if (profileRescued != null) profileRescued.Raised -= OnProfileRescued;
            if (profileLostForGood != null) profileLostForGood.Raised -= OnProfileLost;
            if (travelerRescued != null) travelerRescued.Raised -= OnTravelerRescued;
        }

        private void OnTravelerRescued(TravelerBrain traveler)
        {
            TravelersRescued++;
            if (traveler && traveler.IsInside) PowderCrew++;
        }

        private void OnProfileLost(TravelerProfile profile)
        {
            if (profile != null && !Has(profile) && _lost.Add(profile)) LostForGood?.Invoke(profile);
        }

        private void OnProfileRescued(TravelerProfile profile)
        {
            if (profile == null || Has(profile) || IsLostForGood(profile)) return;
            _profiles.Add(profile);
            Added?.Invoke(profile);
        }
    }
}
