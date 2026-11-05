using UnityEngine;

namespace GlitterPixel
{
    public sealed class GlitterGuideCaptureFilter : MonoBehaviour,ICanvasRaycastFilter
    {
        public GlitterApp app;
        public bool IsRaycastLocationValid(Vector2 point,Camera eventCamera)=>app.GuideBlocksPoint(point);
    }
}
