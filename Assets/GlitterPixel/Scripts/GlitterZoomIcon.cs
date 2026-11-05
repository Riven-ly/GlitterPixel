using UnityEngine;
using UnityEngine.UI;
namespace GlitterPixel
{
    [ExecuteAlways, RequireComponent(typeof(CanvasRenderer))] public sealed class GlitterZoomIcon : MaskableGraphic
    {
        public enum View { Live, ZoomIn, FullPicture }
        bool shouldResetZoom;
        public bool ShouldResetZoom
        {
            get=>shouldResetZoom;
            set{if(shouldResetZoom==value)return;shouldResetZoom=value;SetVerticesDirty();}
        }
        public View view;
        bool pressed;
        public void SetPressed(bool value){if(pressed==value)return;pressed=value;SetVerticesDirty();}
        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();bool reset=view==View.FullPicture||view==View.Live&&ShouldResetZoom;var c=rectTransform.rect.center;float u=rectTransform.rect.width/120;
            float scale=Vector2.Distance(GlitterUICoordinates.WorldToScreenPoint(rectTransform,rectTransform.TransformPoint(Vector3.zero)),GlitterUICoordinates.WorldToScreenPoint(rectTransform,rectTransform.TransformPoint(Vector3.right)));
            float aa=1/scale;var rect=new Rect(c-Vector2.one*42*u,Vector2.one*84*u);float radius=Mathf.Min(Mathf.Floor(42*u+.5f),rect.width*.5f),border=Mathf.Max(1.5f,1.5f*u);
            var shadowRect=rect;shadowRect.position+=new Vector2(0,-(pressed?1.5f:3)*u);Color shadow=new Color(.12f,.14f,.18f,.12f),transparentShadow=new Color(.12f,.14f,.18f,0);
            Rounded(vh,shadowRect,radius,Grow(shadowRect,Mathf.Floor((pressed?3:6)*u+.5f)),shadowRect,shadow,transparentShadow,false);
            Rounded(vh,shadowRect,radius,shadowRect,shadowRect,shadow,shadow,true);
            var background=pressed?new Color32(246,247,249,255):new Color32(255,255,255,255);Color edge=new Color32(226,228,232,255);
            var inner=Grow(rect,-border);var borderStyle=Grow(rect,-aa);var innerColored=Grow(inner,aa*.5f);var innerTransparent=Grow(inner,-aa*.5f);
            var outerColored=Grow(borderStyle,aa*.5f);var outerTransparent=Grow(rect,aa*.5f);
            Rounded(vh,borderStyle,radius,inner,inner,background,background,true);
            Rounded(vh,borderStyle,radius,outerColored,innerColored,edge,edge,false);
            Rounded(vh,borderStyle,radius,innerColored,innerTransparent,background,edge,false);
            Rounded(vh,borderStyle,radius,outerTransparent,outerColored,edge,new Color(edge.r,edge.g,edge.b,0),false);
            Color ink=new Color32(64,66,72,255);
            foreach(var p in new[]{new Vector2(-1,-1),new Vector2(-1,1),new Vector2(1,-1),new Vector2(1,1)})
            {
                Vector2 innerPoint=c+p*7.5f*u,outerPoint=c+p*21*u,tip=reset?innerPoint:outerPoint,tail=reset?outerPoint:innerPoint,towardTail=reset?p:-p;
                Stroke(vh,new[]{tail,tip},5.1f*u,aa,ink);
                Stroke(vh,new[]{tip+new Vector2(towardTail.x*10.5f*u,0),tip,tip+new Vector2(0,towardTail.y*10.5f*u)},5.1f*u,aa,ink);
            }
        }
        // Uniform-corner specialization of Godot 4.7.2 StyleBoxFlat (MIT notice in ThirdParty).
        static Rect Grow(Rect r,float value)=>new Rect(r.x-value,r.y-value,r.width+value*2,r.height+value*2);
        static Vector2 RoundedPoint(Rect style,Rect ring,float corner,int index)
        {
            int quadrant=index/9,detail=index%9;float inset=ring.xMin-style.xMin,radius=Mathf.Max(corner-inset,0),rx=radius,ry=radius;
            if(inset>0){rx=Mathf.Min(radius,ring.width*.5f);ry=Mathf.Min(radius,ring.height*.5f);}
            Vector2 center=new Vector2(quadrant==0||quadrant==3?ring.xMin+rx:ring.xMax-rx,quadrant<2?ring.yMax-ry:ring.yMin+ry);
            float angle=(quadrant+detail/8f)*Mathf.PI*.5f+Mathf.PI;return center+new Vector2(Mathf.Cos(angle)*rx,-Mathf.Sin(angle)*ry);
        }
        static void Rounded(VertexHelper vh,Rect style,float radius,Rect outer,Rect inner,Color inside,Color outside,bool fill)
        {
            int start=vh.currentVertCount;for(int n=0;n<36;n++)
            {vh.AddVert(RoundedPoint(style,inner,radius,n),inside,Vector2.zero);if(!fill)vh.AddVert(RoundedPoint(style,outer,radius,n),outside,Vector2.zero);}
            if(fill)
            {for(int n=0;n<17;n++){vh.AddTriangle(start+n,start+34-n,start+n+1);vh.AddTriangle(start+n,start+35-n,start+34-n);}}
            else for(int n=0;n<72;n++)vh.AddTriangle(start+n,start+(n+2)%72,start+(n+1)%72);
        }
        static void Stroke(VertexHelper vh,Vector2[] points,float width,float feather,Color ink)
        {
            int start=vh.currentVertCount;for(int n=0;n<points.Length;n++)
            {
                var before=(points[n]-points[n==0?0:n-1]).normalized;var after=(points[n==points.Length-1?n:n+1]-points[n]).normalized;
                if(n==0)before=after;if(n==points.Length-1)after=before;
                Vector2 normalBefore=new Vector2(-before.y,before.x),normalAfter=new Vector2(-after.y,after.x),miter=(normalBefore+normalAfter).normalized;miter/=Vector2.Dot(miter,normalAfter);
                Color transparent=new Color(ink.r,ink.g,ink.b,0);vh.AddVert(points[n]+miter*(width*.5f+feather*.5f),transparent,Vector2.zero);
                vh.AddVert(points[n]+miter*(width*.5f-feather*.5f),ink,Vector2.zero);vh.AddVert(points[n]-miter*(width*.5f-feather*.5f),ink,Vector2.zero);vh.AddVert(points[n]-miter*(width*.5f+feather*.5f),transparent,Vector2.zero);
                if(n>0)for(int band=0;band<3;band++){int p=start+(n-1)*4+band,q=start+n*4+band;vh.AddTriangle(p,p+1,q);vh.AddTriangle(p+1,q+1,q);}
            }
        }
#if UNITY_EDITOR
        protected override void OnValidate(){base.OnValidate();SetVerticesDirty();}
#endif
    }
}
