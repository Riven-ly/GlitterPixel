using UnityEngine;
using UnityEngine.UI;

namespace GlitterPixel
{
    public sealed class GlitterHardLevelIntroductionPanel : GlitterGameplayGuidePanel
    {
        public RectTransform Card;
        public CanvasGroup Opacity;
        public Text Message;
        public CanvasGroup DifficultyUpBanner;

        public override void Show() => UIManager.Instance.OpenUI<GlitterHardLevelIntroductionPanel>();
    }
}
