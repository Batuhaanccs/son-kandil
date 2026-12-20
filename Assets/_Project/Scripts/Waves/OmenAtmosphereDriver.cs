using SonKandil.Core.GameFlow;
using SonKandil.Core.Omens;
using UnityEngine;

namespace SonKandil.Waves
{
    /// <summary>
    /// Feeds global atmospheric shader uniforms: wind intensity/speed for cloth banners (reactive to
    /// the active night omen — calm breeze on Durgun Ay, fierce whipping in Karayel and Kara Fırtına)
    /// and pre-dawn horizon warmth during the final 24 seconds before sunrise.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class OmenAtmosphereDriver : MonoBehaviour
    {
        [SerializeField] private OmenEventChannel omenChannel;
        [SerializeField] private GameStateEventChannel stateChannel;
        [SerializeField] private NightProgressEventChannel nightProgressChannel;
        [SerializeField, Min(5f)] private float preDawnSeconds = 24f;

        private static readonly int WindStrengthId = Shader.PropertyToID("_BannerWindStrength");
        private static readonly int WindSpeedId = Shader.PropertyToID("_BannerWindSpeed");
        private static readonly int PreDawnWarmthId = Shader.PropertyToID("_PreDawnWarmth");

        private float _targetWind = 0.22f;
        private float _targetSpeed = 2.4f;
        private float _curWind = 0.22f;
        private float _curSpeed = 2.4f;
        private float _targetDawn;
        private float _curDawn;

        private void OnEnable()
        {
            if (omenChannel != null) omenChannel.Raised += OnOmen;
            if (stateChannel != null) stateChannel.Raised += OnState;
            if (nightProgressChannel != null) nightProgressChannel.Raised += OnProgress;
            PushGlobals();
        }

        private void OnDisable()
        {
            if (omenChannel != null) omenChannel.Raised -= OnOmen;
            if (stateChannel != null) stateChannel.Raised -= OnState;
            if (nightProgressChannel != null) nightProgressChannel.Raised -= OnProgress;
            Shader.SetGlobalFloat(PreDawnWarmthId, 0f);
        }

        private void OnState(GameStateChange c)
        {
            if (c.Paused) return;
            if (c.Current == GameState.Prep || c.Current == GameState.MainMenu)
            {
                _targetWind = 0.24f;
                _targetSpeed = 2.4f;
                _targetDawn = 0f;
            }
            else if (c.Current == GameState.Dawn || c.Current == GameState.Win)
            {
                _targetWind = 0.18f;
                _targetSpeed = 2.0f;
                _targetDawn = 0.85f;
            }
        }

        private void OnOmen(OmenSignal signal)
        {
            if (signal.Type == OmenSignalType.End || signal.Omen == null)
            {
                _targetWind = 0.22f;
                _targetSpeed = 2.4f;
                return;
            }
            string name = signal.Omen.displayName ?? string.Empty;
            if (name.Contains("Karayel"))
            {
                _targetWind = 0.78f;
                _targetSpeed = 6.2f;
            }
            else if (name.Contains("Fırtına"))
            {
                _targetWind = 0.92f;
                _targetSpeed = 7.4f;
            }
            else if (name.Contains("Kanlı"))
            {
                _targetWind = signal.Type == OmenSignalType.PeakBegin ? 0.62f : 0.34f;
                _targetSpeed = signal.Type == OmenSignalType.PeakBegin ? 4.8f : 3.0f;
            }
            else if (name.Contains("Sis"))
            {
                _targetWind = 0.14f;
                _targetSpeed = 1.6f;
            }
            else
            {
                _targetWind = 0.22f;
                _targetSpeed = 2.3f;
            }
        }

        private void OnProgress(NightProgress progress)
        {
            if (progress.SecondsLeft <= preDawnSeconds && progress.SecondsLeft >= 0)
                _targetDawn = Mathf.Clamp01(1f - progress.SecondsLeft / preDawnSeconds);
            else
                _targetDawn = 0f;
        }

        private void Update()
        {
            float dt = Time.unscaledDeltaTime;
            _curWind = Mathf.MoveTowards(_curWind, _targetWind, dt * 0.45f);
            _curSpeed = Mathf.MoveTowards(_curSpeed, _targetSpeed, dt * 2.5f);
            _curDawn = Mathf.MoveTowards(_curDawn, _targetDawn, dt * 0.35f);
            PushGlobals();
        }

        private void PushGlobals()
        {
            Shader.SetGlobalFloat(WindStrengthId, _curWind);
            Shader.SetGlobalFloat(WindSpeedId, _curSpeed);
            Shader.SetGlobalFloat(PreDawnWarmthId, _curDawn);
        }
    }
}
