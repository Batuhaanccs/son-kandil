using SonKandil.Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace SonKandil.UI
{
    /// <summary>Shows and changes one <see cref="PreferenceValue"/>.</summary>
    [RequireComponent(typeof(Slider))]
    public sealed class PreferenceSlider : MonoBehaviour
    {
        [SerializeField] private PreferenceValue preference;
        [SerializeField] private TMP_Text valueText;
        private Slider _slider;

        private void Awake()
        {
            _slider = GetComponent<Slider>();
            _slider.minValue = preference.Min;
            _slider.maxValue = preference.Max;
        }

        private void OnEnable()
        {
            _slider.SetValueWithoutNotify(preference.Value);
            Show();
            _slider.onValueChanged.AddListener(Change);
        }

        private void OnDisable() => _slider.onValueChanged.RemoveListener(Change);

        private void Change(float value)
        {
            preference.Value = value;
            Show();
        }

        private void Show()
        {
            if (valueText != null) valueText.SetText("%{0}", Mathf.Round(_slider.value * 100f));
        }
    }
}
