using System.Collections.Generic;
using SonKandil.AI.Agents;
using SonKandil.AI.Agents.AlKarisi;
using SonKandil.AI.Agents.Guard;
using SonKandil.AI.Agents.Gulyabani;
using SonKandil.AI.Agents.Tepegoz;
using SonKandil.AI.Agents.Traveler;
using SonKandil.Core.GameFlow;
using SonKandil.Waves;
using UnityEngine;

namespace SonKandil.UI
{
    /// <summary>
    /// Drives living caravanserai character callouts via <see cref="WorldCalloutView"/>:
    /// merchants greet the watchman in Prep when approached; guards shout elite/boss warnings at
    /// night; waiting travelers call out from the wicket gate; everyone reacts to Kandil Flare,
    /// Boiling Pitch and the final 18 seconds before dawn. Heavily throttled to never feel noisy.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class CaravanseraiBarks : MonoBehaviour
    {
        [System.Serializable]
        public struct VendorBark
        {
            public Transform stall;
            public string speaker;
            public string[] lines;
        }

        [Header("References")]
        [SerializeField] private WorldCalloutView calloutView;
        [SerializeField] private GameStateEventChannel stateChannel;
        [SerializeField] private NightProgressEventChannel nightProgressChannel;
        [SerializeField] private TravelerEventChannel travelerRescuedChannel;
        [SerializeField] private GuardRoster guardRoster;
        [SerializeField] private Transform hanciAnchor;
        [SerializeField] private VendorBark[] vendors;

        [Header("Tuning")]
        [SerializeField, Min(2f)] private float vendorGreetRadius = 6.2f;
        [SerializeField, Min(1f)] private float scanInterval = 0.7f;
        [SerializeField, Min(1f)] private float globalCooldown = 4.2f;
        [SerializeField] private int dawnWarningSeconds = 18;

        private GameState _state;
        private float _nextScan;
        private float _nextGlobalBark;
        private bool _dawnShouted;
        private readonly HashSet<int> _greetedVendors = new();
        private readonly HashSet<IEliteAgent> _announcedElites = new();
        private readonly HashSet<TravelerBrain> _calledTravelers = new();

        private void OnEnable()
        {
            if (stateChannel != null) stateChannel.Raised += OnState;
            if (nightProgressChannel != null) nightProgressChannel.Raised += OnProgress;
            if (travelerRescuedChannel != null) travelerRescuedChannel.Raised += OnRescued;
            KandilFlare.AnyFlareUnleashed += OnFlareUnleashed;
            PitchCauldron.AnyCauldronPoured += OnCauldronPoured;
        }

        private void OnDisable()
        {
            if (stateChannel != null) stateChannel.Raised -= OnState;
            if (nightProgressChannel != null) nightProgressChannel.Raised -= OnProgress;
            if (travelerRescuedChannel != null) travelerRescuedChannel.Raised -= OnRescued;
            KandilFlare.AnyFlareUnleashed -= OnFlareUnleashed;
            PitchCauldron.AnyCauldronPoured -= OnCauldronPoured;
        }

        private void OnState(GameStateChange c)
        {
            if (c.Paused || c.Previous == c.Current) return;
            _state = c.Current;
            _greetedVendors.Clear();
            _announcedElites.Clear();
            _calledTravelers.Clear();
            _dawnShouted = false;
            if (calloutView != null && c.Current != GameState.Night && c.Current != GameState.Prep)
                calloutView.ClearAll();
        }

        private void OnProgress(NightProgress p)
        {
            if (_state != GameState.Night || _dawnShouted || p.SecondsLeft > dawnWarningSeconds || p.SecondsLeft <= 2) return;
            _dawnShouted = true;
            Transform anchor = PickSpeakerAnchor(preferGuard: true);
            calloutView?.Show(anchor, anchor == hanciAnchor ? "Hancı" : "Muhafız", "Ufuk ağardı, şafak söküyor! Dayanın!", 3.6f, urgent: true);
            _nextGlobalBark = Time.time + 3f;
        }

        private void OnRescued(TravelerBrain t)
        {
            if (_state != GameState.Night || t == null || calloutView == null) return;
            string name = t.IsAnonymous ? "Yolcu" : t.DisplayName;
            calloutView.Show(t.transform, name, "Allah razı olsun, içeri girdim!", 3.0f, urgent: false);
        }

        private void OnFlareUnleashed(Vector3 _, int hits)
        {
            if (calloutView == null) return;
            Transform anchor = PickSpeakerAnchor(preferGuard: true);
            string line = hits > 0 ? "Kandil parladı! Sürü geriye savruldu!" : "Son Kandil alevlendi, karanlık dağılıyor!";
            calloutView.Show(anchor, anchor == hanciAnchor ? "Hancı" : "Muhafız", line, 3.2f, urgent: true);
            _nextGlobalBark = Time.time + 3.5f;
        }

        private void OnCauldronPoured(Vector3 _)
        {
            if (calloutView == null) return;
            Transform anchor = PickSpeakerAnchor(preferGuard: true);
            calloutView.Show(anchor, "Muhafız", "Zift döküldü! Kapı önü tutuştu!", 3.0f, urgent: false);
            _nextGlobalBark = Time.time + 3.5f;
        }

        private void Update()
        {
            if (calloutView == null || Time.timeScale <= 0f || Time.time < _nextScan) return;
            _nextScan = Time.time + scanInterval;

            if (_state == GameState.Prep)
                ScanPrepVendors();
            else if (_state == GameState.Night)
                ScanNightAlerts();
        }

        private void ScanPrepVendors()
        {
            if (vendors == null || vendors.Length == 0 || Time.time < _nextGlobalBark) return;
            Camera cam = Camera.main;
            if (cam == null) return;
            Vector3 p = cam.transform.position;
            float rSq = vendorGreetRadius * vendorGreetRadius;

            for (int i = 0; i < vendors.Length; i++)
            {
                if (_greetedVendors.Contains(i)) continue;
                VendorBark v = vendors[i];
                if (v.stall == null || !v.stall.gameObject.activeInHierarchy || v.lines == null || v.lines.Length == 0) continue;
                Vector3 d = v.stall.position - p;
                d.y = 0f;
                if (d.sqrMagnitude > rSq) continue;

                _greetedVendors.Add(i);
                string line = v.lines[Random.Range(0, v.lines.Length)];
                calloutView.Show(v.stall, v.speaker, line, 3.6f, urgent: false);
                _nextGlobalBark = Time.time + globalCooldown;
                return;
            }
        }

        private void ScanNightAlerts()
        {
            // 1. Announce newly spawned elites immediately (highest priority).
            var elites = EliteRegistry.All;
            for (int i = 0; i < elites.Count; i++)
            {
                IEliteAgent e = elites[i];
                if (e == null || !_announcedElites.Add(e)) continue;
                Transform anchor = PickSpeakerAnchor(preferGuard: true);
                if (e is TepegozBrain)
                {
                    calloutView.Show(anchor, "Muhafız", "TEPEGÖZ GELİYOR! Gözüne nişan al!", 4.0f, urgent: true);
                    _nextGlobalBark = Time.time + 4f;
                    return;
                }
                if (e is AlKarisiBrain)
                {
                    calloutView.Show(anchor, "Muhafız", "Al Karısı kandile süzülüyor! Gözünü ayırma!", 3.6f, urgent: true);
                    _nextGlobalBark = Time.time + 3.5f;
                    return;
                }
                if (e is GulyabaniBrain)
                {
                    calloutView.Show(anchor, "Muhafız", "Gulyabani kumda kol geziyor, açıkta kalma!", 3.4f, urgent: true);
                    _nextGlobalBark = Time.time + 3.5f;
                    return;
                }
            }

            if (Time.time < _nextGlobalBark) return;

            // 2. Traveler waiting outside the closed wicket gate cries for help.
            var travelers = TravelerRegistry.All;
            for (int i = 0; i < travelers.Count; i++)
            {
                TravelerBrain t = travelers[i];
                if (t == null || !t.isActiveAndEnabled || !t.IsWaiting || !_calledTravelers.Add(t)) continue;
                string name = t.IsAnonymous ? "Yolcu" : t.DisplayName;
                calloutView.Show(t.transform, name, "Kapıcı! Küçük kapıyı açın, arkamdalar!", 3.5f, urgent: true);
                _nextGlobalBark = Time.time + globalCooldown;
                return;
            }
        }

        private Transform PickSpeakerAnchor(bool preferGuard)
        {
            if (preferGuard && guardRoster != null && guardRoster.Guards != null)
            {
                var guards = guardRoster.Guards;
                Camera cam = Camera.main;
                Transform best = null;
                float bestDist = float.MaxValue;
                for (int i = 0; i < guards.Count; i++)
                {
                    GuardBrain g = guards[i];
                    if (g == null || !g.isActiveAndEnabled || g.Health == null || !g.Health.IsAlive) continue;
                    float d = cam != null ? (g.transform.position - cam.transform.position).sqrMagnitude : 0f;
                    if (d < bestDist) { bestDist = d; best = g.transform; }
                }
                if (best != null) return best;
            }
            return hanciAnchor != null ? hanciAnchor : transform;
        }
    }
}
