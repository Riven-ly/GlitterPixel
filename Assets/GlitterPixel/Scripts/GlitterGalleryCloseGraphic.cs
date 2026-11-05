using UnityEngine;
using UnityEngine.UI;

namespace GlitterPixel
{
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class GlitterGalleryCloseGraphic : MaskableGraphic
    {
        protected override void OnPopulateMesh(VertexHelper vh)
        {vh.Clear();float feather=.5f/GlitterUICoordinates.PixelsPerUnit(transform);GlitterGalleryLines.Draw(vh,rectTransform,new Vector2(30,30),new Vector2(66,66),9,Color.white,feather);GlitterGalleryLines.Draw(vh,rectTransform,new Vector2(66,30),new Vector2(30,66),9,Color.white,feather);}
    }
}
