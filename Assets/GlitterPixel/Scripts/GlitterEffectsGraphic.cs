using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace GlitterPixel
{
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class GlitterEffectsGraphic : MaskableGraphic
    {
        public GlitterApp app;
        public GlitterParticleGraphic[] fireworkParticles,ribbonParticles,ribbonArrivalParticles;
        public GlitterImpactGroup bombImpactPrefab,magicImpactPrefab;
        public RectTransform toolClip;
        public GlitterToolEffectsGraphic toolVisual;
        readonly List<GlitterImpactGroup> impacts=new List<GlitterImpactGroup>();
        public float fireworkAt=-100,coinsAt=-100;
        public void BeginTool()=>toolVisual.Clear();
        public void TriggerImpact(string id,int cell)
        {
            toolVisual.Impact(id,cell);
            impacts.RemoveAll(g=>g==null);var group=Instantiate(id=="bomb"?bombImpactPrefab:magicImpactPrefab,toolClip,false);group.Play(app,cell,id=="bomb");impacts.Add(group);
        }
        public void ClearToolImpacts()
        {foreach(var group in impacts)if(group!=null)Destroy(group.gameObject);impacts.Clear();toolVisual.Clear();}
        public void TriggerFireworks(){fireworkAt=Time.unscaledTime;foreach(var p in fireworkParticles)p.Play(new Vector2(Screen.width*.5f,Screen.height*.55f));}
        public void TriggerCoins(){coinsAt=Time.unscaledTime;}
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
