using UnityEngine;
using UnityEngine.UI;

namespace GlitterPixel
{
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class GlitterFlightGraphic : MaskableGraphic
    {
        GlitterBoardVisualFrame frame;
        System.Collections.Generic.IReadOnlyList<GlitterFlight> flights;
        System.Collections.Generic.IReadOnlyList<GlitterThread> strands;
        public void Present(GlitterBoardVisualFrame value,System.Collections.Generic.IReadOnlyList<GlitterFlight> f,System.Collections.Generic.IReadOnlyList<GlitterThread> t)
        {
            frame=value;flights=f;strands=t;
            string skin=frame.Valid?frame.Skin:"";
            bool modeChanged=materialSkin!=skin||materialHighlights!=highlights||materialThreads!=threads;
            if(modeChanged)
            {
                materialSkin=skin;materialHighlights=highlights;materialThreads=threads;
                material=skin=="gem"&&!highlights&&!threads?gemCompositeMaterial:null;SetMaterialDirty();
            }
            bool drawable=frame.Valid&&(threads
                ?skin=="yarn"&&strands.Count>0
                :skin=="gem"&&!highlights&&(flights.Count>0||frame.GemVariant=="multiline"&&strands.Count>0));
            if(drawable||hadDrawableData||modeChanged)SetVerticesDirty();
            hadDrawableData=drawable;
        }
        public bool highlights,threads;
        public Material gemCompositeMaterial;
        string materialSkin="";
        bool materialHighlights,materialThreads,hadDrawableData;
        public override Texture mainTexture
        {
            get
            {
                if(!frame.Valid||threads)return s_WhiteTexture;
                if(frame.Skin=="shimmer")return GlitterAssets.Texture("assets/skins/shimmer/palette/shimmer_color_"+(highlights?"detail":"base"));
                return GlitterAssets.Texture("assets/ui/gameplay/"+(highlights?"img_baoshi":"img_baoshi_di"));
            }
        }
        Vector2 Local(Vector2 screen){GlitterUICoordinates.ScreenPointToLocalPointInRectangle(rectTransform,screen,out var p);return p;}
        void Quad(VertexHelper vh,Vector2 center,float size,Color tint)
        {
            float half=size*.5f;int n=vh.currentVertCount;
            vh.AddVert(center+new Vector2(-half,-half),tint,new Vector2(0,0));vh.AddVert(center+new Vector2(-half,half),tint,new Vector2(0,1));
            vh.AddVert(center+new Vector2(half,half),tint,new Vector2(1,1));vh.AddVert(center+new Vector2(half,-half),tint,new Vector2(1,0));
            vh.AddTriangle(n,n+1,n+2);vh.AddTriangle(n,n+2,n+3);
        }
        void Line(VertexHelper vh,Vector2 from,Vector2 to,float width,Color c)
        {
            var d=(to-from).normalized;var normal=new Vector2(-d.y,d.x)*width*.5f;int n=vh.currentVertCount;
            vh.AddVert(from-normal,c,Vector2.zero);vh.AddVert(from+normal,c,Vector2.zero);vh.AddVert(to+normal,c,Vector2.zero);vh.AddVert(to-normal,c,Vector2.zero);
            vh.AddTriangle(n,n+1,n+2);vh.AddTriangle(n,n+2,n+3);
        }
        readonly Vector2[] yarnPoints=new Vector2[21];
        static Vector2 Normal(Vector2 direction)=>new Vector2(direction.y,-direction.x);
        void Polyline(VertexHelper vh,Vector2[] points,float width,Color c)
        {
            int start=vh.currentVertCount;float aa=1/frame.PixelsPerUnit;
            for(int i=0;i<points.Length;i++)
            {
                Vector2 normal;
                if(i==0)normal=Normal((points[1]-points[0]).normalized);
                else if(i==points.Length-1)normal=Normal((points[i]-points[i-1]).normalized);
                else {var next=Normal((points[i+1]-points[i]).normalized);normal=(next+Normal((points[i]-points[i-1]).normalized)).normalized;normal/=Vector2.Dot(normal,next);}
                var clear=c;clear.a=0;float half=width*.5f;
                vh.AddVert(points[i]-normal*(half+aa),clear,Vector2.zero);vh.AddVert(points[i]-normal*half,c,Vector2.zero);
                vh.AddVert(points[i]+normal*half,c,Vector2.zero);vh.AddVert(points[i]+normal*(half+aa),clear,Vector2.zero);
                if(i==0)continue;
                int a=start+(i-1)*4,b=start+i*4;
                for(int strip=0;strip<3;strip++){vh.AddTriangle(a+strip,b+strip,b+strip+1);vh.AddTriangle(a+strip,b+strip+1,a+strip+1);}
            }
        }
        void Head(VertexHelper vh,Vector2 head,Color c)
        {
            int start=vh.currentVertCount;var clear=c;clear.a=0;vh.AddVert(head,c,Vector2.zero);float aa=1/frame.PixelsPerUnit;
            for(int i=0;i<=24;i++)
            {
                float a=i/24f*Mathf.PI*2;var direction=new Vector2(Mathf.Cos(a),Mathf.Sin(a));vh.AddVert(head+direction*4.5f,c,Vector2.zero);vh.AddVert(head+direction*(4.5f+aa),clear,Vector2.zero);
                if(i==0)continue;int p=start+1+(i-1)*2,q=p+2;vh.AddTriangle(start,p,q);vh.AddTriangle(p,p+1,q+1);vh.AddTriangle(p,q+1,q);
            }
        }
        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();if(!frame.Valid)return;float now=Time.unscaledTime;
            if(threads)
            {
                if(frame.Skin!="yarn")return;
                foreach(var a in strands)
                {
                    Vector2 source=Local(a.lastOrigin),head=Local(a.head);float retract=a.retractAt<0?0:Mathf.Clamp01((now-a.retractAt)/.15f);
                    source=Vector2.Lerp(source,head,GlitterRules.FlyEase(retract));Color c=frame.Colors[a.group];
                    var delta=head-source;float length=delta.magnitude;if(length<1.5f)continue;var normal=Normal(delta/length);float phase=now-a.started;
                    float sway=Mathf.Min(length*.16f,51)*Mathf.Sin(phase*5.1f),sway2=Mathf.Min(length*.12f,39)*Mathf.Sin(phase*6.7f+1.2f);
                    var c1=Vector2.Lerp(source,head,.32f)+normal*sway;var c2=Vector2.Lerp(source,head,.72f)-normal*sway2;
                    for(int i=0;i<=20;i++){float t=i/20f,v=1-t;yarnPoints[i]=v*v*v*source+3*v*v*t*c1+3*v*t*t*c2+t*t*t*head;}
                    Polyline(vh,yarnPoints,10.5f,new Color(0,0,0,.18f));Polyline(vh,yarnPoints,6,c);Head(vh,head,c);
                }
                return;
            }
            if(frame.Skin!="gem")return;
            if(frame.Skin=="gem"&&highlights)return;
            foreach(var f in flights)
            {
                if(!f.visible)continue;float t=(now-f.launch)/.3f;if(t<0||t>=1)continue;float e=GlitterRules.FlyEase(t);
                Vector2 target=frame.ScreenCenter(f.cell);Vector2 p=Vector2.Lerp(f.source,target,e);
                float size=Mathf.Lerp(f.size,frame.CellSize,e);Color c=highlights?Color.white:f.color;
                Quad(vh,Local(p),size,c);
            }
            if(frame.Skin=="gem"&&frame.GemVariant=="multiline")
                foreach(var a in strands)
                {
                    float elapsed=now-a.started;int first=Mathf.Max(0,Mathf.FloorToInt((elapsed-.3f)/a.interval)+1),last=Mathf.Min(a.cells.Count-1,Mathf.FloorToInt(elapsed/a.interval));
                    Vector2 start=Local(a.source);
                    for(int i=first;i<=last;i++)
                    {
                        float t=(elapsed-i*a.interval)/.3f;if(t<0||t>=1)continue;
                        float e=t<=0?0:t>=1?1:GlitterRules.FlyEase(t);
                        Vector2 target=Local(frame.ScreenCenter(a.cells[i])),delta=target-start;
                        Vector2 normal=new Vector2(delta.y,-delta.x)/Mathf.Max(delta.magnitude,1.5f);
                        float height=Mathf.Min(delta.magnitude*.12f,Mathf.Min(45,frame.CellSize*1.5f))*a.arcSign;
                        Vector2 center=Vector2.Lerp(start,target,e)+normal*(4*e*(1-e)*height);
                        Quad(vh,center,Mathf.Lerp(a.startSize,frame.CellSize,e),frame.Colors[a.group]);
                    }
                }
        }
    }
}
