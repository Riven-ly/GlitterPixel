using UnityEngine;
using UnityEngine.UI;

namespace GlitterPixel
{
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class GlitterPaletteEdgeGraphic : MaskableGraphic
    {
        public float left,right;
        public void SetStrength(float a,float b){if(left==a&&right==b)return;left=a;right=b;SetVerticesDirty();}
        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();var r=rectTransform.rect;float radius=r.height*.42f,inset=radius-Mathf.Min(24,r.width*.025f),width=Mathf.Max(4.5f,r.height*.022f);
            if(left>.08f)Arc(vh,new Vector2(r.xMin-inset,r.center.y),radius,-Mathf.PI*.5f,Mathf.PI*.5f,width,left);
            if(right>.08f)Arc(vh,new Vector2(r.xMax+inset,r.center.y),radius,Mathf.PI*.5f,Mathf.PI*1.5f,width,right);
        }
        void Arc(VertexHelper vh,Vector2 center,float radius,float from,float to,float width,float strength)
        {
            var tint=new Color(78/255f,49/255f,111/255f,.3f*strength);var clear=tint;clear.a=0;float aa=1/GlitterUICoordinates.PixelsPerUnit(rectTransform);
            for(int i=0;i<47;i++)
            {
                float a=Mathf.Lerp(from,to,i/47f),b=Mathf.Lerp(from,to,(i+1)/47f);
                var p=new Vector2(Mathf.Cos(a),Mathf.Sin(a));var q=new Vector2(Mathf.Cos(b),Mathf.Sin(b));
                Band(vh,center,p,q,radius-width*.5f-aa,radius-width*.5f,clear,tint);
                Band(vh,center,p,q,radius-width*.5f,radius+width*.5f,tint,tint);
                Band(vh,center,p,q,radius+width*.5f,radius+width*.5f+aa,tint,clear);
            }
        }
        static void Band(VertexHelper vh,Vector2 center,Vector2 p,Vector2 q,float inner,float outer,Color a,Color b)
        {
            int n=vh.currentVertCount;vh.AddVert(center+p*inner,a,Vector2.zero);vh.AddVert(center+p*outer,b,Vector2.zero);
            vh.AddVert(center+q*outer,b,Vector2.zero);vh.AddVert(center+q*inner,a,Vector2.zero);vh.AddTriangle(n,n+1,n+2);vh.AddTriangle(n,n+2,n+3);
        }
    }
}
