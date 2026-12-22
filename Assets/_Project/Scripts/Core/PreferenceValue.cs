using System;
using UnityEngine;

namespace SonKandil.Core
{
    /// <summary>A number the player may set in the menus. Kept between sessions.</summary>
    [CreateAssetMenu(menuName = "Son Kandil/Preference Value")]
    public sealed class PreferenceValue : ScriptableObject
    {
        [SerializeField] private string key = "SonKandil.Preference";
        [SerializeField] private float defaultValue = 1f, min = 0f, max = 1f;

        [NonSerialized] private bool _read;
        [NonSerialized] private float _value;

        public float Min => min;
        public float Max => max;

        public float Value
        {
            get
            {
                if (_read) return _value;
                _read = true;
                return _value = Mathf.Clamp(PlayerPrefs.GetFloat(key, defaultValue), min, max);
            }
            set
            {
                _read = true;
                _value = Mathf.Clamp(value, min, max);
                PlayerPrefs.SetFloat(key, _value);
            }
        }
    }
}
