using SonKandil.Combat;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace SonKandil.UI
{
    /// <summary>Screen-space bar for one Health (gate, player). Updates on Health.Changed only.</summary>
    public sealed class HealthBarView : MonoBehaviour
    {
        [SerializeField] private Health target;
        [SerializeField] private Image fill;
        [SerializeField] private TMP_Text label;
        [SerializeField] private string title = "Kapı";
        [SerializeField] private Gradient colorByHealth = DefaultGradient();

        private static Gradient DefaultGradient()
        {
            var g = new Gradient();
            g.SetKeys(
                new[] { new GradientColorKey(new Color(0.75f, 0.15f, 0.1f), 0f), new GradientColorKey(new Color(0.9f, 0.5f, 0.15f), 0.5f), new GradientColorKey(new Color(0.95f, 0.75f, 0.35f), 1f) },
                new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(1f, 1f) });
            return g;
        }

        private void OnEnable()
        {
            if (target == null) return;
            target.Changed += OnChanged;
            OnChanged(target.Current, target.Max);
        }

        // Health sets its value in Awake, which may run after our OnEnable: refresh once more.
        private void Start()
        {
            if (target != null) OnChanged(target.Current, target.Max);
        }

        private void OnDisable()
        {
            if (target != null) target.Changed -= OnChanged;
        }

        private void OnChanged(float current, float max)
        {
            float t = max > 0f ? current / max : 0f;
            // Scale the fill rect instead of Image.fillAmount: works with any sprite (or none), stays pixel-crisp.
            RectTransform r = fill.rectTransform;
            r.anchorMax = new Vector2(t, r.anchorMax.y);
            fill.color = colorByHealth.Evaluate(t);
            if (label != null) label.text = $"{title}  {Mathf.CeilToInt(current)}/{Mathf.CeilToInt(max)}";
        }
    }
}
