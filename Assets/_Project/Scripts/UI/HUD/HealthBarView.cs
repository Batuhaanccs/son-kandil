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

        [SerializeField] private TMP_Text valueText, maximumText;
        [SerializeField] private Image needle, trail;
        [SerializeField] private GameObject criticalMark;
        [SerializeField, Range(0, 1)] private float criticalFraction = .25f;
        [SerializeField, Min(0)] private float hitSeconds = .18f, returnSeconds = .35f, trailSeconds = .24f;
        [SerializeField] private Color brass = new Color32(255, 196, 101, 255);
        [SerializeField] private Color ember = new Color32(255, 121, 95, 255);

        private float _previous, _hitAge;
        private bool _animating;

        private static Gradient DefaultGradient() => new Gradient();

        private void OnEnable()
        {
            if (target == null) return;
            target.Changed += OnChanged;
            _previous = 0;
            _animating = false;
            if (needle != null) needle.color = brass;
            if (trail != null) trail.enabled = false;
            OnChanged(target.Current, target.Max);
        }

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
            float fraction = max > 0 ? Mathf.Clamp01(current / max) : 0;
            fill.rectTransform.anchorMax = new Vector2(fraction, 1);
            if (valueText == null)
            {
                fill.color = colorByHealth.Evaluate(fraction);
                label.text = $"{title}  {Mathf.CeilToInt(current)}/{Mathf.CeilToInt(max)}";
                return;
            }

            bool critical = fraction < criticalFraction;
            criticalMark.SetActive(critical);
            label.text = critical && needle != null ? "Kritik" : title;
            valueText.SetText("<mspace=0.65em>{0}</mspace>", Mathf.Ceil(current));
            maximumText.SetText("/<mspace=0.65em>{0}</mspace>", Mathf.Ceil(max));
            fill.color = needle != null ? brass : ember;

            if (current < _previous && max > 0)
            {
                _animating = true;
                _hitAge = 0;
                if (needle != null) needle.color = ember;
                if (trail != null)
                {
                    trail.rectTransform.anchorMin = new Vector2(fraction, 0);
                    trail.rectTransform.anchorMax = new Vector2(Mathf.Clamp01(_previous / max), 1);
                    trail.enabled = true;
                }
            }
            else if (trail != null && current > _previous) trail.enabled = false;
            _previous = current;
        }

        private void Update()
        {
            if (!_animating) return;
            _hitAge += Time.deltaTime;
            if (needle != null)
            {
                if (_hitAge < hitSeconds) return;
                float t = returnSeconds > 0 ? (_hitAge - hitSeconds) / returnSeconds : 1;
                needle.color = Color.Lerp(ember, brass, t);
                if (t < 1) return;
            }
            if (trail != null)
            {
                if (_hitAge < trailSeconds) return;
                trail.enabled = false;
            }
            _animating = false;
        }
    }
}
