using System;
using TMPro;
using UnityEngine;

namespace SonKandil.UI
{
    /// <summary>
    /// One floating damage number. Anchored to a world point but drawn on the overlay canvas,
    /// so it stays sharp while the 3D scene is pixelated.
    /// </summary>
    [RequireComponent(typeof(RectTransform))]
    public sealed class DamageNumber : MonoBehaviour
    {
        [SerializeField] private TMP_Text label;
        [SerializeField, Min(0.05f)] private float lifetime = 0.8f;
        [Tooltip("World-space rise over the lifetime (m).")]
        [SerializeField] private float rise = 0.8f;
        [SerializeField] private AnimationCurve scaleOverLife = new AnimationCurve(
            new Keyframe(0f, 1.6f), new Keyframe(0.15f, 1f), new Keyframe(1f, 0.8f));

        private RectTransform _rect;
        private Camera _camera;
        private Vector3 _worldPoint;
        private Vector3 _drift;
        private float _age;
        private float _baseScale;
        private Action<DamageNumber> _onFinished;

        private void Awake() => _rect = (RectTransform)transform;

        public void Show(Camera cam, Vector3 worldPoint, string text, Color color, float scale, Action<DamageNumber> onFinished)
        {
            _camera = cam;
            _worldPoint = worldPoint;
            _drift = new Vector3(UnityEngine.Random.Range(-0.3f, 0.3f), 0f, UnityEngine.Random.Range(-0.3f, 0.3f));
            _age = 0f;
            _baseScale = scale;
            _onFinished = onFinished;
            label.text = text;
            label.color = color;
            UpdatePosition();
        }

        private void LateUpdate()
        {
            _age += Time.deltaTime;
            if (_age >= lifetime)
            {
                _onFinished?.Invoke(this);
                return;
            }
            UpdatePosition();
        }

        private void UpdatePosition()
        {
            float t = _age / lifetime;
            Vector3 world = _worldPoint + (Vector3.up * rise + _drift) * t;
            Vector3 screen = _camera.WorldToScreenPoint(world);
            bool visible = screen.z > 0f;
            label.enabled = visible;
            if (!visible) return;

            _rect.position = new Vector3(screen.x, screen.y, 0f);
            _rect.localScale = Vector3.one * (_baseScale * scaleOverLife.Evaluate(t));
            Color c = label.color;
            c.a = 1f - t * t;
            label.color = c;
        }
    }
}
