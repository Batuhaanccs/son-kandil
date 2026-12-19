using UnityEngine;

namespace SonKandil.AI.Agents.Traveler
{
    [RequireComponent(typeof(Light))]
    public sealed class TravelerLantern : MonoBehaviour
    {
        [SerializeField] private TravelerBrain owner;
        [SerializeField, Range(0f, 1f)] private float variation = 0.25f;
        [SerializeField, Min(0)] private float frequency = 6f;
        private Light _light;
        private float _base, _seed;

        private void Awake()
        {
            TryGetComponent(out _light);
            _base = _light.intensity;
            _seed = Random.value * 100f;
        }

        private void Update()
        {
            if (owner == null) return;
            _light.enabled = !owner.IsSheltered;
            _light.intensity = _base * (1f + variation * (2f * Mathf.PerlinNoise(_seed, Time.time * frequency) - 1f));
        }
    }
}
