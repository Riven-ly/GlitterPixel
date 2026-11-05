using UnityEngine;
using UnityEngine.UI;

namespace GlitterPixel
{
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class GlitterGalleryCloseGraphic : MaskableGraphic
    {
        public GlitterApp app;
        protected override void OnPopulateMesh(VertexHelper vh)
        {vh.Clear();float feather=.5f/app.canvas.scaleFactor;GlitterGalleryLines.Draw(vh,rectTransform,new Vector2(20,20),new Vector2(44,44),6,Color.white,feather);GlitterGalleryLines.Draw(vh,rectTransform,new Vector2(44,20),new Vector2(20,44),6,Color.white,feather);}
    }
}
