using UnityEngine;

namespace GlitterPixel
{
    // Every page uses the framework's native 1080 x 1920 Canvas coordinates.
    public static class GlitterUICoordinates
    {
        public static Camera CameraFor(Transform target)
        {
            var canvas = target ? target.GetComponentInParent<Canvas>(true) : null;
            if (!canvas) return null;
            var root = canvas.rootCanvas;
            return root && root.renderMode != RenderMode.ScreenSpaceOverlay ? root.worldCamera : null;
        }

        public static Vector2 WorldToScreenPoint(Transform context, Vector3 worldPoint)
            => RectTransformUtility.WorldToScreenPoint(CameraFor(context), worldPoint);

        public static bool ScreenPointToLocalPointInRectangle(RectTransform rect, Vector2 screenPoint, out Vector2 localPoint)
            => RectTransformUtility.ScreenPointToLocalPointInRectangle(rect, screenPoint, CameraFor(rect), out localPoint);

        public static bool RectangleContainsScreenPoint(RectTransform rect, Vector2 screenPoint)
            => RectTransformUtility.RectangleContainsScreenPoint(rect, screenPoint, CameraFor(rect));

        public static float PixelsPerUnit(Transform space)
        {
            if (!space) return 1f;
            var camera = CameraFor(space);
            Vector2 origin = RectTransformUtility.WorldToScreenPoint(camera, space.TransformPoint(Vector3.zero));
            Vector2 right = RectTransformUtility.WorldToScreenPoint(camera, space.TransformPoint(Vector3.right));
            float scale = Vector2.Distance(origin, right);
            return !float.IsNaN(scale) && !float.IsInfinity(scale) && scale > .00001f ? scale : 1f;
        }
    }
}
