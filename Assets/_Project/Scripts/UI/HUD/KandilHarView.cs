using SonKandil.Core.Events;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace SonKandil.UI
{
    /// <summary>
    /// Compact brass-and-ember momentum bar shown at bottom-center while Kandil Har > 0.
    /// Signals active reload-speed bonus and intensified courtyard flame without cluttering the HUD.
    /// </summary>
    public sealed class KandilHarView : MonoBehaviour
    {
        [SerializeField] private FloatEventChannel harChannel;
        [SerializeField] private TMP_FontAsset fontAsset;
        [SerializeField] private Color backingColor = new Color(0.08f, 0.06f, 0.05f, 0.72f);
        [SerializeField] private Color warmFillColor = new Color32(238, 162, 68, 255);
        [SerializeField] private Color blazeFillColor = new Color32(255, 108, 48, 255);
        [SerializeField] private Color labelColor = new Color32(255, 224, 158, 255);

        private CanvasGroup _group;
        private Image _fill;
        private TMP_Text _label;
        private float _har;
        private int _tier = -1; // 0 = building, 1 = blazing, 2 = full ready

        private void Awake() => BuildWidget();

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
            _har = Mathf.Clamp01(value);
            if (_fill != null)
            {
                _fill.rectTransform.anchorMax = new Vector2(_har, 1f);
                _fill.color = Color.Lerp(warmFillColor, blazeFillColor, Mathf.InverseLerp(0.45f, 1f, _har));
            }
            int tier = _har >= 0.995f ? 2 : _har >= 0.75f ? 1 : 0;
            if (_label != null && (tier != _tier || string.IsNullOrEmpty(_label.text)))
            {
                _tier = tier;
                _label.text = tier == 2 ? "[V] KANDİL PARLAMASI · HAZIR!"
                    : tier == 1 ? "KANDİL HARLANDI · Hızlı Dolum"
                    : "Kandil Harı";
            }
        }

        private void Update()
        {
            if (_group == null) return;
            float target = _har > 0.02f ? 1f : 0f;
            _group.alpha = Mathf.MoveTowards(_group.alpha, target, Time.unscaledDeltaTime * 5f);
            if (_tier == 2 && _fill != null && _label != null)
            {
                float pulse = 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 9f);
                _fill.color = Color.Lerp(blazeFillColor, new Color(1f, 0.94f, 0.65f, 1f), pulse * 0.7f);
                _label.color = Color.Lerp(labelColor, Color.white, pulse * 0.65f);
            }
            else if (_label != null)
            {
                _label.color = labelColor;
            }
        }

        private void BuildWidget()
        {
            var root = new GameObject("KandilHarBar", typeof(RectTransform), typeof(CanvasGroup));
            root.transform.SetParent(transform, false);
            var rt = (RectTransform)root.transform;
            rt.anchorMin = new Vector2(0.5f, 0f);
            rt.anchorMax = new Vector2(0.5f, 0f);
            rt.pivot = new Vector2(0.5f, 0f);
            rt.anchoredPosition = new Vector2(0f, 26f);
            rt.sizeDelta = new Vector2(236f, 26f);
            _group = root.GetComponent<CanvasGroup>();
            _group.alpha = 0f;
            _group.blocksRaycasts = false;
            _group.interactable = false;

            // Label above bar
            var lblGo = new GameObject("Label", typeof(RectTransform), typeof(TextMeshProUGUI));
            lblGo.transform.SetParent(root.transform, false);
            var lrt = (RectTransform)lblGo.transform;
            lrt.anchorMin = new Vector2(0f, 0.42f);
            lrt.anchorMax = new Vector2(1f, 1f);
            lrt.offsetMin = Vector2.zero;
            lrt.offsetMax = Vector2.zero;
            _label = lblGo.GetComponent<TextMeshProUGUI>();
            if (fontAsset != null) _label.font = fontAsset;
            _label.text = "Kandil Harı";
            _label.fontSize = 14f;
            _label.alignment = TextAlignmentOptions.Center;
            _label.color = labelColor;
            _label.raycastTarget = false;

            // Bar track
            var trackGo = new GameObject("Track", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            trackGo.transform.SetParent(root.transform, false);
            var trt = (RectTransform)trackGo.transform;
            trt.anchorMin = new Vector2(0f, 0f);
            trt.anchorMax = new Vector2(1f, 0.34f);
            trt.offsetMin = Vector2.zero;
            trt.offsetMax = Vector2.zero;
            var trackImg = trackGo.GetComponent<Image>();
            trackImg.color = backingColor;
            trackImg.raycastTarget = false;

            // Fill
            var fillGo = new GameObject("Fill", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            fillGo.transform.SetParent(trackGo.transform, false);
            var frt = (RectTransform)fillGo.transform;
            frt.anchorMin = Vector2.zero;
            frt.anchorMax = new Vector2(0f, 1f);
            frt.offsetMin = new Vector2(2f, 2f);
            frt.offsetMax = new Vector2(-2f, -2f);
            _fill = fillGo.GetComponent<Image>();
            _fill.color = warmFillColor;
            _fill.raycastTarget = false;
        }
    }
}
