using UnityEngine;
using UnityEngine.UI;

namespace GlitterPixel
{
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class GlitterToolEffectsGraphic : MaskableGraphic
    {
        public GlitterApp app;
        string impact="";int cell;float impactAt;
        public void Impact(string id,int target){impact=id;cell=target;impactAt=Time.unscaledTime;}
        public void Clear(){impact="";SetVerticesDirty();}
        void LateUpdate()=>SetVerticesDirty();
        Vector2 Local(Vector2 design)=>new Vector2(rectTransform.rect.xMin+design.x,rectTransform.rect.yMax-design.y);
        void Line(VertexHelper vh,Vector2 a,Vector2 b,float width,Color color)
        {
            a=Local(a);b=Local(b);var d=(b-a).normalized;var n=new Vector2(-d.y,d.x);float half=width*.5f,aa=1/app.CanvasScale;var transparent=color;transparent.a=0;int start=vh.currentVertCount;
            foreach(var p in new[]{a,b})
            {vh.AddVert(p-n*(half+aa),transparent,Vector2.zero);vh.AddVert(p-n*half,color,Vector2.zero);vh.AddVert(p+n*half,color,Vector2.zero);vh.AddVert(p+n*(half+aa),transparent,Vector2.zero);}
            for(int strip=0;strip<3;strip++){vh.AddTriangle(start+strip,start+4+strip,start+5+strip);vh.AddTriangle(start+strip,start+5+strip,start+1+strip);}
        }
        void Arc(VertexHelper vh,Vector2 center,float radius,float width,Color color,int points=80)
        {
            for(int i=0;i<points-1;i++){float a=i*Mathf.PI*2/(points-1),b=(i+1)*Mathf.PI*2/(points-1);Line(vh,center+new Vector2(Mathf.Cos(a),Mathf.Sin(a))*radius,center+new Vector2(Mathf.Cos(b),Mathf.Sin(b))*radius,width,color);}
        }
        void Shadow(VertexHelper vh,Vector2 center,float radius,Color color)
        {
            int start=vh.currentVertCount;vh.AddVert(Local(center),color,Vector2.zero);
            for(int i=0;i<=64;i++){float a=i*Mathf.PI*2/64;vh.AddVert(Local(center+new Vector2(Mathf.Cos(a),Mathf.Sin(a)*.28f)*radius),color,Vector2.zero);if(i>0)vh.AddTriangle(start,start+i,start+i+1);}
        }
        void Star(VertexHelper vh,Vector2 center,float radius,Color color)
        {
            int start=vh.currentVertCount;vh.AddVert(Local(center),color,Vector2.zero);
            for(int i=0;i<8;i++){float a=i*Mathf.PI/4;vh.AddVert(Local(center+new Vector2(Mathf.Cos(a),Mathf.Sin(a))*radius*(i%2==0?1:.3f)),color,Vector2.zero);}
            for(int i=0;i<8;i++)vh.AddTriangle(start,start+1+i,start+1+(i+1)%8);
        }
        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();if(app==null||app.State==null||app.PresentingTool.Length==0)return;float elapsed=app.ToolAge;
            Vector2 center=app.DesignPoint(app.board.ScreenCenter(app.ToolCell));
            if(app.PresentingTool=="bomb")
            {
                if(elapsed<.28f){float t=elapsed/.28f;Shadow(vh,center,16+15*t,new Color(.2f,.14f,.3f,.1f+.18f*t));}
                else if(impact=="bomb")
                {
                    float age=Time.unscaledTime-impactAt,r=Mathf.Max(2,app.board.CellSize*GlitterBombWave.RadiusAt(age));
                    float alpha=1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(.36f,.56f,age));Arc(vh,center,r,12,new Color(.83f,.76f,1,alpha*.12f));Arc(vh,center,r,2.5f,new Color(1,1,1,alpha*.65f));
                }
            }
            else if(elapsed<.92f)
            {
                for(int i=1;i<15;i++)Line(vh,center+Tip(Mathf.Max(0,elapsed-(14-i)*.012f)),center+Tip(Mathf.Max(0,elapsed-(15-i)*.012f)),3,new Color(1,.83f,.35f,i/15f*.75f));
                for(int i=0;i<5;i++){float a=elapsed*8+i*Mathf.PI*2/5;Star(vh,center+Tip(elapsed)+new Vector2(Mathf.Cos(a),Mathf.Sin(a))*21,3,new Color(1,.93f,.65f,.8f));}
            }
            else if(impact=="magic"&&Time.unscaledTime-impactAt<.28f)
            {
                float t=(Time.unscaledTime-impactAt)/.28f;Arc(vh,center,8+52*t,3,new Color(.85f,.73f,1,1-t),48);
                for(int i=0;i<10;i++){float a=i*Mathf.PI/5;Star(vh,center+new Vector2(Mathf.Cos(a),Mathf.Sin(a))*(10+48*t),(1-t)*6,new Color(1,.85f,.4f,1-t));}
            }
        }
        static Vector2 Tip(float age)
        {
            if(age<.72f){float a=age/.72f*Mathf.PI*4;return new Vector2(Mathf.Cos(a)*26,Mathf.Sin(a)*14-32);}
            return Vector2.Lerp(new Vector2(26,-32),Vector2.zero,GlitterRules.Ease(Mathf.Clamp01((age-.72f)/.2f)));
        }
    }
}
