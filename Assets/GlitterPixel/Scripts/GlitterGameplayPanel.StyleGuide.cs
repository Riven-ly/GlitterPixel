using UnityEngine;
using UnityEngine.UI;

namespace GlitterPixel
{
    public sealed partial class GlitterGameplayPanel
    {
        bool navigationStyleGroupCompleted;
        float navigationStyleRead,navigationStyleLastTick=-1;
        bool StyleTransitionBusy=>NavigationMotion||ToolIntroPending||hardIntroActive||progressRibbons.Processing||judgmentFeedback.Playing||progressView.Processing;
        void ResetStyleGuide()
        {
            navigationStyleGroupCompleted=false;navigationStyleRead=0;navigationStyleLastTick=-1;
            if(!styleSelectionEnabled||LevelIndex!=2||Tutorials.Read(GlitterTutorialFlag.StyleTipShown))return;
            for(int group=0;group<State.Board.Pixels.Length;group++)if(State.Board.Pixels[group].Count>0&&State.IsComplete(group)){navigationStyleGroupCompleted=true;break;}
        }
        void NavigationGroupCommitted(int group)
        {
            if(!styleSelectionEnabled||LevelIndex!=2||navigationDisabled||Tutorials.Read(GlitterTutorialFlag.StyleTipShown))return;
            if(State.Board.Pixels[group].Count>0&&State.IsComplete(group)){navigationStyleGroupCompleted=true;navigationStable=-1;}
        }
        void UpdateStyleGuide(float now)
        {
            if(!styleSelectionEnabled||Tutorials.Read(GlitterTutorialFlag.StyleTipShown))return;bool needsColor=ToolIntroHasLesson;
            if(needsColor&&!navigationStyleGroupCompleted||StyleTransitionBusy){navigationStable=-1;return;}
            if(!needsColor){if(now-navigationEntered>=.6f)ShowStyleGuide();return;}
            if(navigationStable<0)navigationStable=now;if(now-navigationStable>=.5f)ShowStyleGuide();
        }
        void ShowStyleGuide()
        {
            if(!styleSelectionEnabled)return;
            var entry=skinButton.GetComponent<Button>();if(!skinButton.activeInHierarchy||!entry.IsInteractable())return;
            navigationKind=NavigationKind.Style;const string message="Try a different style!";
            referenceGuide.Present(GlitterReferenceGuide.Gesture.Tap,message,Vector2.zero,Vector2.zero);referenceGuide.Compact(message);referenceGuide.SetHandsVisible(false);referenceGuide.AnimateHands=false;
            Tutorials.Mark(GlitterTutorialFlag.StyleTipShown,true);navigationStyleRead=0;navigationStyleLastTick=Time.unscaledTime;UpdateStyleGuideGeometry();SaveNavigation();
        }
        void UpdateStyleGuideGeometry()
        {
            var rect=ScreenRect(skinButton.transform);float height=referenceGuide.PanelSize.y*referenceGuide.Factor*CanvasScale;
            var center=new Vector2(rect.center.x,rect.yMax+27*CanvasScale+height*.5f);referenceGuide.SetGeometry(rect.center,center);referenceGuide.HighlightScreen(Grow(rect,3*CanvasScale));
        }
        void NavigationStyleEntryPressed(){if(navigationKind==NavigationKind.Style)DismissNavigation();}
    }
}
