using UnityEngine;

namespace SonKandil.Core.Pooling
{
    /// <summary>
    /// A short burst of light that fades out each time the object is enabled (pooled explosion and
    /// impact effects), so a blast at night lights up the walls and the creatures around it.
    /// </summary>
    [RequireComponent(typeof(Light))]
    public sealed class LightFlash : MonoBehaviour
    {
        [SerializeField, Min(0)] private float peakIntensity = 8f;
        [SerializeField, Min(0.01f)] private float duration = 0.35f;
        [Tooltip("Intensity over the flash (0..1 time → 0..1 of the peak).")]
        [SerializeField] private AnimationCurve falloff = new AnimationCurve(
            new Keyframe(0f, 1f), new Keyframe(0.25f, 0.6f), new Keyframe(1f, 0f));

        private Light _light;
        private float _t;

        private void Awake() => _light = GetComponent<Light>();

        private void OnEnable()
        {
            _t = 0f;
            _light.enabled = true;
            _light.intensity = peakIntensity;
        }

        private void Update()
        {
            if (!_light.enabled) return;
            _t += Time.deltaTime / duration;
            if (_t >= 1f) { _light.enabled = false; return; }
            _light.intensity = peakIntensity * falloff.Evaluate(_t);
        }
    }
}
