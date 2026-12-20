using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace SonKandil.UI
{
    /// <summary>One line of the shop list: name, description, price and the buy button.</summary>
    public sealed class ShopRowView : MonoBehaviour
    {
        [SerializeField] private TMP_Text nameText;
        [SerializeField] private TMP_Text descriptionText;
        [SerializeField] private Button buyButton;
        [SerializeField] private TMP_Text buttonLabel;

        [SerializeField] private TMP_Text tierText;
        [SerializeField] private TMP_FontAsset lockedFont;
        [SerializeField] private LayoutElement layout;
        [SerializeField] private Image surface;
        [SerializeField] private float minHeight = 129f, padding = 12f;
        [SerializeField] private float lockedSize = 24f;
        [SerializeField] private float lockInset = 32f;
        [SerializeField] private Color ink = new Color32(17, 15, 22, 255);
        [SerializeField] private Color linen = new Color32(214, 196, 170, 255);
        [SerializeField] private Color ember = new Color32(255, 121, 95, 255);
        [SerializeField] private Color brass = new Color32(255, 196, 101, 255);
        [SerializeField] private Color flash = new Color32(94, 64, 45, 255);

        public Button BuyButton => buyButton;
        private TMP_FontAsset _priceFont;
        private float _priceSize;
        private Color _normal;

        private void Awake()
        {
            _priceFont = buttonLabel.font;
            _priceSize = buttonLabel.fontSize;
            if (surface != null) _normal = surface.color;
        }

        public void Highlight(float amount)
        {
            if (surface != null) surface.color = Color.Lerp(_normal, flash, amount);
        }

        public void Show(string title, string tier, string description, string label, bool available, bool poor)
        {
            nameText.text = title;
            descriptionText.text = description;
            buttonLabel.text = label;
            buyButton.interactable = available;
            if (tierText == null) return;

            tierText.text = tier;
            tierText.gameObject.SetActive(tier.Length > 0);
            if (buyButton.TryGetComponent(out MenuAccent accent)) accent.Restore();
            buyButton.image.color = available ? brass : ink;
            buttonLabel.margin = available ? Vector4.zero : new Vector4(lockInset, 0f, 0f, 0f);
            buttonLabel.font = available ? _priceFont : lockedFont;
            buttonLabel.fontSize = available ? _priceSize : lockedSize;
            buttonLabel.color = available ? ink : poor ? ember : linen;

            float bottom = Stack(nameText, padding);
            if (tier.Length > 0) bottom = Stack(tierText, bottom);
            bottom = Stack(descriptionText, bottom);
            layout.preferredHeight = Mathf.Max(minHeight, bottom + padding);
        }

        private static float Stack(TMP_Text label, float top)
        {
            RectTransform rect = label.rectTransform;
            float height = Mathf.Ceil(label.GetPreferredValues(label.text, rect.rect.width, Mathf.Infinity).y);
            rect.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, height);
            rect.anchoredPosition = new Vector2(rect.anchoredPosition.x, -top);
            return top + height;
        }
    }
}
