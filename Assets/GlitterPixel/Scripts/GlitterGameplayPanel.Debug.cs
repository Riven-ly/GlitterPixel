#if UNITY_EDITOR
using UnityEngine;

namespace GlitterPixel
{
    public sealed partial class GlitterGameplayPanel
    {
        public bool CanDebugCompleteLevel => Application.isPlaying && isActiveAndEnabled &&
            session is GlitterGameSession && session.IsGameplayActive && State != null &&
            !levelStartGuidesHeld && !Completing && !skinSwitching && !applicationPaused && !Modal;
        public bool CanDebugCompleteColor => CanDebugCompleteLevel && !State.Complete;

        public bool DebugCompleteColor()
        {
            if (!CanDebugCompleteColor) return false;
            if (tutorialPhase > 0) CompleteFirstTutorial();
            ClearDoubleTap(); CancelTool(); StopToolPresentation(); CancelHint();
            board.ClearHint();
            return ((GlitterGameSession)session).DebugCompleteColor();
        }

        public bool DebugCompleteLevel()
        {
            if (!CanDebugCompleteLevel) return false;
            generation++; selectionGeneration++; feedbackGeneration++; feedbacks = 0;
            StopAllCoroutines(); CancelTool(); StopToolPresentation(); CancelHint(); hintGeneration++;
            ClearDoubleTap(); ClearToolTutorial(); CloseHardIntro(); ResetNavigation(false);
            ResetFirstTutorial(); SetLocalActive(guidePanel, false); boardInput.CancelForStyle();
            board.ClearHint(); board.CancelMove(); judgmentFeedback.Stop();
            ClearVisualFlights(); ClearProgressFlights();
            operationByCell.Clear(); pendingFillSources.Clear(); requestSources.Clear(); arrivalEffects.Clear();
            bool complete;
            silentPresentation = true;
            try { complete = ((GlitterGameSession)session).DebugCompleteLevel(); }
            finally { silentPresentation = false; }
            if (!complete) return false;
            if (LevelIndex == 0 && !Tutorials.Read(GlitterTutorialFlag.TutorialDone)) CompleteFirstTutorial();
            board.ChangeSkin(session.Skin); SetupPalette(); progressView.SetProgress(State.Progress, false);
            UpdateVisualFrames();
            OnBoardFilled();
            return true;
        }
    }
}
#endif
