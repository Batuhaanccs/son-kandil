using System;
using UnityEngine;

namespace SonKandil.Journey
{
    /// <summary>A hidden corner: counted once, the first time the player stands in it.</summary>
    [RequireComponent(typeof(Collider))]
    public sealed class SecretPlace : MonoBehaviour
    {
        public bool Found { get; private set; }
        public event Action<SecretPlace> Discovered;

        private void OnTriggerEnter(Collider other)
        {
            if (Found || !other.TryGetComponent(out Satchel _)) return;
            Found = true;
            Discovered?.Invoke(this);
        }
    }
}
