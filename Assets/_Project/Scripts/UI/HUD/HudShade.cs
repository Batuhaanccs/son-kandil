using UnityEngine;
using UnityEngine.UI;

namespace SonKandil.UI
{
    /// <summary>Dark plate behind an instrument with a thin brass frame, the same plate the journey uses.</summary>
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class HudShade : MaskableGraphic
    {
        [SerializeField] private Color frame = Color.clear;
        [SerializeField, Min(0)] private float frameWidth = 3f;

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            Rect r = GetPixelAdjustedRect();
            float w = frame.a > 0f ? Mathf.Min(frameWidth, r.width * .5f, r.height * .5f) : 0f;
            var inner = new Rect(r.x + w, r.y + w, r.width - 2f * w, r.height - 2f * w);
            Quad(vh, inner, color);
            if (w <= 0f) return;
            Color edge = frame;
            edge.a *= color.a; // both fade together
            Quad(vh, new Rect(r.x, r.y, r.width, w), edge);
            Quad(vh, new Rect(r.x, inner.yMax, r.width, w), edge);
            Quad(vh, new Rect(r.x, inner.y, w, inner.height), edge);
            Quad(vh, new Rect(inner.xMax, inner.y, w, inner.height), edge);
        }

        private static void Quad(VertexHelper vh, Rect r, Color c)
        {
            int i = vh.currentVertCount;
            vh.AddVert(r.min, c, Vector2.zero);
            vh.AddVert(new Vector2(r.xMin, r.yMax), c, Vector2.zero);
            vh.AddVert(r.max, c, Vector2.zero);
            vh.AddVert(new Vector2(r.xMax, r.yMin), c, Vector2.zero);
            vh.AddTriangle(i, i + 1, i + 2);
            vh.AddTriangle(i, i + 2, i + 3);
        }
    }
}
