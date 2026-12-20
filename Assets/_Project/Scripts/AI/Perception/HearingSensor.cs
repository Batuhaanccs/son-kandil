using System;
using SonKandil.Core.Noise;
using SonKandil.Core.Omens;
using UnityEngine;

namespace SonKandil.AI.Perception
{
    /// <summary>
    /// Hears noise events (gunshots, explosions, screams) raised on the shared noise channel.
    /// A noise is heard if the listener is inside its radius times <see cref="Sensitivity"/>.
    /// </summary>
    public sealed class HearingSensor : MonoBehaviour
    {
        [SerializeField] private NoiseEventChannel noiseChannel;
        [Tooltip("The night's omen can dull hearing (a howling wind swallows gunshots). Optional.")]
        [SerializeField] private OmenEventChannel omenChannel;

        public float Sensitivity { get; set; } = 1f;

        public event Action<NoiseEvent> Heard;

        private void OnEnable()
        {
            if (noiseChannel != null) noiseChannel.Raised += OnNoise;
        }

        private void OnDisable()
        {
            if (noiseChannel != null) noiseChannel.Raised -= OnNoise;
        }

        private void OnNoise(NoiseEvent noise)
        {
            if (noise.Source == gameObject) return;
            float reach = noise.Radius * Sensitivity * (omenChannel != null ? omenChannel.HearingMultiplier : 1f);
            if ((noise.Position - transform.position).sqrMagnitude > reach * reach) return;
            Heard?.Invoke(noise);
        }
    }
}
