using UnityEngine;

namespace GlitterPixel.Withdrawal
{
    public sealed class TwoPointMiddle : MonoBehaviour
    {
        public Transform objA, objB;
        // Retained for serialized compatibility; dimension changes trigger layout instead of polling.
        public bool updateEveryFrame;
        void OnEnable() { SetMiddleY(); ScheduleLayout(); }
        void OnDisable() => Canvas.willRenderCanvases -= ApplyLayout;
        void OnRectTransformDimensionsChange() => ScheduleLayout();
        void OnTransformParentChanged() => ScheduleLayout();
        void ScheduleLayout()
        {
            if (!isActiveAndEnabled) return;
            Canvas.willRenderCanvases -= ApplyLayout; Canvas.willRenderCanvases += ApplyLayout;
        }
        void ApplyLayout() { Canvas.willRenderCanvases -= ApplyLayout; SetMiddleY(); }
        public void SetMiddleY()
        {
            if (!objA || !objB) return;
            var position = transform.position; position.y = (objA.position.y + objB.position.y) * .5f; transform.position = position;
        }
    }
}
