namespace GlitterPixel
{
    public sealed class GlitterIdleZoomGuidePanel : GlitterGameplayGuidePanel
    {
        public GlitterReferenceGuide View;

        public override void Show() => UIManager.Instance.OpenUI<GlitterIdleZoomGuidePanel>();
    }
}
