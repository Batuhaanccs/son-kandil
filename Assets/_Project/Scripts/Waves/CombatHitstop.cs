using SonKandil.AI.Agents.Tepegoz;
using SonKandil.Core;
using SonKandil.Core.GameFlow;
using UnityEngine;

namespace SonKandil.Waves
{
    /// <summary>
    /// Brief cinematic micro-hitstop (30–48 ms) on high-impact folklore climax moments:
    /// midair Tepegöz boulder shatters, [V] Kandil Parlaması shockwaves and Tepegöz enrage roar.
    /// Respects pause state (never overrides Time.timeScale == 0) and scales with <see cref="CameraMotion"/>.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class CombatHitstop : MonoBehaviour
    {
        [SerializeField] private GameStateEventChannel stateChannel;
        [SerializeField] private CameraMotion cameraMotion;
        [SerializeField, Range(0.02f, 0.25f)] private float slowTimeScale = 0.08f;
        [SerializeField, Min(0.01f)] private float rockBreakSeconds = 0.036f;
        [SerializeField, Min(0.01f)] private float flareSeconds = 0.044f;
        [SerializeField, Min(0.01f)] private float bossEnrageSeconds = 0.048f;
        [SerializeField, Min(0.1f)] private float minInterval = 0.4f;

        private bool _paused;
        private bool _active;
        private float _restoreAt;
        private float _lastTrigger = float.NegativeInfinity;

        private void OnEnable()
        {
            if (stateChannel != null) stateChannel.Raised += OnState;
            TepegozBrain.AnyRockIntercepted += OnRockIntercepted;
            TepegozBrain.AnyEnraged += OnBossEnraged;
            KandilFlare.AnyFlareUnleashed += OnFlareUnleashed;
        }

        private void OnDisable()
        {
            if (stateChannel != null) stateChannel.Raised -= OnState;
            TepegozBrain.AnyRockIntercepted -= OnRockIntercepted;
            TepegozBrain.AnyEnraged -= OnBossEnraged;
            KandilFlare.AnyFlareUnleashed -= OnFlareUnleashed;
            RestoreIfActive();
        }

        private void OnState(GameStateChange c)
        {
            _paused = c.Paused || c.Current == GameState.MainMenu || c.Current == GameState.Dawn
                || c.Current == GameState.Win || c.Current == GameState.Lose;
            if (_paused) _active = false; // let GameStateManager own pause timeScale
        }

        private void OnRockIntercepted(TepegozBrain _) => Pulse(rockBreakSeconds);
        private void OnBossEnraged(TepegozBrain _) => Pulse(bossEnrageSeconds);
        private void OnFlareUnleashed(Vector3 _, int __) => Pulse(flareSeconds);

        private void Pulse(float duration)
        {
            if (_paused || Time.timeScale <= 0.001f) return;
            float motion = cameraMotion != null ? cameraMotion.Strength : 1f;
            if (motion < 0.05f) return;
            if (Time.unscaledTime - _lastTrigger < minInterval) return;

            _lastTrigger = Time.unscaledTime;
            _active = true;
            _restoreAt = Time.unscaledTime + duration * Mathf.Lerp(0.45f, 1f, motion);
            Time.timeScale = slowTimeScale;
        }

        private void Update()
        {
            if (!_active) return;
            if (_paused) { _active = false; return; }
            if (Time.unscaledTime >= _restoreAt) RestoreIfActive();
        }

        private void RestoreIfActive()
        {
            if (!_active) return;
            _active = false;
            if (!_paused && Time.timeScale > 0f) Time.timeScale = 1f;
        }
    }
}
