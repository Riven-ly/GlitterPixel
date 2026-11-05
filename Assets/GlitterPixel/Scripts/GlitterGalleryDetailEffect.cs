using UnityEngine;
using UnityEngine.UI;

namespace GlitterPixel
{
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class GlitterGalleryDetailEffect : MaskableGraphic
    {
        public GlitterApp app;
        public double Elapsed {get;private set;}
        readonly GlitterGalleryDetailGeometry geometry=new GlitterGalleryDetailGeometry();
        public void Begin(){Elapsed=0;SetVerticesDirty();}
        void Update(){Elapsed+=Time.unscaledDeltaTime;SetVerticesDirty();}
        Vector2 Local(Vector2 point)=>new Vector2(rectTransform.rect.xMin+point.x,rectTransform.rect.yMax-point.y);
        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();geometry.Build(Elapsed,rectTransform.rect.size*.5f+new Vector2(0,-25));
            foreach(var command in geometry.Commands)
            {
                if(command.type=="line"){GlitterGalleryLines.Draw(vh,rectTransform,command.a,command.b,command.width,command.color,.5f/app.canvas.scaleFactor);continue;}
                int start=vh.currentVertCount;for(int i=0;i<command.count;i++)vh.AddVert(Local(command.points[i]),command.colors[i],Vector2.zero);
                for(int i=0;i<command.indices.Length;i+=3)vh.AddTriangle(start+command.indices[i],start+command.indices[i+1],start+command.indices[i+2]);
            }
        }
    }
    internal static class GlitterGalleryLines
    {
        static Vector2 Local(RectTransform rect,Vector2 point)=>new Vector2(rect.rect.xMin+point.x,rect.rect.yMax-point.y);
        internal static void Draw(VertexHelper vh,RectTransform rect,Vector2 a,Vector2 b,float width,Color color,float feather)
        {
            var tangent=(b-a).normalized;var normal=new Vector2(tangent.y,-tangent.x);float half=width*.5f;int start=vh.currentVertCount;
            for(int i=0;i<4;i++)
            {float distance=i==0?-half-feather:i==1?-half:i==2?half:half+feather;var tint=color;if(i==0||i==3)tint.a=0;vh.AddVert(Local(rect,a+normal*distance),tint,Vector2.zero);vh.AddVert(Local(rect,b+normal*distance),tint,Vector2.zero);}
            for(int i=0;i<3;i++){int p=start+i*2;vh.AddTriangle(p,p+1,p+2);vh.AddTriangle(p+2,p+1,p+3);}
        }
    }
}
