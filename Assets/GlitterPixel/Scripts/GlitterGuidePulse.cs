using UnityEngine;
using UnityEngine.UI;

namespace GlitterPixel
{
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class GlitterGuidePulse : MaskableGraphic
    {
        float at,first=.1f,interval=.22f;int count=1;
        public void Sample(float time,int pulses,float contact,float spacing)
        {at=time;count=pulses;first=contact;interval=spacing;SetVerticesDirty();}
        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();for(int i=0;i<count;i++)
            {
                float age=at-(first+i*interval);if(age<0||age>.36f)continue;
                float t=age/.36f,radius=Mathf.Lerp(9,37,t);var blue=new Color32(40,143,216,(byte)Mathf.RoundToInt((1-t)*.8f*255));
                Ring(vh,radius,4,blue);Ring(vh,radius-2,1.8f,new Color(1,1,1,(1-t)*.75f));
            }
        }
        static void Ring(VertexHelper vh,float radius,float width,Color tint)
        {
            int start=vh.currentVertCount;for(int n=0;n<=64;n++)
            {
                float angle=n*Mathf.PI*2/64;var unit=new Vector2(Mathf.Cos(angle),Mathf.Sin(angle));
                vh.AddVert(unit*(radius-width*.5f),tint,Vector2.zero);vh.AddVert(unit*(radius+width*.5f),tint,Vector2.zero);
                if(n>0){int v=start+n*2;vh.AddTriangle(v-2,v-1,v);vh.AddTriangle(v-1,v+1,v);}
            }
        }
    }
}
