using UnityEngine;
using UnityEngine.UI;

namespace SonKandil.UI
{
    public sealed class MenuGradient : MaskableGraphic
    {
        protected override void OnPopulateMesh(VertexHelper vh)
        {
            var r = rectTransform.rect;
            vh.Clear();
            vh.AddVert(new Vector3(r.xMin,r.yMin),color,Vector2.zero);
            vh.AddVert(new Vector3(r.xMin,r.yMax),color,Vector2.zero);
            vh.AddVert(new Vector3(r.xMax,r.yMax),Color.clear,Vector2.zero);
            vh.AddVert(new Vector3(r.xMax,r.yMin),Color.clear,Vector2.zero);
            vh.AddTriangle(0,1,2);
            vh.AddTriangle(2,3,0);
        }
    }
}
