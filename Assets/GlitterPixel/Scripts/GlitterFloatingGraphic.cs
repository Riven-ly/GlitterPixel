using UnityEngine;
using UnityEngine.UI;

namespace GlitterPixel
{
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class GlitterFloatingGraphic : MaskableGraphic
    {
        public bool countdown;
        public float progress;
        void Disc(VertexHelper mesh,Vector2 center,float radius,Color tint)
        {
            int start=mesh.currentVertCount;mesh.AddVert(center,tint,Vector2.zero);
            for(int i=0;i<=96;i++){float a=i*Mathf.PI*2/96;mesh.AddVert(center+new Vector2(Mathf.Cos(a),Mathf.Sin(a))*radius,tint,Vector2.zero);if(i>0)mesh.AddTriangle(start,start+i,start+i+1);}
        }
        void Arc(VertexHelper mesh,float start,float angle,Color tint)
        {
            const float radius=64.05f,half=4.5f;int first=mesh.currentVertCount;Color clear=tint;clear.a=0;
            for(int i=0;i<96;i++)
            {
                float a=start+angle*i/95;var d=new Vector2(Mathf.Cos(a),Mathf.Sin(a));
                mesh.AddVert(d*(radius-half-1.5f),clear,Vector2.zero);mesh.AddVert(d*(radius-half),tint,Vector2.zero);mesh.AddVert(d*(radius+half),tint,Vector2.zero);mesh.AddVert(d*(radius+half+1.5f),clear,Vector2.zero);
                if(i==0)continue;int p=first+(i-1)*4,q=p+4;for(int s=0;s<3;s++){mesh.AddTriangle(p+s,q+s,q+s+1);mesh.AddTriangle(p+s,q+s+1,p+s+1);}
            }
        }
        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();if(countdown){Arc(mesh,0,Mathf.PI*2,new Color32(218,211,226,255));if(progress>0)Arc(mesh,Mathf.PI*.5f,-Mathf.PI*2*progress,new Color32(255,143,16,255));}
            else {Disc(mesh,new Vector2(1.5f,-4.5f),69,new Color(.24f,.14f,.42f,.12f));Disc(mesh,Vector2.zero,69,Color.white);Disc(mesh,Vector2.zero,60,new Color32(235,226,250,255));Disc(mesh,Vector2.up*1.5f,55.5f,new Color32(248,244,255,255));}
        }
    }
}
