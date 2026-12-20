using SonKandil.Core.Omens;
using UnityEngine;
using UnityEngine.Rendering;

namespace SonKandil.Rendering
{
    /// <summary>
    /// Lightning: on each strike a dedicated directional light and a post-exposure volume pulse
    /// two or three times along a curve, so the walls, the steppe and the sky all flare white
    /// together. The light's direction changes per strike so shadows jump.
    /// </summary>
    public sealed class LightningFlash : MonoBehaviour
    {
        [SerializeField] private OmenEventChannel omenChannel;
        [Tooltip("Directional light, intensity 0 at rest, shadows on for the jumping silhouettes.")]
        [SerializeField] private Light flashLight;
        [Tooltip("Global volume with a positive post exposure; its weight is pulsed.")]
        [SerializeField] private Volume flashVolume;
        [SerializeField, Min(0f)] private float peakIntensity = 3.5f;
        [Tooltip("Flash shape over its duration (several spikes read as a real strike).")]
        [SerializeField] private AnimationCurve shape = new AnimationCurve(
            new Keyframe(0f, 0f), new Keyframe(0.04f, 1f), new Keyframe(0.12f, 0.15f),
            new Keyframe(0.2f, 0.85f), new Keyframe(0.32f, 0.1f), new Keyframe(0.42f, 0.45f), new Keyframe(1f, 0f));
        [SerializeField, Min(0.05f)] private float duration = 0.9f;
        [Tooltip("Random elevation range of the flash light, degrees.")]
        [SerializeField] private Vector2 elevation = new Vector2(35f, 70f);

        private float _t = -1f;

        private void OnEnable()
        {
            if (omenChannel != null) omenChannel.Raised += OnOmen;
            Set(0f);
        }

        private void OnDisable()
        {
            if (omenChannel != null) omenChannel.Raised -= OnOmen;
            _t = -1f;
            Set(0f);
        }

        private void OnOmen(OmenSignal signal)
        {
            if (signal.Type == OmenSignalType.End) { _t = -1f; Set(0f); return; }
            if (signal.Type != OmenSignalType.Lightning) return;
            if (flashLight != null)
                flashLight.transform.rotation = Quaternion.Euler(Random.Range(elevation.x, elevation.y), Random.Range(0f, 360f), 0f);
            _t = 0f;
        }

        private void Update()
        {
            if (_t < 0f) return;
            _t += Time.deltaTime / duration;
            if (_t >= 1f) { _t = -1f; Set(0f); return; }
            Set(Mathf.Clamp01(shape.Evaluate(_t)));
        }

        private void Set(float k)
        {
            if (flashLight != null)
            {
                flashLight.intensity = peakIntensity * k;
                flashLight.enabled = k > 0.001f;
            }
            if (flashVolume != null) flashVolume.weight = k;
        }
    }
}
