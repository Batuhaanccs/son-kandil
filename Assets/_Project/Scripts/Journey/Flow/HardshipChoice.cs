using System;
using UnityEngine;

namespace SonKandil.Journey
{
    /// <summary>The hardship the player has chosen. Kept between sessions; can be changed on the road.</summary>
    [CreateAssetMenu(menuName = "Son Kandil/Journey/Hardship Choice")]
    public sealed class HardshipChoice : ScriptableObject
    {
        private const string Key = "journey.hardship";
        [SerializeField] private Hardship[] choices = Array.Empty<Hardship>();
        [SerializeField, Min(0)] private int normal = 1;

        public event Action Changed;
        public int Index => Mathf.Clamp(PlayerPrefs.GetInt(Key, normal), 0, choices.Length - 1);
        public Hardship Current => choices[Index];

        public void Next()
        {
            PlayerPrefs.SetInt(Key, (Index + 1) % choices.Length);
            Changed?.Invoke();
        }
    }
}
