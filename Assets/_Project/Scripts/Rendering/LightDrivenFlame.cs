using UnityEngine;

namespace SonKandil.Rendering
{
    /// <summary>
    /// Keeps a flame's visuals in step with a light that gameplay code drives (the kandil): the
    /// particle flame grows, shrinks and thins out with the light's intensity, and an optional
    /// emissive renderer glows brighter or dimmer. Read-only with respect to the light, so the
    /// gameplay component stays the single owner of the light state.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class LightDrivenFlame : MonoBehaviour
    {
        [SerializeField] private Light source;
        [SerializeField] private ParticleSystem flame;
        [SerializeField] private Renderer glowRenderer;

        [Tooltip("Light intensity that maps to a full-size flame.")]
        [SerializeField, Min(0.01f)] private float fullIntensity = 45f;

        [Tooltip("Flame scale at zero intensity and at full intensity.")]
        [SerializeField] private Vector2 scaleRange = new Vector2(0.15f, 1f);

        [Tooltip("Emission rate at zero and full intensity.")]
        [SerializeField] private Vector2 rateRange = new Vector2(3f, 26f);

        [SerializeField, ColorUsage(false, true)] private Color glowColor = new Color(4f, 2f, 0.7f);

        private static readonly int EmissionColorId = Shader.PropertyToID("_EmissionColor");
        private MaterialPropertyBlock _block;
        private Vector3 _baseScale;

        private void Awake()
        {
            _block = new MaterialPropertyBlock();
            if (flame != null) _baseScale = flame.transform.localScale;
        }

        private void LateUpdate()
        {
            if (source == null) return;
            float k = Mathf.Clamp01(source.intensity / fullIntensity);
            // Square root keeps a weak light from looking completely dead.
            float v = Mathf.Sqrt(k);

            if (flame != null)
            {
                flame.transform.localScale = _baseScale * Mathf.Lerp(scaleRange.x, scaleRange.y, v);
                var emission = flame.emission;
                emission.rateOverTime = Mathf.Lerp(rateRange.x, rateRange.y, v);
            }

            if (glowRenderer != null)
            {
                glowRenderer.GetPropertyBlock(_block);
                _block.SetColor(EmissionColorId, glowColor * v);
                glowRenderer.SetPropertyBlock(_block);
            }
        }
    }
}
