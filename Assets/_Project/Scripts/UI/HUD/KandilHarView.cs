using SonKandil.Core.Events;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace SonKandil.UI
{
    /// <summary>
    /// The courtyard kandil's momentum, drawn where the journey shows the hand lamp's flame.
    /// Names the reload bonus while it burns high and the [V] flare once it is full.
    /// </summary>
    public sealed class KandilHarView : MonoBehaviour
    {
        [SerializeField] private FloatEventChannel harChannel;
        [SerializeField] private Image fill;
        [SerializeField] private TMP_Text label;
        [SerializeField] private GameObject readyMark;
        [SerializeField] private Color warmFillColor = new Color32(238, 162, 68, 255);
        [SerializeField] private Color blazeFillColor = new Color32(255, 108, 48, 255);
        [SerializeField] private Color readyFillColor = new Color(1f, .93f, .62f);
        [SerializeField] private string buildingText = "Kandil harı", blazingText = "Hızlı dolum", readyText = "[V] Kandil Parlaması";
        [SerializeField, Range(0, 1)] private float blazingAt = .75f;

        private bool _full;

        private void OnEnable()
        {
            if (harChannel != null) harChannel.Raised += OnHarChanged;
            OnHarChanged(0f);
        }

        private void OnDisable()
        {
            if (harChannel != null) harChannel.Raised -= OnHarChanged;
        }

        private void OnHarChanged(float value)
        {
            value = Mathf.Clamp01(value);
            _full = value >= .995f;
            fill.rectTransform.anchorMax = new Vector2(value, 1f);
            fill.color = Color.Lerp(warmFillColor, blazeFillColor, Mathf.InverseLerp(.45f, 1f, value));
            label.text = _full ? readyText : value >= blazingAt ? blazingText : buildingText;
            readyMark.SetActive(_full);
        }

        private void Update()
        {
            if (_full) fill.color = Color.Lerp(blazeFillColor, readyFillColor, .5f + .5f * Mathf.Sin(Time.unscaledTime * 9f));
        }
    }
}
