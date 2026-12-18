using SonKandil.Combat;
using UnityEngine;

namespace SonKandil.UI
{
    /// <summary>
    /// Flashes the hit marker around the crosshair when the tracked source deals damage:
    /// white for a hit, yellow for a critical, red for a kill.
    /// </summary>
    public sealed class HitMarker : MonoBehaviour
    {
        [SerializeField] private DamageEventChannel damageChannel;
        [Tooltip("Only damage dealt by this object shows a marker (the player).")]
        [SerializeField] private GameObject trackedSource;
        [SerializeField] private CanvasGroup marker;
        [SerializeField] private UnityEngine.UI.Graphic[] tintTargets;
        [SerializeField, Min(0.01f)] private float duration = 0.15f;
        [SerializeField] private Color hitColor = Color.white;
        [SerializeField] private Color criticalColor = new Color(1f, 0.85f, 0.2f);
        [SerializeField] private Color killColor = new Color(1f, 0.25f, 0.2f);
        [SerializeField, Min(1)] private float punchScale = 1.4f;

        private float _remaining;

        private void Awake() => marker.alpha = 0f;
        private void OnEnable() => damageChannel.Raised += OnDamage;
        private void OnDisable() => damageChannel.Raised -= OnDamage;

        private void OnDamage(DamageReport report)
        {
            if (trackedSource != null && report.Source != trackedSource) return;

            Color c = report.Killed ? killColor : report.IsCritical ? criticalColor : hitColor;
            foreach (var g in tintTargets) g.color = c;
            _remaining = duration;
        }

        private void Update()
        {
            if (_remaining <= 0f) return;
            _remaining = Mathf.Max(0f, _remaining - Time.unscaledDeltaTime);
            float t = _remaining / duration;
            marker.alpha = t;
            marker.transform.localScale = Vector3.one * Mathf.Lerp(1f, punchScale, t);
        }
    }
}
