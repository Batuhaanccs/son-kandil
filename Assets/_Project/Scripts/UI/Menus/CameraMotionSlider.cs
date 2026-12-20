using SonKandil.Core;
using UnityEngine;
using UnityEngine.UI;

namespace SonKandil.UI
{
    [RequireComponent(typeof(Slider))]
    public sealed class CameraMotionSlider : MonoBehaviour
    {
        [SerializeField] private CameraMotion settings;
        [SerializeField] private TMPro.TMP_Text valueText;
        private Slider _slider;

        private void Awake() => _slider = GetComponent<Slider>();

        private void OnEnable()
        {
            if (settings == null) return;
            _slider.SetValueWithoutNotify(settings.Strength);
            ShowValue();
            _slider.onValueChanged.AddListener(SetStrength);
        }

        private void OnDisable() => _slider.onValueChanged.RemoveListener(SetStrength);
        private void ShowValue()
        {
            if (valueText) valueText.SetText("%{0}", Mathf.Round(_slider.normalizedValue * 100));
        }

        private void SetStrength(float value)
        {
            settings.Strength = value;
            ShowValue();
        }
    }
}

