using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace GlitterPixel
{
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class GlitterEffectsGraphic : MaskableGraphic
    {
        public GlitterImpactGroup bombImpactPrefab,magicImpactPrefab;
        public RectTransform toolClip;
        public GlitterToolEffectsGraphic toolVisual;
        readonly List<GlitterImpactGroup> impacts=new List<GlitterImpactGroup>();
        public void BeginTool()=>toolVisual.Clear();
        public void TriggerImpact(string id,int cell,Vector2 screen,float zoom)
        {
            toolVisual.Impact(id,cell);
            impacts.RemoveAll(g=>g==null);var group=Instantiate(id=="bomb"?bombImpactPrefab:magicImpactPrefab,toolClip,false);group.Play(cell,screen,id=="bomb",zoom);impacts.Add(group);
        }
        public void Present(GlitterBoardVisualFrame frame,string tool,float age,Vector2 localCenter)
        {toolVisual.Present(tool,age,localCenter,frame.CellSize,frame.PixelsPerUnit);foreach(var impact in impacts)if(impact!=null)impact.Present(frame.ScreenCenter(impact.Cell),frame.Zoom);}
        public void ClearToolImpacts()
        {foreach(var group in impacts)if(group!=null)Destroy(group.gameObject);impacts.Clear();toolVisual.Clear();}
        void Update(){SetVerticesDirty();}
        Vector2 Local(Vector2 design)=>new Vector2(rectTransform.rect.xMin+design.x,rectTransform.rect.yMax-design.y);
        void Line(VertexHelper vh,Vector2 from,Vector2 to,float width,Color c)
        {
            from=Local(from);to=Local(to);var tangent=(to-from).normalized;var normal=new Vector2(-tangent.y,tangent.x)*width*.5f;int n=vh.currentVertCount;
            vh.AddVert(from-normal,c,Vector2.zero);vh.AddVert(from+normal,c,Vector2.zero);vh.AddVert(to+normal,c,Vector2.zero);vh.AddVert(to-normal,c,Vector2.zero);
            vh.AddTriangle(n,n+1,n+2);vh.AddTriangle(n,n+2,n+3);
        }
        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
        }
    }
}
