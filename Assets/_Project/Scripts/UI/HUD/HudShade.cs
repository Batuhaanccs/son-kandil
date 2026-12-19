using UnityEngine;
using UnityEngine.UI;

namespace SonKandil.UI
{
    /// <summary>Fade the sky and ground behind the instruments without covering the centre.</summary>
    public sealed class HudShade : MaskableGraphic
    {
        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            Rect r = rectTransform.rect;
            Row(r.yMin, color);
            Row(r.yMin + r.height * 0.18f, Color.clear);
            Row(r.yMax - r.height * 0.18f, Color.clear);
            Row(r.yMax, color);
            Strip(0);
            Strip(4);

            void Row(float y, Color tint)
            {
                vh.AddVert(new Vector2(r.xMin, y), tint, Vector2.zero);
                vh.AddVert(new Vector2(r.xMax, y), tint, Vector2.zero);
            }

            void Strip(int i)
            {
                vh.AddTriangle(i, i + 2, i + 3);
                vh.AddTriangle(i, i + 3, i + 1);
            }
        }
    }
}
