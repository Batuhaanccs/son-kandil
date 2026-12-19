using System;
using UnityEngine;

namespace SonKandil.Core
{
    [CreateAssetMenu(menuName = "Son Kandil/Camera Motion")]
    public sealed class CameraMotion : ScriptableObject
    {
        private const string Key = "SonKandil.CameraMotion";
        [SerializeField, Range(0, 1)] private float defaultStrength = 1f;
        public event Action<float> Changed;
        public float Strength
        {
            get => Mathf.Clamp01(PlayerPrefs.GetFloat(Key, defaultStrength));
            set
            {
                float strength = Mathf.Clamp01(value);
                PlayerPrefs.SetFloat(Key, strength);
                Changed?.Invoke(strength);
            }
        }
    }
}
