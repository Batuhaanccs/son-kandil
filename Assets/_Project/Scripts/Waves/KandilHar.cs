using SonKandil.AI.Agents.Tepegoz;
using SonKandil.Combat;
using SonKandil.Core.Events;
using SonKandil.Core.GameFlow;
using SonKandil.Economy;
using SonKandil.Interaction;
using UnityEngine;

namespace SonKandil.Waves
{
    /// <summary>
    /// Kandil Har (flame momentum): consecutive player kills, critical hits and relighting
    /// wind-snuffed wall torches stoke the courtyard kandil from 0 to 1. Higher Har widens
    /// the kandil's light radius and speeds up weapon reloads via <see cref="harChannel"/>.
    /// Relighting a Karayel-snuffed torch also pays a small gold bonus.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class KandilHar : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private DamageEventChannel damageChannel;
        [SerializeField] private GameObject trackedPlayer;
        [SerializeField] private Kandil kandil;
        [SerializeField] private WallTorchSet wallTorches;
        [SerializeField] private GoldWallet wallet;
        [SerializeField] private GameStateEventChannel stateChannel;
        [SerializeField] private FloatEventChannel harChannel;

        [Header("Tuning")]
        [SerializeField, Range(0f, 0.5f)] private float killGain = 0.14f;
        [SerializeField, Range(0f, 0.3f)] private float criticalGain = 0.05f;
        [SerializeField, Range(0f, 0.5f)] private float torchRelightGain = 0.24f;
        [SerializeField, Min(0)] private int torchRelightGold = 5;
        [SerializeField, Range(0f, 0.5f)] private float rockInterceptGain = 0.30f;
        [SerializeField, Min(0)] private int rockInterceptGold = 15;
        [SerializeField, Min(0.5f)] private float holdSeconds = 4.5f;
        [SerializeField, Min(0.01f)] private float decayPerSecond = 0.14f;

        private float _har;
        private float _lastReported = -1f;
        private float _lastGainTime = float.NegativeInfinity;
        private bool _inNight;

        public float Value => _har;
        public bool IsReadyForFlare => _inNight && _har >= 0.995f && (kandil == null || !kandil.IsSnuffed);

        /// <summary>Consumes a full Har meter to unleash Kandil Parlaması.</summary>
        public bool TryConsumeFullHar()
        {
            if (!IsReadyForFlare) return false;
            ResetHar();
            return true;
        }

        private void OnEnable()
        {
            if (damageChannel != null) damageChannel.Raised += OnDamage;
            if (wallTorches != null) wallTorches.AnyRelitByPlayer += OnTorchRelit;
            if (stateChannel != null) stateChannel.Raised += OnStateChanged;
            if (kandil != null) kandil.SnuffedChanged += OnKandilSnuffed;
            TepegozBrain.AnyRockIntercepted += OnRockIntercepted;
            Publish(true);
        }

        private void OnDisable()
        {
            if (damageChannel != null) damageChannel.Raised -= OnDamage;
            if (wallTorches != null) wallTorches.AnyRelitByPlayer -= OnTorchRelit;
            if (stateChannel != null) stateChannel.Raised -= OnStateChanged;
            if (kandil != null) kandil.SnuffedChanged -= OnKandilSnuffed;
            TepegozBrain.AnyRockIntercepted -= OnRockIntercepted;
            ResetHar();
        }

        private void OnStateChanged(GameStateChange change)
        {
            if (change.Paused) return;
            _inNight = change.Current == GameState.Night;
            if (!_inNight) ResetHar();
        }

        private void OnKandilSnuffed(bool snuffed)
        {
            if (snuffed) ResetHar();
        }

        private void OnDamage(DamageReport report)
        {
            if (!_inNight) return;
            if (kandil != null && kandil.IsSnuffed) return;
            if (trackedPlayer != null && report.Source != trackedPlayer) return;

            float gain = 0f;
            if (report.Killed) gain += killGain;
            if (report.IsCritical) gain += criticalGain;
            if (gain > 0f) AddHar(gain);
        }

        private void OnTorchRelit(WallTorch _)
        {
            if (wallet != null && torchRelightGold > 0) wallet.Add(torchRelightGold);
            if (_inNight && (kandil == null || !kandil.IsSnuffed)) AddHar(torchRelightGain);
        }

        private void OnRockIntercepted(TepegozBrain _)
        {
            if (wallet != null && rockInterceptGold > 0) wallet.Add(rockInterceptGold);
            if (_inNight && (kandil == null || !kandil.IsSnuffed)) AddHar(rockInterceptGain);
        }

        public void AddHar(float amount)
        {
            if (amount <= 0f) return;
            _har = Mathf.Clamp01(_har + amount);
            _lastGainTime = Time.time;
            Publish(false);
        }

        private void ResetHar()
        {
            _har = 0f;
            Publish(true);
        }

        private void Update()
        {
            if (_har <= 0f) return;
            if (!_inNight || (kandil != null && kandil.IsSnuffed))
            {
                ResetHar();
                return;
            }
            if (Time.time - _lastGainTime < holdSeconds) return;
            _har = Mathf.Max(0f, _har - decayPerSecond * Time.deltaTime);
            Publish(false);
        }

        private void Publish(bool force)
        {
            if (kandil != null) kandil.HarLevel = _har;
            if (!force && Mathf.Abs(_har - _lastReported) < 0.005f) return;
            _lastReported = _har;
            if (harChannel != null) harChannel.Raise(_har);
        }
    }
}
