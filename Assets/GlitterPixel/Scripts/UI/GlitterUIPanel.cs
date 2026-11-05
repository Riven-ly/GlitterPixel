using System;
using System.Collections.Generic;
using UnityEngine;

namespace GlitterPixel
{
    /// <summary>A named prefab instance managed by the reusable UI framework.</summary>
    [DisallowMultipleComponent]
    public class GlitterUIPanel : UIBase
    {
        public bool BlocksGameplayInput = true;
        static readonly HashSet<GlitterUIPanel> visible = new HashSet<GlitterUIPanel>();
        internal static event Action<GlitterUIPanel> Opening;
        public static event Action BlockingOverlaysChanged;
        static bool lastBlockingOverlay;
        bool closing;

        static void NotifyBlockingOverlays()
        {
            bool blocked=AnyBlockingOverlay;
            if(blocked==lastBlockingOverlay)return;
            lastBlockingOverlay=blocked;BlockingOverlaysChanged?.Invoke();
        }

        public static bool AnyBlockingOverlay
        {
            get
            {
                foreach (var panel in visible)
                    if (panel && panel.isActiveAndEnabled && panel.isOpen && panel.BlocksGameplayInput &&
                        (panel.uIPanelLayer == UIPanelLayer.Layer1 || panel.uIPanelLayer == UIPanelLayer.Layer2)) return true;
                return false;
            }
        }

        public override void Open(object data = null, Action onClosed = null)
        {
            Opening?.Invoke(this);
            base.Open(data, onClosed);
            NotifyBlockingOverlays();
        }

        public override void Hide()
        {
            if (!gameObject.activeSelf || closing) return;
            closing = true;
            base.Hide();
            NotifyBlockingOverlays();
        }

        protected virtual void OnEnable() { isOpen = true; closing = false; visible.Add(this); NotifyBlockingOverlays(); }
        protected virtual void OnDisable() { isOpen = false; closing = false; visible.Remove(this); NotifyBlockingOverlays(); }
        protected virtual void OnDestroy() { isOpen = false; closing = false; visible.Remove(this); NotifyBlockingOverlays(); }
    }

    public static class GlitterUIVisibility
    {
        public static void SetActive(GameObject view, bool visible)
        {
            if (!view) return;
            var panel = view.GetComponent<GlitterUIPanel>();
            if (!panel)
            {
                view.SetActive(visible);
                return;
            }
            if (visible)
            {
                if (!panel.isOpen || !view.activeSelf) panel.Open();
            }
            else if (view.activeSelf || panel.isOpen) panel.Hide();
        }
    }
}
