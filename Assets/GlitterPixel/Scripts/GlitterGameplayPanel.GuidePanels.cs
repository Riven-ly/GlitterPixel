using System;

namespace GlitterPixel
{
    public sealed partial class GlitterGameplayPanel
    {
        void ConnectGuidePanels()
        {
            var manager = UIManager.Instance;
            var tutorial = manager.GetUI<GlitterTutorialGuidePanel>();
            var idle = manager.GetUI<GlitterIdleZoomGuidePanel>();
            var hard = manager.GetUI<GlitterHardLevelIntroductionPanel>();
            var judgment = manager.GetUI<GlitterJudgmentFeedbackPanel>();
            if (!tutorial || !tutorial.View || !tutorial.Capture || !tutorial.Blocker ||
                !idle || !idle.View || !hard || !hard.Card || !hard.Opacity || !hard.Message || !hard.DifficultyUpBanner ||
                !judgment || !judgment.View)
                throw new InvalidOperationException("Gameplay requires its registered guide panels.");
            guidePanel = tutorial.gameObject;
            referenceGuide = tutorial.View;
            guideCapture = tutorial.Capture;
            forcedGuideBlocker = tutorial.Blocker;
            idleZoomGuide = idle.View;
            hardIntroPage = hard.gameObject;
            hardIntroCard = hard.Card;
            hardIntroOpacity = hard.Opacity;
            hardIntroMessage = hard.Message;
            difficultyUpBanner = hard.DifficultyUpBanner;
            judgmentFeedback = judgment.View;
            guideCapture.Filter = GuideBlocksPoint;
        }

        void HideGuidePanels()
        {
            if (guideCapture) guideCapture.Filter = null;
            if (forcedGuideBlocker) forcedGuideBlocker.gameObject.SetActive(false);
            if (referenceGuide)
            {
                referenceGuide.opacity.blocksRaycasts = false;
                referenceGuide.SetVisualVisible(false);
            }
            SetLocalActive(guidePanel, false);
            if (idleZoomGuide) idleZoomGuide.Hide();
            idleVisible = false;
            idleSeconds = 0;
            CloseHardIntro();
            if (judgmentFeedback) judgmentFeedback.Stop();
        }
    }
}
