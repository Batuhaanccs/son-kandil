using SonKandil.Core.GameFlow;
using SonKandil.Core.Omens;
using SonKandil.Interaction;
using UnityEngine;

namespace SonKandil.Waves
{
    /// <summary>
    /// Plays out the current night's omen over time: wind gusts that blow out wall torches,
    /// lightning strikes and the eclipse peak. It only raises signals on the omen channel (and
    /// snuffs torches); lights, sounds and sensors react to the channel on their own.
    /// At dawn the keepers relight every torch.
    /// </summary>
    public sealed class OmenDirector : MonoBehaviour
    {
        [SerializeField] private OmenEventChannel omenChannel;
        [SerializeField] private GameStateEventChannel stateChannel;
        [SerializeField] private WallTorchSet torches;
        [Tooltip("Seconds between a gust's sound arriving and the torches going out.")]
        [SerializeField, Min(0f)] private float snuffDelay = 0.6f;
        [Tooltip("Shortest allowed gap between two gusts or two strikes, whatever the jitter.")]
        [SerializeField, Min(0.5f)] private float minimumGap = 4f;

        private NightOmen _omen;
        private float _elapsed;
        private float _nextGust;
        private float _nextLightning;
        private float _snuffAt = -1f;
        private bool _peakStarted;
        private bool _peakEnded;

        private void OnEnable()
        {
            if (omenChannel != null) omenChannel.Raised += OnOmen;
            if (stateChannel != null) stateChannel.Raised += OnState;
        }

        private void OnDisable()
        {
            if (omenChannel != null) omenChannel.Raised -= OnOmen;
            if (stateChannel != null) stateChannel.Raised -= OnState;
            _omen = null;
        }

        private void OnOmen(OmenSignal signal)
        {
            if (signal.Type == OmenSignalType.Begin) Begin(signal.Omen);
            else if (signal.Type == OmenSignalType.End) _omen = null;
        }

        private void OnState(GameStateChange change)
        {
            if (change.Paused || change.Current == GameState.Night) return;
            // Dawn, the day, a new run: every torch burns again.
            if (torches != null) torches.RelightAll(true);
        }

        private void Begin(NightOmen omen)
        {
            _omen = omen;
            _elapsed = 0f;
            _snuffAt = -1f;
            _peakStarted = _peakEnded = false;
            if (omen == null) return;
            _nextGust = omen.gustInterval > 0f ? omen.firstGust : float.PositiveInfinity;
            _nextLightning = omen.lightningInterval > 0f ? omen.firstLightning : float.PositiveInfinity;
        }

        private void Update()
        {
            if (_omen == null || omenChannel == null) return;
            _elapsed += Time.deltaTime;

            if (_elapsed >= _nextGust)
            {
                omenChannel.Send(_omen, OmenSignalType.Gust);
                _snuffAt = _elapsed + snuffDelay;
                _nextGust = _elapsed + Next(_omen.gustInterval, _omen.gustJitter);
            }
            if (_snuffAt >= 0f && _elapsed >= _snuffAt)
            {
                _snuffAt = -1f;
                if (torches != null) torches.SnuffRandom(_omen.torchesPerGust);
            }
            if (_elapsed >= _nextLightning)
            {
                omenChannel.Send(_omen, OmenSignalType.Lightning);
                _nextLightning = _elapsed + Next(_omen.lightningInterval, _omen.lightningJitter);
            }
            if (!_omen.hasPeak) return;
            if (!_peakStarted && _elapsed >= _omen.peakStart)
            {
                _peakStarted = true;
                omenChannel.Send(_omen, OmenSignalType.PeakBegin);
            }
            else if (_peakStarted && !_peakEnded && _elapsed >= _omen.peakStart + _omen.peakDuration)
            {
                _peakEnded = true;
                omenChannel.Send(_omen, OmenSignalType.PeakEnd);
            }
        }

        private float Next(float interval, float jitter) =>
            Mathf.Max(minimumGap, interval + Random.Range(-jitter, jitter));
    }
}
