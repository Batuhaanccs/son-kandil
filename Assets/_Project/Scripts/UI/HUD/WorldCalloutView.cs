using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace SonKandil.UI
{
    /// <summary>
    /// Screen-projected world-space NPC bark/callout pool in the game's walnut-and-brass palette.
    /// Shows concise 1-line Turkish character lines above merchants, guards and travelers without
    /// cluttering the HUD (at most 3 simultaneous pills, smooth fade, clamped within screen bounds).
    /// </summary>
    public sealed class WorldCalloutView : MonoBehaviour
    {
        [SerializeField] private TMP_FontAsset fontAsset;
        [SerializeField] private Color backingColor = new Color32(22, 16, 13, 224);
        [SerializeField] private Color brassBorderColor = new Color32(214, 168, 78, 220);
        [SerializeField] private Color speakerColor = new Color32(246, 202, 102, 255);
        [SerializeField] private Color urgentSpeakerColor = new Color32(255, 118, 86, 255);
        [SerializeField] private Color bodyColor = new Color32(248, 238, 214, 255);
        [SerializeField, Min(5f)] private float maxDistance = 42f;
        [SerializeField] private float heightOffset = 2.45f;

        private sealed class Slot
        {
            public RectTransform Root;
            public CanvasGroup Group;
            public Image Border;
            public TMP_Text Label;
            public Transform Anchor;
            public Vector3 FallbackPos;
            public float Remaining;
            public float Total;
            public bool Urgent;
        }

        private readonly List<Slot> _slots = new(3);
        private RectTransform _parentRect;

        private void Awake()
        {
            _parentRect = transform as RectTransform;
            for (int i = 0; i < 3; i++) _slots.Add(BuildSlot(i));
        }

        public void Show(Transform anchor, string speaker, string line, float duration = 3.4f, bool urgent = false)
        {
            if (string.IsNullOrEmpty(line)) return;
            // Reuse existing slot for the same anchor, or pick the oldest/free slot.
            Slot pick = null;
            for (int i = 0; i < _slots.Count; i++)
            {
                if (_slots[i].Remaining > 0f && anchor != null && _slots[i].Anchor == anchor) { pick = _slots[i]; break; }
            }
            if (pick == null)
            {
                for (int i = 0; i < _slots.Count; i++)
                    if (_slots[i].Remaining <= 0f) { pick = _slots[i]; break; }
            }
            if (pick == null)
            {
                pick = _slots[0];
                for (int i = 1; i < _slots.Count; i++)
                    if (_slots[i].Remaining < pick.Remaining) pick = _slots[i];
            }

            pick.Anchor = anchor;
            pick.FallbackPos = anchor != null ? anchor.position : Vector3.zero;
            pick.Total = Mathf.Max(0.8f, duration);
            pick.Remaining = pick.Total;
            pick.Urgent = urgent;

            string hex = ColorUtility.ToHtmlStringRGB(urgent ? urgentSpeakerColor : speakerColor);
            pick.Label.text = string.IsNullOrEmpty(speaker)
                ? line
                : $"<color=#{hex}><b>{speaker}:</b></color> {line}";
            if (pick.Border != null) pick.Border.color = urgent ? urgentSpeakerColor : brassBorderColor;

            Vector2 pref = pick.Label.GetPreferredValues(pick.Label.text, 440f, 60f);
            float w = Mathf.Clamp(pref.x + 28f, 160f, 468f);
            float h = Mathf.Clamp(pref.y + 14f, 34f, 66f);
            pick.Root.sizeDelta = new Vector2(w, h);
            pick.Root.gameObject.SetActive(true);
            pick.Group.alpha = 0f;
        }

        public void ClearAll()
        {
            for (int i = 0; i < _slots.Count; i++)
            {
                _slots[i].Remaining = 0f;
                _slots[i].Group.alpha = 0f;
                _slots[i].Root.gameObject.SetActive(false);
            }
        }

        private void LateUpdate()
        {
            Camera cam = Camera.main;
            if (cam == null || _parentRect == null) return;
            Rect canvasRect = _parentRect.rect;
            float dt = Time.deltaTime;

            for (int i = 0; i < _slots.Count; i++)
            {
                Slot s = _slots[i];
                if (s.Remaining <= 0f) continue;
                s.Remaining -= dt;
                if (s.Remaining <= 0f)
                {
                    s.Group.alpha = 0f;
                    s.Root.gameObject.SetActive(false);
                    continue;
                }

                Vector3 world = (s.Anchor != null && s.Anchor.gameObject.activeInHierarchy)
                    ? s.Anchor.position
                    : s.FallbackPos;
                world += Vector3.up * heightOffset;

                float dist = Vector3.Distance(cam.transform.position, world);
                Vector3 vp = cam.WorldToViewportPoint(world);
                bool inFront = vp.z > 0.3f;

                float elapsed = s.Total - s.Remaining;
                float fadeIn = Mathf.Clamp01(elapsed / 0.22f);
                float fadeOut = Mathf.Clamp01(s.Remaining / 0.45f);
                float distFade = s.Urgent ? 1f : 1f - Mathf.InverseLerp(maxDistance * 0.72f, maxDistance, dist);

                if (!inFront && !s.Urgent)
                {
                    s.Group.alpha = 0f;
                    continue;
                }

                Vector2 local;
                if (inFront)
                {
                    float x = (Mathf.Clamp(vp.x, 0.14f, 0.86f) - 0.5f) * canvasRect.width;
                    float y = (Mathf.Clamp(vp.y, 0.18f, 0.80f) - 0.5f) * canvasRect.height + i * 6f;
                    local = new Vector2(x, y);
                }
                else
                {
                    // Urgent callout from behind: park cleanly near bottom-center above KandilHar bar.
                    local = new Vector2(0f, -canvasRect.height * 0.34f + i * 44f);
                }

                s.Root.anchoredPosition = local;
                s.Group.alpha = fadeIn * fadeOut * distFade;
            }
        }

        private Slot BuildSlot(int index)
        {
            var rootGo = new GameObject($"Callout_{index}", typeof(RectTransform), typeof(CanvasGroup), typeof(CanvasRenderer), typeof(Image));
            rootGo.layer = gameObject.layer;
            var rt = (RectTransform)rootGo.transform;
            rt.SetParent(transform, false);
            rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = new Vector2(280f, 38f);

            var cg = rootGo.GetComponent<CanvasGroup>();
            cg.alpha = 0f;
            cg.blocksRaycasts = cg.interactable = false;

            var bg = rootGo.GetComponent<Image>();
            bg.color = backingColor;
            bg.raycastTarget = false;

            // Top brass accent hairline
            var barGo = new GameObject("TopTrim", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            barGo.layer = gameObject.layer;
            var brt = (RectTransform)barGo.transform;
            brt.SetParent(rt, false);
            brt.anchorMin = new Vector2(0f, 1f);
            brt.anchorMax = new Vector2(1f, 1f);
            brt.pivot = new Vector2(0.5f, 1f);
            brt.anchoredPosition = Vector2.zero;
            brt.sizeDelta = new Vector2(0f, 2f);
            var trimImg = barGo.GetComponent<Image>();
            trimImg.color = brassBorderColor;
            trimImg.raycastTarget = false;

            // Text
            var txtGo = new GameObject("Text", typeof(RectTransform), typeof(TextMeshProUGUI));
            txtGo.layer = gameObject.layer;
            var trt = (RectTransform)txtGo.transform;
            trt.SetParent(rt, false);
            trt.anchorMin = Vector2.zero;
            trt.anchorMax = Vector2.one;
            trt.offsetMin = new Vector2(12f, 5f);
            trt.offsetMax = new Vector2(-12f, -5f);
            var tmp = txtGo.GetComponent<TextMeshProUGUI>();
            if (fontAsset != null) tmp.font = fontAsset;
            tmp.fontSize = 17f;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.color = bodyColor;
            tmp.raycastTarget = false;

            rootGo.SetActive(false);
            return new Slot { Root = rt, Group = cg, Border = trimImg, Label = tmp };
        }
    }
}
