using UnityEngine;
using UnityEngine.UI;

namespace GlitterPixel
{
    [ExecuteAlways, RequireComponent(typeof(CanvasRenderer))] public sealed class GlitterSpotlight : MaskableGraphic
    {
        public Rect hole=new Rect(15,15,180,180);
        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();Rect r=rectTransform.rect;float left=r.xMin+hole.x,top=r.yMax-hole.y;
            Add(vh,new Rect(r.xMin,top,r.width,r.yMax-top));Add(vh,new Rect(r.xMin,r.yMin,r.width,Mathf.Max(0,top-hole.height-r.yMin)));
            Add(vh,new Rect(r.xMin,top-hole.height,Mathf.Max(0,left-r.xMin),hole.height));Add(vh,new Rect(left+hole.width,top-hole.height,Mathf.Max(0,r.xMax-left-hole.width),hole.height));
        }
        void Add(VertexHelper vh,Rect r)
        {
            int n=vh.currentVertCount;vh.AddVert(new Vector2(r.xMin,r.yMin),color,Vector2.zero);vh.AddVert(new Vector2(r.xMin,r.yMax),color,Vector2.zero);
            vh.AddVert(new Vector2(r.xMax,r.yMax),color,Vector2.zero);vh.AddVert(new Vector2(r.xMax,r.yMin),color,Vector2.zero);
            vh.AddTriangle(n,n+1,n+2);vh.AddTriangle(n,n+2,n+3);
        }
    }
}
