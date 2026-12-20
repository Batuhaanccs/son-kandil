using SonKandil.Core.Events;
using TMPro;
using UnityEngine;

namespace SonKandil.UI
{
    /// <summary>
    /// Ability hint showing a live countdown while cooling down and a brief brass flash when ready.
    /// The channel carries the cooldown length in seconds (0 = ready).
    /// </summary>
    public sealed class CooldownLabel : MonoBehaviour
    {
        [SerializeField] private FloatEventChannel cooldownChannel;
        [SerializeField] private TMP_Text label;
        [SerializeField] private Color readyColor = new Color(0.95f, 0.9f, 0.8f);
        [SerializeField] private Color flashColor = new Color32(255, 206, 118, 255);
        [SerializeField] private Color coolingColor = new Color(0.55f, 0.52f, 0.48f, 0.7f);
        [SerializeField, Min(0.05f)] private float readyFlashSeconds = 0.35f;

        private string _baseText;
        private float _remaining;
        private float _flash;
        private int _lastTenths = -1;
        private bool _wasCooling;

        private void Awake()
        {
            if (label != null) _baseText = label.text;
        }

        private void OnEnable()
        {
            if (cooldownChannel != null) cooldownChannel.Raised += OnCooldown;
            _remaining = 0f;
            _flash = 0f;
            _wasCooling = false;
            ApplyReady();
        }

        private void OnDisable()
        {
            if (cooldownChannel != null) cooldownChannel.Raised -= OnCooldown;
        }

        private void OnCooldown(float seconds)
        {
            if (seconds > 0f)
            {
                _remaining = seconds;
                _wasCooling = true;
                _flash = 0f;
                _lastTenths = -1;
                if (label != null) label.color = coolingColor;
                UpdateCountdownText();
            }
            else
            {
                _remaining = 0f;
                if (_wasCooling)
                {
                    _wasCooling = false;
                    _flash = readyFlashSeconds;
                }
                ApplyReady();
            }
        }

        private void Update()
        {
            if (_remaining > 0f)
            {
                _remaining = Mathf.Max(0f, _remaining - Time.deltaTime);
                if (_remaining <= 0f)
                {
                    _wasCooling = false;
                    _flash = readyFlashSeconds;
                    ApplyReady();
                }
                else
                {
                    UpdateCountdownText();
                }
                return;
            }

            if (_flash > 0f && label != null)
            {
                _flash = Mathf.Max(0f, _flash - Time.deltaTime);
                float t = _flash / readyFlashSeconds;
                label.color = Color.Lerp(readyColor, flashColor, t);
            }
        }

        private void UpdateCountdownText()
        {
            if (label == null) return;
            int tenths = Mathf.CeilToInt(_remaining * 10f);
            if (tenths == _lastTenths) return;
            _lastTenths = tenths;
            string prefix = string.IsNullOrEmpty(_baseText) ? "[F] Atıl" : _baseText;
            label.text = $"{prefix} · {tenths * 0.1f:0.0}s";
        }

        private void ApplyReady()
        {
            if (label == null) return;
            if (!string.IsNullOrEmpty(_baseText)) label.text = _baseText;
            label.color = _flash > 0f ? flashColor : readyColor;
            _lastTenths = -1;
        }
    }
}
