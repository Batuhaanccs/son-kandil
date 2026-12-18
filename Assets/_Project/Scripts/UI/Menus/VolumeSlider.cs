using UnityEngine;
using UnityEngine.UI;

namespace SonKandil.UI
{
    /// <summary>
    /// Master volume slider for the menus. Saved between sessions (PlayerPrefs) and applied at start.
    /// Uses the listener volume for now; when the Audio Mixer arrives with the sound assets it will
    /// drive an exposed mixer parameter instead, without changing the menus.
    /// </summary>
    public sealed class VolumeSlider : MonoBehaviour
    {
        private const string Key = "volume.master";

        [SerializeField] private Slider slider;
        [SerializeField, Range(0, 1)] private float defaultVolume = 0.8f;

        private void Awake()
        {
            float v = PlayerPrefs.GetFloat(Key, defaultVolume);
            AudioListener.volume = v;
            slider.SetValueWithoutNotify(v);
            slider.onValueChanged.AddListener(OnChanged);
        }

        private void OnEnable() => slider.SetValueWithoutNotify(AudioListener.volume);

        private void OnChanged(float v)
        {
            AudioListener.volume = v;
            PlayerPrefs.SetFloat(Key, v);
        }
    }
}
