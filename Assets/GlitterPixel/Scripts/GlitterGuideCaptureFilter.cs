using UnityEngine;

namespace GlitterPixel
{
    public sealed class GlitterGuideCaptureFilter : MonoBehaviour,ICanvasRaycastFilter
    {
        public System.Func<Vector2,bool> Filter;
        public bool IsRaycastLocationValid(Vector2 point,Camera eventCamera)=>Filter!=null&&Filter(point);
    }
}
