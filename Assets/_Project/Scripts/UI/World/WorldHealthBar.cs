using SonKandil.Combat;
using SonKandil.Core.Runtime;
using UnityEngine;
using UnityEngine.UI;

namespace SonKandil.UI
{
    /// <summary>
    /// World-space health bar above an NPC. The fill changes only on Health.Changed (no per-frame
    /// polling); the bar turns to face the player only while it is shown. Enemies show it for a few
    /// seconds after being hit; allies can keep it always on.
    /// </summary>
    public sealed class WorldHealthBar : MonoBehaviour
    {
        [SerializeField] private Health target;
        [SerializeField] private Canvas canvas;
        [SerializeField] private RectTransform fill;
        [SerializeField] private Image fillImage;
        [Tooltip("The bar faces this (the player).")]
        [SerializeField] private TransformAnchor viewer;
        [SerializeField] private Gradient colorByHealth;
        [SerializeField] private bool alwaysVisible;
        [Tooltip("Enemies: seconds the bar stays after the last hit.")]
        [SerializeField, Min(0)] private float showAfterHit = 3f;

        [Tooltip("Reduce the bar at close range so it cannot fill the player view.")]
        [SerializeField, Min(.1f)] private float fullSizeDistance = 6f;
        private Vector3 _baseScale;
        private float _hideAt;

        private void Awake() => _baseScale = transform.localScale;

        private void OnEnable()
        {
            target.Changed += OnChanged;
            target.Damaged += OnDamaged;
            target.Died += OnDied;
            OnChanged(target.Current, target.Max);
            SetVisible(alwaysVisible && target.IsAlive);
        }

        private void OnDisable()
        {
            target.Changed -= OnChanged;
            target.Damaged -= OnDamaged;
            target.Died -= OnDied;
        }

        private void Start() => OnChanged(target.Current, target.Max); // Health fills itself in its own Awake

        private void OnChanged(float current, float max)
        {
            float t = max > 0f ? Mathf.Clamp01(current / max) : 0f;
            fill.anchorMax = new Vector2(t, 1f);
            if (fillImage != null && colorByHealth != null) fillImage.color = colorByHealth.Evaluate(t);
        }

        private void OnDamaged(DamageInfo info)
        {
            if (!target.IsAlive) return;
            _hideAt = Time.time + showAfterHit;
            SetVisible(true);
        }

        private void OnDied(DamageInfo info) => SetVisible(false);

        private void LateUpdate()
        {
            if (!canvas.enabled) return;
            if (!alwaysVisible && Time.time >= _hideAt) { SetVisible(false); return; }
            if (viewer == null || viewer.Value == null) return;
            Vector3 away = transform.position - viewer.Value.position;
            transform.localScale = _baseScale * Mathf.Min(1, away.magnitude / fullSizeDistance);
            away.y = 0f;
            if (away.sqrMagnitude > 0.0001f) transform.rotation = Quaternion.LookRotation(away);
        }

        private void SetVisible(bool visible) => canvas.enabled = visible;
    }
}
