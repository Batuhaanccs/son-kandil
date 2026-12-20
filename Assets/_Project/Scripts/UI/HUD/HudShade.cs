using UnityEngine;
using UnityEngine.UI;

namespace SonKandil.UI
{
    /// <summary>Solid local backing bounded by the instrument rectangle.</summary>
    public sealed class HudShade : MaskableGraphic
    {
        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            Rect r = GetPixelAdjustedRect();
            vh.AddVert(r.min, color, Vector2.zero);
            vh.AddVert(new Vector2(r.xMin, r.yMax), color, Vector2.zero);
            vh.AddVert(r.max, color, Vector2.zero);
            vh.AddVert(new Vector2(r.xMax, r.yMin), color, Vector2.zero);
            vh.AddTriangle(0, 1, 2);
            vh.AddTriangle(0, 2, 3);
        }
    }
}
