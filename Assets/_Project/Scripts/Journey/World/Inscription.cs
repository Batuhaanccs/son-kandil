using System;
using UnityEngine;

namespace SonKandil.Journey
{
    /// <summary>A carved stone or a voice in the dark: shows a line of the tale the first time the player passes.</summary>
    [RequireComponent(typeof(Collider))]
    public sealed class Inscription : MonoBehaviour
    {
        [SerializeField, TextArea] private string text;
        [SerializeField, Min(1)] private float seconds = 5f;
        private bool _read;

        public static event Action<string, float> Spoken;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetEvents() => Spoken = null;

        private void OnTriggerEnter(Collider other)
        {
            if (_read || !other.TryGetComponent(out Satchel _)) return;
            _read = true;
            Spoken?.Invoke(text, seconds);
        }
    }
}
