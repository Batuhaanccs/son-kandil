using SonKandil.Core.Events;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace SonKandil.UI
{
    /// <summary>One screen-space mesh for the aperture, falloff, engraved rim and fine sight.</summary>
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class ScopeReticle : MaskableGraphic
    {
        [SerializeField] private FloatEventChannel scopePower;
        [SerializeField] private Graphic[] normalSight;
        [SerializeField] private TMP_Text powerLabel;
        [SerializeField, Range(0.6f, 0.97f)] private float aperture = 0.89f;
        [SerializeField] private Color brass = new Color32(205, 161, 86, 255);

        private bool _visible;

        protected override void OnEnable()
        {
            base.OnEnable();
            if (scopePower != null) scopePower.Raised += SetPower;
        }

        protected override void OnDisable()
        {
            if (scopePower != null) scopePower.Raised -= SetPower;
            if (_visible) SetPower(1f);
            base.OnDisable();
        }

        private void SetPower(float power)
        {
            _visible = power > 1f;
            if (normalSight != null)
                foreach (Graphic line in normalSight)
                    if (line != null) line.enabled = !_visible;

            if (powerLabel != null)
            {
                powerLabel.enabled = _visible;
                if (_visible) powerLabel.text = $"{power:0.#}x";
            }
            SetVerticesDirty();
        }

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            if (!_visible) return;

            Rect rect = rectTransform.rect;
            Vector2 origin = rect.center;
            float radius = Mathf.Min(rect.width, rect.height) * aperture * 0.5f;
            float pixel = 1f / Mathf.Max(0.01f, canvas.scaleFactor);
            float line = Mathf.Max(pixel, radius * 0.0024f);
            Color32 black = new Color32(4, 4, 5, 255);
            Color32 shade = new Color32(5, 8, 10, 196);
            Color32 metal = new Color32(78, 53, 28, 255);
            Color32 light = brass;

            // The outer loop circumscribes the longest possible diagonal, including ultrawide screens.
            Ring(vh, origin, radius, rect.size.magnitude * 0.51f, black, black);
            Ring(vh, origin, radius * 0.74f, radius * 0.945f, Color.clear, new Color32(5, 8, 10, 72));
            Ring(vh, origin, radius * 0.945f, radius, new Color32(5, 8, 10, 72), shade);
            Ring(vh, origin, radius, radius + line, light, metal);
            Ring(vh, origin, radius + line * 2f, radius + line * 5f, metal, black);
            Ring(vh, origin, radius + line * 8f, radius + line * 9f, metal, metal);

            for (int i = 0; i < 72; i++)
            {
                float angle = i * Mathf.PI / 36f;
                Vector2 axis = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
                bool major = i % 6 == 0;
                Stroke(vh, origin + axis * (radius + line * 2f),
                    origin + axis * (radius + line * (major ? 8f : 5f)),
                    major ? line * 2f : line, major ? light : metal);
            }

            // Three posts leave the upper field of view clear. A dark backing keeps the
            // illuminated wire visible against both the day sky and a torch at night.
            for (int i = 0; i < 3; i++)
            {
                Vector2 axis = i == 0 ? Vector2.left : i == 1 ? Vector2.right : Vector2.down;
                Vector2 start = origin + axis * radius * 0.024f;
                Vector2 end = origin + axis * radius;
                Stroke(vh, start, end, line * 3f, shade);
                Stroke(vh, origin + axis * radius * 0.45f, end, line * 7f, black);
                Stroke(vh, start, end, line, light);
                Vector2 side = new Vector2(-axis.y, axis.x);
                for (int j = 1; j <= 5; j++)
                {
                    Vector2 mark = origin + axis * (radius * 0.069f * j);
                    Vector2 extent = side * (line * (j % 2 == 0 ? 8f : 4f));
                    Stroke(vh, mark - extent, mark + extent, line * 3f, shade);
                    Stroke(vh, mark - extent, mark + extent, line, light);
                }
            }

            // Tiny diamond centred exactly on the fire ray.
            Stroke(vh, origin + Vector2.down * (2.6f * line), origin + Vector2.up * (2.6f * line), 5.2f * line, black);
            Vector2 tip = Vector2.one * (0.85f * line);
            Stroke(vh, origin - tip, origin + tip, 2.4f * line, new Color32(255, 221, 126, 255));
        }

        private static void Ring(VertexHelper vh, Vector2 centre, float inner, float outer, Color32 a, Color32 b)
        {
            const int steps = 180;
            int first = vh.currentVertCount;
            for (int i = 0; i < steps; i++)
            {
                float angle = i * (2f * Mathf.PI / steps);
                Vector2 axis = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
                vh.AddVert(centre + axis * inner, a, Vector2.zero);
                vh.AddVert(centre + axis * outer, b, Vector2.zero);
            }
            for (int i = 0; i < steps; i++)
            {
                int here = first + i * 2;
                int next = first + ((i + 1) % steps) * 2;
                vh.AddTriangle(here, next, next + 1);
                vh.AddTriangle(here, next + 1, here + 1);
            }
        }

        private static void Stroke(VertexHelper vh, Vector2 from, Vector2 to, float width, Color32 tint)
        {
            Vector2 offset = Vector2.Perpendicular(to - from).normalized * (width * 0.5f);
            int n = vh.currentVertCount;
            vh.AddVert(from - offset, tint, Vector2.zero);
            vh.AddVert(from + offset, tint, Vector2.zero);
            vh.AddVert(to + offset, tint, Vector2.zero);
            vh.AddVert(to - offset, tint, Vector2.zero);
            vh.AddTriangle(n, n + 1, n + 2);
            vh.AddTriangle(n, n + 2, n + 3);
        }
    }
}
