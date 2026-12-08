namespace GlitterPixel
{
    public partial class GlitterPlayer
    {
        public bool difficultyUpShown;
    }

    public sealed partial class GlitterGameSession
    {
        public bool Read(GlitterTutorialFlag flag)
        {
            switch (flag)
            {
                case GlitterTutorialFlag.TutorialDone: return Player.tutorialDone;
                case GlitterTutorialFlag.ZoomTutorialDone: return Player.zoomTutorialDone;
                case GlitterTutorialFlag.NavigationDone: return Player.navigationDone;
                case GlitterTutorialFlag.NavigationSuppressedOnUpgrade: return Player.navigationSuppressedOnUpgrade;
                case GlitterTutorialFlag.AutoColorExplained: return Player.autoColorExplained;
                case GlitterTutorialFlag.DoubleTapPending: return Player.doubleTapPending;
                case GlitterTutorialFlag.DoubleTapHandled: return Player.doubleTapHandled;
                case GlitterTutorialFlag.DoubleTapLearned: return Player.doubleTapLearned;
                case GlitterTutorialFlag.ZoomHintShown: return Player.zoomHintShown;
                case GlitterTutorialFlag.PinchZoomed: return Player.pinchZoomed;
                case GlitterTutorialFlag.ZoomButtonsShown: return Player.zoomButtonsShown;
                case GlitterTutorialFlag.ZoomButtonUsed: return Player.zoomButtonUsed;
                case GlitterTutorialFlag.StyleTipShown: return Player.styleTipShown;
                case GlitterTutorialFlag.DifficultyUpShown: return Player.difficultyUpShown;
                default: return false;
            }
        }
        public void Mark(GlitterTutorialFlag flag, bool value = true)
        {
            switch (flag)
            {
                case GlitterTutorialFlag.TutorialDone: Player.tutorialDone = value; break;
                case GlitterTutorialFlag.ZoomTutorialDone: Player.zoomTutorialDone = value; break;
                case GlitterTutorialFlag.NavigationDone: Player.navigationDone = value; break;
                case GlitterTutorialFlag.NavigationSuppressedOnUpgrade: Player.navigationSuppressedOnUpgrade = value; break;
                case GlitterTutorialFlag.AutoColorExplained: Player.autoColorExplained = value; break;
                case GlitterTutorialFlag.DoubleTapPending: Player.doubleTapPending = value; break;
                case GlitterTutorialFlag.DoubleTapHandled: Player.doubleTapHandled = value; break;
                case GlitterTutorialFlag.DoubleTapLearned: Player.doubleTapLearned = value; break;
                case GlitterTutorialFlag.ZoomHintShown: Player.zoomHintShown = value; break;
                case GlitterTutorialFlag.PinchZoomed: Player.pinchZoomed = value; break;
                case GlitterTutorialFlag.ZoomButtonsShown: Player.zoomButtonsShown = value; break;
                case GlitterTutorialFlag.ZoomButtonUsed: Player.zoomButtonUsed = value; break;
                case GlitterTutorialFlag.StyleTipShown: Player.styleTipShown = value; break;
                case GlitterTutorialFlag.DifficultyUpShown: Player.difficultyUpShown = value; break;
            }
            Player.Save();
        }
        public bool HasToolRecord(string id) => Player.toolTutorials.Contains(id);
        public void AddToolRecord(string id) { if (!HasToolRecord(id)) { Player.toolTutorials.Add(id); Player.Save(); } }
        public void SetNavigationVersion(int version) { Player.navigationVersion = version; Player.Save(); }
    }
}
