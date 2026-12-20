using System.Collections.Generic;
using SonKandil.AI.Agents.Tepegoz;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace SonKandil.UI
{
    /// <summary>
    /// Brass-framed uGUI targeting reticle tracking every airborne <see cref="TepegozRock"/>.
    /// Replaces legacy IMGUI drawing with crisp, resolution-independent HUD markers.
    /// </summary>
    public sealed class RockReticleView : MonoBehaviour
    {
        [SerializeField] private Camera worldCamera;
        [SerializeField] private TMP_FontAsset fontAsset;
        [SerializeField] private Color brassColor = new Color32(255, 198, 92, 255);
        [SerializeField] private Color urgentColor = new Color32(255, 102, 62, 255);
        [SerializeField] private Color labelBackColor = new Color(0.08f, 0.04f, 0.02f, 0.86f);
        [SerializeField] private string promptText = "KAYAYI VUR";

        private sealed class Marker
        {
            public RectTransform Root;
            public RectTransform Frame;
            public Image[] Corners;
            public RectTransform LabelBox;
            public TMP_Text Label;
        }

        private readonly List<Marker> _pool = new();
        private RectTransform _canvasRect;

        private void Awake()
        {
            var canvas = GetComponentInParent<Canvas>();
            if (canvas != null) _canvasRect = canvas.GetComponent<RectTransform>();
        }

        private void LateUpdate()
        {
            var rocks = TepegozRock.ActiveRocks;
            Camera cam = worldCamera != null ? worldCamera : Camera.main;
            if (cam == null || _canvasRect == null || Time.timeScale <= 0f || rocks.Count == 0)
            {
                HideFrom(0);
                return;
            }

            int used = 0;
            for (int i = 0; i < rocks.Count; i++)
            {
                TepegozRock rock = rocks[i];
                if (rock == null || !rock.IsActive) continue;
                Vector3 sp = cam.WorldToScreenPoint(rock.transform.position);
                if (sp.z <= 0.1f) continue;
                bool offEdge = sp.x < 0f || sp.x > Screen.width || sp.y < 0f || sp.y > Screen.height;
                float pad = 48f;
                Vector2 clampedSp = new Vector2(
                    Mathf.Clamp(sp.x, pad, Mathf.Max(pad, Screen.width - pad)),
                    Mathf.Clamp(sp.y, pad, Mathf.Max(pad, Screen.height - pad)));

                Marker m = EnsureMarker(used++);
                m.Root.gameObject.SetActive(true);

                // Convert screen point into canvas local coordinates.
                RectTransformUtility.ScreenPointToLocalPointInRectangle(_canvasRect, clampedSp, null, out Vector2 localPos);
                m.Root.anchoredPosition = localPos;

                Vector3 edgeSp = cam.WorldToScreenPoint(rock.transform.position + cam.transform.up * rock.HitRadius);
                float pixelRadius = offEdge ? 26f : Mathf.Clamp(Mathf.Abs(edgeSp.y - sp.y), 22f, 96f);
                float canvasScale = _canvasRect.rect.height / Mathf.Max(1f, Screen.height);
                float size = pixelRadius * 2f * canvasScale;
                float pulse = 1f + 0.08f * Mathf.Sin(Time.unscaledTime * 18f);
                m.Frame.sizeDelta = new Vector2(size * pulse, size * pulse);

                Color c = Color.Lerp(brassColor, urgentColor, rock.FlightProgress);
                for (int k = 0; k < m.Corners.Length; k++) m.Corners[k].color = c;
                m.Label.color = Color.Lerp(new Color32(255, 224, 152, 255), urgentColor, rock.FlightProgress * 0.6f);

                // Keep label below reticle unless near the bottom edge.
                float offset = size * 0.5f + 20f;
                bool flipAbove = localPos.y - offset < -_canvasRect.rect.height * 0.44f;
                m.LabelBox.anchoredPosition = new Vector2(0f, flipAbove ? offset : -offset);
            }

            HideFrom(used);
        }

        private void HideFrom(int startIndex)
        {
            for (int i = startIndex; i < _pool.Count; i++)
                if (_pool[i].Root.gameObject.activeSelf) _pool[i].Root.gameObject.SetActive(false);
        }

        private Marker EnsureMarker(int index)
        {
            while (_pool.Count <= index) _pool.Add(BuildMarker(_pool.Count));
            return _pool[index];
        }

        private Marker BuildMarker(int id)
        {
            var rootGo = new GameObject($"RockReticle_{id}", typeof(RectTransform));
            rootGo.transform.SetParent(transform, false);
            var root = (RectTransform)rootGo.transform;
            root.anchorMin = new Vector2(0.5f, 0.5f);
            root.anchorMax = new Vector2(0.5f, 0.5f);
            root.sizeDelta = Vector2.zero;

            var frameGo = new GameObject("Frame", typeof(RectTransform));
            frameGo.transform.SetParent(root, false);
            var frame = (RectTransform)frameGo.transform;
            frame.anchorMin = new Vector2(0.5f, 0.5f);
            frame.anchorMax = new Vector2(0.5f, 0.5f);
            frame.sizeDelta = new Vector2(64f, 64f);

            // 8 bars forming 4 brass L-shaped corner brackets
            var corners = new Image[8];
            const float arm = 12f;
            const float thick = 2.5f;
            Vector2[] anchors = {
                new(0f, 1f), new(1f, 1f), new(0f, 0f), new(1f, 0f)
            };
            for (int c = 0; c < 4; c++)
            {
                Vector2 a = anchors[c];
                float sx = a.x < 0.5f ? 1f : -1f;
                float sy = a.y < 0.5f ? 1f : -1f;
                corners[c * 2] = CreateBar(frame, $"H_{c}", a, new Vector2(sx * arm * 0.5f, sy * thick * 0.5f), new Vector2(arm, thick));
                corners[c * 2 + 1] = CreateBar(frame, $"V_{c}", a, new Vector2(sx * thick * 0.5f, sy * arm * 0.5f), new Vector2(thick, arm));
            }

            // Label pill
            var boxGo = new GameObject("LabelBox", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            boxGo.transform.SetParent(root, false);
            var box = (RectTransform)boxGo.transform;
            box.anchorMin = new Vector2(0.5f, 0.5f);
            box.anchorMax = new Vector2(0.5f, 0.5f);
            box.sizeDelta = new Vector2(124f, 24f);
            var bg = boxGo.GetComponent<Image>();
            bg.color = labelBackColor;
            bg.raycastTarget = false;

            var lblGo = new GameObject("Label", typeof(RectTransform), typeof(TextMeshProUGUI));
            lblGo.transform.SetParent(box, false);
            var lrt = (RectTransform)lblGo.transform;
            lrt.anchorMin = Vector2.zero;
            lrt.anchorMax = Vector2.one;
            lrt.offsetMin = Vector2.zero;
            lrt.offsetMax = Vector2.zero;
            var lbl = lblGo.GetComponent<TextMeshProUGUI>();
            if (fontAsset != null) lbl.font = fontAsset;
            lbl.text = promptText;
            lbl.fontSize = 15f;
            lbl.alignment = TextAlignmentOptions.Center;
            lbl.raycastTarget = false;

            rootGo.SetActive(false);
            return new Marker { Root = root, Frame = frame, Corners = corners, LabelBox = box, Label = lbl };
        }

        private static Image CreateBar(RectTransform parent, string name, Vector2 anchor, Vector2 pos, Vector2 size)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            go.transform.SetParent(parent, false);
            var rt = (RectTransform)go.transform;
            rt.anchorMin = anchor;
            rt.anchorMax = anchor;
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
            var img = go.GetComponent<Image>();
            img.raycastTarget = false;
            return img;
        }
    }
}
