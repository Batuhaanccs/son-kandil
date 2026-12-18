using UnityEngine;

namespace SonKandil.Combat
{
    /// <summary>
    /// Brief flash at the muzzle: a mesh and a point light. The light matters in this game:
    /// every shot briefly lights up the dark courtyard.
    /// </summary>
    public sealed class MuzzleFlash : MonoBehaviour
    {
        [SerializeField] private Renderer flashRenderer;
        [SerializeField] private Light flashLight;
        [SerializeField, Min(0.005f)] private float duration = 0.05f;
        [SerializeField] private Vector2 scaleRange = new Vector2(0.8f, 1.2f);

        private float _remaining;
        private float _lightIntensity;
        private Vector3 _baseScale = Vector3.one;

        private void Awake()
        {
            if (flashLight != null) _lightIntensity = flashLight.intensity;
            if (flashRenderer != null) _baseScale = flashRenderer.transform.localScale;
            SetVisible(false);
        }

        public void Play()
        {
            _remaining = duration;
            if (flashRenderer != null)
            {
                Transform t = flashRenderer.transform;
                t.localRotation = Quaternion.Euler(0f, 0f, Random.Range(0f, 360f));
                t.localScale = _baseScale * Random.Range(scaleRange.x, scaleRange.y);
            }
            SetVisible(true);
        }

        private void Update()
        {
            if (_remaining <= 0f) return;
            _remaining -= Time.deltaTime;
            if (flashLight != null) flashLight.intensity = _lightIntensity * Mathf.Clamp01(_remaining / duration);
            if (_remaining <= 0f) SetVisible(false);
        }

        private void SetVisible(bool visible)
        {
            if (flashRenderer != null) flashRenderer.enabled = visible;
            if (flashLight != null)
            {
                flashLight.enabled = visible;
                if (visible) flashLight.intensity = _lightIntensity;
            }
        }
    }
}
