using UnityEngine;
using UnityEngine.Audio;
using UnityEngine.UI;

namespace SonKandil.UI
{
    /// <summary>
    /// Volume slider for the menus. Drives an exposed Audio Mixer parameter (in decibels), so the
    /// same component works for master, music or effects. Saved between sessions (PlayerPrefs).
    /// Without a mixer it falls back to the listener volume.
    /// </summary>
    public sealed class VolumeSlider : MonoBehaviour
    {
        [SerializeField] private Slider slider;
        [SerializeField] private AudioMixer mixer;
        [Tooltip("Exposed mixer parameter, e.g. MasterVolume, MusicVolume, SfxVolume.")]
        [SerializeField] private string parameter = "MasterVolume";
        [SerializeField, Range(0, 1)] private float defaultVolume = 0.8f;

        // The master key keeps its old name so settings saved before the mixer still load.
        private string Key => parameter == "MasterVolume" ? "volume.master" : "volume." + parameter;

        [SerializeField] private TMPro.TMP_Text valueText;
        private void Awake() => slider.onValueChanged.AddListener(OnChanged);

        // Mixer parameters cannot be set reliably in Awake, so the saved value is applied in Start.
        internal void RestoreVolume() => Apply(PlayerPrefs.GetFloat(Key, defaultVolume));

        private void OnEnable()
        {
            slider.SetValueWithoutNotify(PlayerPrefs.GetFloat(Key, defaultVolume));
            ShowValue();
        }

        private void ShowValue()
        {
            if (valueText) valueText.SetText("%{0}", Mathf.Round(slider.normalizedValue * 100));
        }

        private void OnChanged(float v)
        {
            Apply(v);
            PlayerPrefs.SetFloat(Key, v);
        }

        private void Apply(float v)
        {
            slider.SetValueWithoutNotify(v);
            ShowValue();
            if (mixer == null) { AudioListener.volume = v; return; }
            // Perceptual curve: slider 0..1 maps to -80..0 dB on a log scale.
            mixer.SetFloat(parameter, v > 0.0001f ? Mathf.Log10(v) * 20f : -80f);
        }
    }
}


