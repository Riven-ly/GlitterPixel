using UnityEngine;

namespace GlitterPixel
{
    public sealed class GlitterImpactGroup : MonoBehaviour
    {
        public GlitterParticleGraphic[] emitters;
        float until=float.PositiveInfinity;
        public void Play(GlitterApp app,int cell,bool followZoom)
        {
            float duration=0;foreach(var graphic in emitters)
            {graphic.app=app;graphic.Play(app.board.ScreenCenter(cell),1,cell,followZoom);duration=Mathf.Max(duration,graphic.preset.lifetime);}
            until=Time.unscaledTime+duration+.1f;
        }
        void Update(){if(Time.unscaledTime>=until)Destroy(gameObject);}
    }
}
