using UnityEngine;

namespace GlitterPixel
{
    /// <summary>A managed guide overlay whose own capture filter controls gameplay input.</summary>
    public abstract class GlitterGameplayGuidePanel : GlitterUIPanel
    {
        public Transform root;
        public abstract void Show();

        protected virtual void Awake()
        {
            RectTransform rect = root.GetComponent<RectTransform>();
            float topBlockHeight = Screen.height - Screen.safeArea.yMax;
            rect.offsetMax = new Vector2(0, -topBlockHeight);
        }

        protected virtual void Reset()
        {
            uIPanelLayer = UIPanelLayer.Layer2;
            BlocksGameplayInput = false;
            panelAnim = null;
        }

        public static void SetVisible(GameObject view, bool visible)
        {
            if (!view) return;
            var panel = view.GetComponentInParent<GlitterGameplayGuidePanel>(true);
            if (!panel)
            {
                view.SetActive(visible);
                return;
            }
            if (visible)
            {
                if (view != panel.gameObject && !view.activeSelf) view.SetActive(true);
                if (!panel.isOpen || !panel.gameObject.activeSelf) panel.Show();
            }
            else if (panel.gameObject.activeSelf) panel.Hide();
        }
    }
}
