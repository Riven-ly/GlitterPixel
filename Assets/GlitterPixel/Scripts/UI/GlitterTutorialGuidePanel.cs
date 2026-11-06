using UnityEngine.UI;

namespace GlitterPixel
{
    public sealed class GlitterTutorialGuidePanel : GlitterGameplayGuidePanel
    {
        public GlitterReferenceGuide View;
        public GlitterGuideCaptureFilter Capture;
        public Image Blocker;

        public override void Show() => UIManager.Instance.OpenUI<GlitterTutorialGuidePanel>();
    }
}
