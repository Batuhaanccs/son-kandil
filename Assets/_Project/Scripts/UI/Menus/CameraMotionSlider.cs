using SonKandil.Core;
using UnityEngine;
using UnityEngine.UI;

namespace SonKandil.UI
{
    [RequireComponent(typeof(Slider))]
    public sealed class CameraMotionSlider : MonoBehaviour
    {
        [SerializeField] private CameraMotion settings;
        private Slider _slider;

        private void Awake() => _slider = GetComponent<Slider>();

        private void OnEnable()
        {
            if (settings == null) return;
            _slider.SetValueWithoutNotify(settings.Strength);
            _slider.onValueChanged.AddListener(SetStrength);
        }

        private void OnDisable() => _slider.onValueChanged.RemoveListener(SetStrength);
        private void SetStrength(float value) => settings.Strength = value;
    }
}
