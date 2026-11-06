namespace GlitterPixel
{
    public sealed class GlitterJudgmentFeedbackPanel : GlitterGameplayGuidePanel
    {
        public GlitterJudgmentFeedback View;

        public override void Show() => UIManager.Instance.OpenUI<GlitterJudgmentFeedbackPanel>();

        protected override void OnDisable()
        {
            if (View) View.Stop();
            base.OnDisable();
        }
    }
}
