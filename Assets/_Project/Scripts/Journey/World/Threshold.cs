using System;
using SonKandil.Combat;
using UnityEngine;

namespace SonKandil.Journey
{
    /// <summary>A line on the road. Tells whoever listens that the player has crossed it.</summary>
    [RequireComponent(typeof(Collider))]
    public sealed class Threshold : MonoBehaviour
    {
        public event Action Crossed;

        private void OnTriggerEnter(Collider other)
        {
            if (other.TryGetComponent(out Satchel _) && other.TryGetComponent(out Health life) && life.IsAlive) Crossed?.Invoke();
        }
    }
}
