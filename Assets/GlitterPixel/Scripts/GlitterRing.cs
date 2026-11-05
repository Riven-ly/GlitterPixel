using UnityEngine;
using UnityEngine.UI;

namespace GlitterPixel
{
    [ExecuteAlways, RequireComponent(typeof(CanvasRenderer))] public sealed class GlitterRing : MaskableGraphic
    {
        [Range(0,1)] public float progress;
        public float thickness=6;
        public Color track=new Color32(58,53,63,255),fill=new Color32(52,255,78,255);
        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();Arc(vh,1,64,track*color);if(progress>0)Arc(vh,Mathf.Clamp01(progress),Mathf.Max(8,(int)(64*progress)),fill*color);
        }
        void Arc(VertexHelper vh,float fraction,int points,Color tint)
        {
            var rect=rectTransform.rect;float radius=Mathf.Min(rect.width,rect.height)*.4f;
            float aa=1/GlitterUICoordinates.PixelsPerUnit(rectTransform);
            for(int i=0;i<points-1;i++)
            {
                float a=Mathf.PI*.5f-i*Mathf.PI*2*fraction/(points-1),b=Mathf.PI*.5f-(i+1)*Mathf.PI*2*fraction/(points-1);
                var p=new Vector2(Mathf.Cos(a),Mathf.Sin(a));var q=new Vector2(Mathf.Cos(b),Mathf.Sin(b));
                var transparent=tint;transparent.a=0;
                Band(vh,rect.center,p,q,radius-thickness*.5f-aa,radius-thickness*.5f,transparent,tint);
                Band(vh,rect.center,p,q,radius-thickness*.5f,radius+thickness*.5f,tint,tint);
                Band(vh,rect.center,p,q,radius+thickness*.5f,radius+thickness*.5f+aa,tint,transparent);
            }
        }
        static void Band(VertexHelper vh,Vector2 center,Vector2 p,Vector2 q,float inner,float outer,Color a,Color b)
        {
            int n=vh.currentVertCount;vh.AddVert(center+p*inner,a,Vector2.zero);vh.AddVert(center+p*outer,b,Vector2.zero);
            vh.AddVert(center+q*outer,b,Vector2.zero);vh.AddVert(center+q*inner,a,Vector2.zero);vh.AddTriangle(n,n+1,n+2);vh.AddTriangle(n,n+2,n+3);
        }
    }
}
