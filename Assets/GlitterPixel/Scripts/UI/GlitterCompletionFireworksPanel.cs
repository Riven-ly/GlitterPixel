using UnityEngine;

namespace GlitterPixel
{
    public sealed class GlitterCompletionFireworksPanel : GlitterUIPanel
    {
        [SerializeField] GlitterCompletionFireworks view;
        public override void Refresh(object data = null) => view.Play((Vector2)data);
        protected override void OnDisable() { if (view) view.Stop(); base.OnDisable(); }
    }
}
