using System;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace GlitterPixel
{
    public sealed partial class GlitterApp
    {
        public GameObject completionTransitionBackground;
        public GameObject[] completionGameplayChrome;
        public RectMask2D completionBoardClip;
        public GlitterCompletionFireworks completionFireworks;
        public string CompletionPhase {get;private set;}="";
#if UNITY_EDITOR
        public event Action<string> CompletionPhaseObserved;
#endif
        static double CompletionNow=>Math.Floor(Time.realtimeSinceStartupAsDouble*1000)/1000;
        void SetCompletionPhase(string phase)
        {CompletionPhase=phase;
#if UNITY_EDITOR
            CompletionPhaseObserved?.Invoke(phase);
#endif
        }
        void ResetCompletionPresentation()
        {
            CancelCompletionCollection();
            completionTransitionBackground.SetActive(false);completionFireworks.Stop();completionBoardClip.enabled=true;foreach(var item in completionGameplayChrome)item.SetActive(true);CompletionPhase="";completionSource.Stop();
        }
        public Rect CompletionSlot
        {
            get
            {
                var rect=((RectTransform)canvas.transform).rect;float u=Mathf.Min(rect.width/720,rect.height/1280);return new Rect((rect.width-720*u)*.5f+90*u,113*u+(rect.height-1280*u)*.3f,540*u,540*u);
            }
        }
        Vector2 CompletionScreenPoint(Vector2 design)
        {var rect=(RectTransform)canvas.transform;return RectTransformUtility.WorldToScreenPoint(null,rect.TransformPoint(new Vector2(rect.rect.xMin+design.x,rect.rect.yMax-design.y)));}
        public static float CompletionResetDuration(float scale,Vector2 panScreen)
        {
            float zoomDistance=Mathf.Clamp01(Mathf.Abs(Mathf.Log(Mathf.Max(scale,.0001f)))/Mathf.Log(4)),panDistance=Mathf.Clamp01(panScreen.magnitude/360);return Mathf.Lerp(.42f,.72f,Mathf.Max(zoomDistance,panDistance));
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
            Vector2 fromCenter=DesignPoint(RectTransformUtility.WorldToScreenPoint(null,board.image.rectTransform.TransformPoint(board.image.rectTransform.rect.center))),viewportCenter=DesignPoint(RectTransformUtility.WorldToScreenPoint(null,board.viewport.TransformPoint(board.viewport.rect.center)));double started=CompletionNow;
            while(true)
            {
                if(token!=generation)yield break;float t=Mathf.Clamp01((float)((CompletionNow-started)/.55)),ease=GlitterRules.HintEase(t),currentZoom=Mathf.Lerp(fromZoom,zoom,ease);Vector2 center=Vector2.Lerp(fromCenter,slot.center,ease);board.SetCompletionPose(currentZoom,(viewportCenter-center)/Mathf.Max(board.BaseCell*currentZoom,.0001f));if(t>=1)break;yield return null;
            }
            board.SetCompletionPose(zoom,(viewportCenter-slot.center)/Mathf.Max(board.BaseCell*zoom,.0001f));
        }
        void PlayCompletionAudio(string path)
        {completionSource.Stop();if(!Player.sound)return;completionSource.clip=GlitterAssets.Audio(path);completionSource.volume=.7f;completionSource.Play();}
        IEnumerator CompleteLevel(int token)
        {
            CloseHardIntro();CancelTool();guidePanel.SetActive(false);floatingHint.SetActive(false);hintGeneration++;board.CancelMove();SetCompletionPhase("wait-group-feedback");
            while(feedbacks>0||board.HasGroupFeedback){if(token!=generation)yield break;yield return null;}
            completionSource.Stop();FinalizeCompletionRecord();SetCompletionPhase("hold");yield return new WaitForSecondsRealtime(.08f);if(token!=generation)yield break;
            SetCompletionPhase("reset");yield return ResetCompletedBoard(token);if(token!=generation)yield break;
            foreach(var item in completionGameplayChrome)item.SetActive(false);ClearProgressFlights();SetCompletionPhase("sweep");PlayCompletionAudio(Player.skin=="yarn"?"assets/skins/yarn/audio/yarn_level_complete":"assets/audio/sfx/completion_sweep");float duration=board.BeginSweep();
            while(board.CompletionSweepElapsed<duration){if(token!=generation)yield break;yield return null;}board.EndSweep();completionTransitionBackground.SetActive(true);PlayCompletionAudio("assets/audio/sfx/completion_reveal");
            SetCompletionPhase("shrink");yield return ShrinkCompletedBoard(token);if(token!=generation)yield break;
            completionFireworks.Play(CompletionScreenPoint(CompletionSlot.center));SetCompletionPhase("fireworks");yield return new WaitForSecondsRealtime(.65f);if(token!=generation)yield break;SetCompletionPhase("overlay");ShowResults(true);
        }
    }
}
