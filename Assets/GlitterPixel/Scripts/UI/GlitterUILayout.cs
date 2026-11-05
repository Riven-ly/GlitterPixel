using UnityEngine;

namespace GlitterPixel
{
    /// <summary>Places UI in its parent's native units while preserving authored anchors and pivots.</summary>
    public static class GlitterUILayout
    {
        public static void SetSize(RectTransform target, Vector2 size)
        {
            target.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, size.x);
            target.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, size.y);
        }

        // point is the target pivot's position measured from its parent's top-left corner.
        // Parent animation scale is deliberately excluded, so layout never cancels popup animations.
        public static void SetPivotPosition(RectTransform target, Vector2 point)
        {
            var parent = target.parent as RectTransform;
            if (!parent) return;
            var bounds = parent.rect;
            var anchor = new Vector2(Mathf.LerpUnclamped(target.anchorMin.x, target.anchorMax.x, target.pivot.x),
                Mathf.LerpUnclamped(target.anchorMin.y, target.anchorMax.y, target.pivot.y));
            var reference = bounds.min + Vector2.Scale(bounds.size, anchor);
            var local = new Vector2(bounds.xMin + point.x, bounds.yMax - point.y);
            target.anchoredPosition = local - reference;
        }

        // box gives the unscaled rectangle in parent units; use SetPivotPosition separately for scaled cards.
        public static void SetRect(RectTransform target, Rect box)
        {
            SetSize(target, box.size);
            SetPivotPosition(target, new Vector2(box.x + box.width * target.pivot.x,
                box.y + box.height * (1 - target.pivot.y)));
        }
    }
}
