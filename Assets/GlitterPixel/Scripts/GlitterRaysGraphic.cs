using UnityEngine;
using UnityEngine.UI;
namespace GlitterPixel
{
    [ExecuteAlways, RequireComponent(typeof(CanvasRenderer))] public sealed class GlitterRaysGraphic : MaskableGraphic
    {
        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();for(int i=0;i<18;i++)
            {
                float a=i*Mathf.PI*2/18;var l=new Vector2(Mathf.Cos(a-.075f),Mathf.Sin(a-.075f));var r=new Vector2(Mathf.Cos(a+.075f),Mathf.Sin(a+.075f));
                int n=vh.currentVertCount;var inner=new Color(1,.82f,.32f,.4f);var outer=new Color(1,.9f,.55f,0);
                vh.AddVert(l*30,inner,Vector2.zero);vh.AddVert(l*330,outer,Vector2.zero);vh.AddVert(r*330,outer,Vector2.zero);vh.AddVert(r*30,inner,Vector2.zero);
                vh.AddTriangle(n,n+1,n+2);vh.AddTriangle(n,n+2,n+3);
            }
        }
    }
}
