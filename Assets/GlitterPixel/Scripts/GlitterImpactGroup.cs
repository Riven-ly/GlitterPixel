using UnityEngine;
namespace GlitterPixel
{
    public sealed class GlitterImpactGroup:MonoBehaviour
    {
        public GlitterParticleGraphic[] emitters;
        public int Cell {get;private set;}=-1;
        float until=float.PositiveInfinity;
        public void Play(int cell,Vector2 screen,bool followZoom,float zoom)
        {Cell=cell;float duration=0;foreach(var g in emitters){g.Play(screen,1,cell,followZoom);g.SetAnchor(screen,zoom);duration=Mathf.Max(duration,g.preset.lifetime);}until=Time.unscaledTime+duration+.1f;}
        public void Present(Vector2 screen,float zoom){foreach(var g in emitters)g.SetAnchor(screen,zoom);}
        void Update(){if(Time.unscaledTime>=until)Destroy(gameObject);}
    }
}
