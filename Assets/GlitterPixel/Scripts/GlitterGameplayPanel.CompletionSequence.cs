using System;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace GlitterPixel
{
    public sealed partial class GlitterGameplayPanel
    {
        public GameObject completionTransitionBackground;
        public GameObject[] completionGameplayChrome;
        public RectMask2D completionBoardClip;
        public string CompletionPhase {get;private set;}="";
        static double CompletionNow=>Math.Floor(Time.realtimeSinceStartupAsDouble*1000)/1000;
        void SetCompletionPhase(string phase)=>CompletionPhase=phase;
        void ResetCompletionPresentation()
        {
            SetLocalActive(completionTransitionBackground,false);FireworksCancellationRequested?.Invoke();completionBoardClip.enabled=true;foreach(var item in completionGameplayChrome)item.SetActive(true);CompletionPhase="";
        }
        public Rect CompletionSlot
        {
            get
            {
                var rect=((RectTransform)transform).rect;float u=Mathf.Min(rect.width/1080,rect.height/1920);return new Rect((rect.width-1080*u)*.5f+135*u,169.5f*u+(rect.height-1920*u)*.3f,810*u,810*u);
            }
        }
        Vector2 CompletionScreenPoint(Vector2 design)
        {var rect=(RectTransform)transform;return GlitterUICoordinates.WorldToScreenPoint(rect,rect.TransformPoint(new Vector2(rect.rect.xMin+design.x,rect.rect.yMax-design.y)));}
        public static float CompletionResetDuration(float scale,Vector2 panScreen)
        {
            float zoomDistance=Mathf.Clamp01(Mathf.Abs(Mathf.Log(Mathf.Max(scale,.0001f)))/Mathf.Log(4)),panDistance=Mathf.Clamp01(panScreen.magnitude/540);return Mathf.Lerp(.42f,.72f,Mathf.Max(zoomDistance,panDistance));
        }
        IEnumerator ResetCompletedBoard(int token)
        {
            float fromZoom=board.Zoom;Vector2 fromPanScreen=board.Pan*board.CellSize;float duration=CompletionResetDuration(fromZoom,fromPanScreen);double started=CompletionNow;
            while(true)
            {
                if(token!=generation)yield break;float t=Mathf.Clamp01((float)((CompletionNow-started)/duration)),ease=1-(1-t)*(1-t)*(1-t),zoom=Mathf.Lerp(fromZoom,1,ease);board.SetCompletionPose(zoom,fromPanScreen*(1-ease)/Mathf.Max(board.BaseCell*zoom,.0001f));if(t>=1)break;yield return null;
            }
            board.SetCompletionPose(1,Vector2.zero);
        }
        IEnumerator ShrinkCompletedBoard(int token)
        {
            completionBoardClip.enabled=false;Rect slot=CompletionSlot;float zoom=Mathf.Min(slot.width/State.Board.Width,slot.height/State.Board.Height)/board.BaseCell,fromZoom=board.Zoom;
            Vector2 fromCenter=DesignPoint(GlitterUICoordinates.WorldToScreenPoint(board.image.rectTransform,board.image.rectTransform.TransformPoint(board.image.rectTransform.rect.center))),viewportCenter=DesignPoint(GlitterUICoordinates.WorldToScreenPoint(board.viewport,board.viewport.TransformPoint(board.viewport.rect.center)));double started=CompletionNow;
            while(true)
            {
                if(token!=generation)yield break;float t=Mathf.Clamp01((float)((CompletionNow-started)/.55)),ease=GlitterRules.HintEase(t),currentZoom=Mathf.Lerp(fromZoom,zoom,ease);Vector2 center=Vector2.Lerp(fromCenter,slot.center,ease);board.SetCompletionPose(currentZoom,(viewportCenter-center)/Mathf.Max(board.BaseCell*currentZoom,.0001f));if(t>=1)break;yield return null;
            }
            board.SetCompletionPose(zoom,(viewportCenter-slot.center)/Mathf.Max(board.BaseCell*zoom,.0001f));
        }
        void PlayCompletionAudio(string path){audioFeedback?.StopCompletion();if(session.Sound)audioFeedback?.PlayCompletion(path,.7f);}
        IEnumerator CompleteLevel(int token)
        {
            CompletionStarted?.Invoke();CloseHardIntro();CancelTool();SetLocalActive(guidePanel,false);hintGeneration++;CancelHint();board.CancelMove();
            while(feedbacks > 0 || judgmentFeedback.Playing || progressView.Processing || (ColorRewardFlightRunning?.Invoke() ?? false))
            {
                if(token!=generation||session==null||!isActiveAndEnabled)yield break;
                yield return null;
            }
            if(token!=generation||session==null||!isActiveAndEnabled)yield break;
            var completion=session.FinalizeCompletion();
            // Leave the current fill/arrival callback before the route hides Gameplay.
            yield return null;
            if(token!=generation||session==null||!isActiveAndEnabled)yield break;
            SetCompletionPhase("overlay");CompletionReady?.Invoke(completion);

            /* Previous completion presentation retained for reference.
            SetCompletionPhase("wait-group-feedback");
            while(feedbacks>0||board.HasGroupFeedback){if(token!=generation)yield break;yield return null;}
            var completion=session.FinalizeCompletion();SetCompletionPhase("hold");yield return new WaitForSecondsRealtime(.08f);if(token!=generation)yield break;
            SetCompletionPhase("reset");yield return ResetCompletedBoard(token);if(token!=generation)yield break;
            foreach(var item in completionGameplayChrome)item.SetActive(false);ClearProgressFlights();SetCompletionPhase("sweep");PlayCompletionAudio(session.Skin=="yarn"?"assets/skins/yarn/audio/yarn_level_complete":"assets/audio/sfx/completion_sweep");float duration=board.BeginSweep();
            while(board.CompletionSweepElapsed<duration){if(token!=generation)yield break;yield return null;}board.EndSweep();SetLocalActive(completionTransitionBackground,true);PlayCompletionAudio("assets/audio/sfx/completion_reveal");
            SetCompletionPhase("shrink");yield return ShrinkCompletedBoard(token);if(token!=generation)yield break;
            FireworksRequested?.Invoke(CompletionScreenPoint(CompletionSlot.center));SetCompletionPhase("fireworks");yield return new WaitForSecondsRealtime(.65f);if(token!=generation)yield break;SetCompletionPhase("overlay");board.OnCompletionHandoff();CompletionReady?.Invoke(completion);
            */
        }
    }
}
