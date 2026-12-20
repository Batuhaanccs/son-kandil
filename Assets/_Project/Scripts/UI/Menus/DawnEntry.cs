using TMPro;
using UnityEngine;

namespace SonKandil.UI
{
    public sealed class DawnEntry : MonoBehaviour
    {
        [SerializeField] private TMP_Text title, detail;
        [SerializeField] private GameObject lantern, lightPane;
        [SerializeField] private float minimum = 42, spacing = 12;

        private string _name, _line;
        private bool _rescued, _closing;
        private Color _tint;

        /// <summary>Lays the entry out again with its last content (after the panel became visible).</summary>
        public float Relayout(float top) => Show(top, _name, _line, _rescued, _closing, _tint);

        public float Show(float top, string nameText, string line, bool rescued, bool closing, Color tint)
        {
            _name = nameText; _line = line; _rescued = rescued; _closing = closing; _tint = tint;
            var rect = (RectTransform)transform;
            rect.anchoredPosition = Vector2.down * top;
            lantern.SetActive(!closing);
            lightPane.SetActive(rescued);
            title.color = tint;
            title.text = nameText;
            detail.text = line;
            float head = string.IsNullOrEmpty(nameText) ? 0 : Mathf.Max(minimum, Measure(title));
            float body = string.IsNullOrWhiteSpace(line) ? 0 : Measure(detail);
            title.rectTransform.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, head);
            detail.rectTransform.anchoredPosition = new Vector2(detail.rectTransform.anchoredPosition.x, -head);
            detail.rectTransform.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, body);
            float height = Mathf.Max(minimum, head + body);
            rect.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, height);
            return height + spacing;
        }

        private static float Measure(TMP_Text text) =>
            Mathf.Ceil(text.GetPreferredValues(text.text, text.rectTransform.rect.width, Mathf.Infinity).y);
    }
}
