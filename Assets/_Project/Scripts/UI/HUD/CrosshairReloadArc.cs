using UnityEngine;
using UnityEngine.UI;

namespace SonKandil.UI
{
    /// <summary>
    /// Lightweight procedural ring graphic used by <see cref="DynamicCrosshair"/> to display weapon
    /// reload progress right around the center aim dot without extra sprite assets.
    /// </summary>
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class CrosshairReloadArc : MaskableGraphic
    {
        private Color _fillColor = new Color32(236, 184, 88, 230);
        private Color _trackColor = new Color32(26, 20, 16, 145);
        private float _progress;
        private bool _visible;

        public void Configure(Color fill, Color track)
        {
            _fillColor = fill;
            _trackColor = track;
            SetVerticesDirty();
        }

        public void SetProgress(float normalized, bool visible)
        {
            float clamped = Mathf.Clamp01(normalized);
            if (_visible == visible && Mathf.Abs(_progress - clamped) < 0.008f) return;
            _visible = visible;
            _progress = clamped;
            SetVerticesDirty();
        }

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            if (!_visible) return;

            const int segments = 32;
            const float inner = 13f;
            const float outer = 16.5f;

            AddArc(vh, 0f, 1f, segments, inner - 1f, outer + 1f, _trackColor);
            if (_progress > 0.005f)
                AddArc(vh, 0f, _progress, Mathf.Max(3, Mathf.CeilToInt(segments * _progress)), inner, outer, _fillColor);
        }

        private static void AddArc(VertexHelper vh, float from, float to, int steps, float inner, float outer, Color32 col)
        {
            int startVert = vh.currentVertCount;
            for (int i = 0; i <= steps; i++)
            {
                float frac = Mathf.Lerp(from, to, (float)i / steps);
                // Clockwise from 12 o'clock.
                float angle = Mathf.PI * 0.5f - frac * Mathf.PI * 2f;
                Vector2 dir = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
                vh.AddVert(dir * inner, col, Vector2.zero);
                vh.AddVert(dir * outer, col, Vector2.zero);
            }
            for (int i = 0; i < steps; i++)
            {
                int v = startVert + i * 2;
                vh.AddTriangle(v, v + 1, v + 3);
                vh.AddTriangle(v, v + 3, v + 2);
            }
        }
    }
}
