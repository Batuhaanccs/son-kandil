using UnityEngine;

namespace SonKandil.Rendering
{
    /// <summary>
    /// Makes a torch, brazier or campfire light breathe like a real flame: intensity and a little
    /// range follow smooth Perlin noise, with an occasional quick dip. Each instance gets its own
    /// noise offset so a row of torches never pulses in sync. Purely cosmetic; gameplay light zones
    /// (kandil, lanterns) are driven by their own components.
    /// </summary>
    [RequireComponent(typeof(Light))]
    [DisallowMultipleComponent]
    public sealed class LightFlicker : MonoBehaviour
    {
        [Tooltip("Intensity at rest. Captured from the Light on Awake when left at zero.")]
        [SerializeField, Min(0)] private float baseIntensity;

        [Tooltip("How far intensity swings around the base value (fraction of base).")]
        [SerializeField, Range(0f, 1f)] private float intensityAmplitude = 0.25f;

        [Tooltip("How far range swings around its base value (fraction of base).")]
        [SerializeField, Range(0f, 0.5f)] private float rangeAmplitude = 0.06f;

        [Tooltip("Noise speed. Higher values flicker faster.")]
        [SerializeField, Min(0.1f)] private float speed = 6f;

        [Tooltip("Chance per second of a short gust that dims the flame.")]
        [SerializeField, Range(0f, 2f)] private float gustsPerSecond = 0.15f;

        private Light _light;
        private float _baseRange;
        private float _seed;
        private float _gust;

        /// <summary>Scales the flickering intensity (the ignition wave dips and flares torches with it).</summary>
        public float Multiplier { get; set; } = 1f;

        private void Awake()
        {
            _light = GetComponent<Light>();
            if (baseIntensity <= 0f) baseIntensity = _light.intensity;
            _baseRange = _light.range;
            _seed = Random.value * 100f;
        }

        private void Update()
        {
            float t = Time.time * speed + _seed;
            // Two octaves: slow breathing plus faster licking.
            float n = Mathf.PerlinNoise(t, _seed) * 0.7f + Mathf.PerlinNoise(t * 2.7f, _seed + 17f) * 0.3f;
            float wave = (n - 0.5f) * 2f;

            if (Random.value < gustsPerSecond * Time.deltaTime) _gust = 1f;
            _gust = Mathf.MoveTowards(_gust, 0f, Time.deltaTime * 4f);

            float k = 1f + wave * intensityAmplitude - _gust * 0.35f;
            _light.intensity = baseIntensity * Mathf.Max(0.1f, k) * Multiplier;
            _light.range = _baseRange * (1f + wave * rangeAmplitude);
        }
    }
}
