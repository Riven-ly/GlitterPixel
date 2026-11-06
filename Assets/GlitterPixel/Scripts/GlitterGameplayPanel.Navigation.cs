using UnityEngine;

namespace GlitterPixel
{
    public sealed partial class GlitterGameplayPanel
    {
        enum NavigationKind { None, DoubleTap, Success, Pinch, Buttons, Style }
        struct NavigationView
        {
            public int group,count,zoom,x,y,width,height;
            public bool Same(NavigationView other)=>group==other.group&&count==other.count&&zoom==other.zoom&&x==other.x&&y==other.y&&width==other.width&&height==other.height;
        }
        [System.NonSerialized] public UnityEngine.UI.Image forcedGuideBlocker;
        GlitterBoardInput navigationInput;
        NavigationKind navigationKind;
        NavigationView navigationView,navigationSearchedView;
        bool navigationDisabled,navigationForced,navigationHasView,navigationHasSearch,navigationDoublePresented;
        int navigationTarget=-1,pendingAutoGroup=-1;
        float navigationCheck,navigationStable=-1,navigationLastInput=-1,navigationSuccessUntil,navigationRead,navigationLastTick=-1;
        Vector2 navigationSuccessCenter;
        float navigationEntered,navigationButtonRead,navigationButtonLastTick=-1;
        bool navigationPinchFinished,navigationButtonSkipped,navigationButtonReset;
        bool NavigationDoubleDone=>Tutorials.Read(GlitterTutorialFlag.DoubleTapHandled)||Tutorials.Read(GlitterTutorialFlag.DoubleTapLearned);
        public bool ForcedDoubleGuide=>!levelStartGuidesHeld&&navigationForced&&!navigationDisabled&&LevelIndex==0&&!NavigationDoubleDone;
        bool NavigationBlocked=>levelStartGuidesHeld||!applicationFocused||applicationPaused||Armed.Length>0||presenting||FirstTutorialShowing||Modal||board.IsHintMove||ToolTutorialActive||Selected<0||skinSwitching;
        bool NavigationMotion=>board.Moving||board.Rebounding||navigationInput.GestureDragged||NavigationPointerHeld||Mathf.Abs(board.Zoom-board.TargetZoom)>.001f||pendingAutoGroup>=0||Flights.Count>0||Threads.Count>0||shimmerFill.PendingCount>0||feedbacks>0||board.HasGroupFeedback||board.HasFillAnimation||paletteMotion.TutorialTransitionActive;
        bool NavigationIdleReady=>navigationLastInput<0||Time.unscaledTime-navigationLastInput>=.5f;
        void ResetNavigation(bool gameplay)
        {
            navigationInput=boardInput;navigationKind=NavigationKind.None;navigationDisabled=!gameplay||Tutorials.Read(GlitterTutorialFlag.NavigationSuppressedOnUpgrade);
            navigationForced=navigationHasView=navigationHasSearch=navigationDoublePresented=false;navigationTarget=-1;navigationRead=0;navigationLastTick=navigationLastInput=-1;navigationCheck=0;navigationStable=-1;pendingAutoGroup=-1;
            navigationEntered=Time.unscaledTime;navigationButtonRead=0;navigationButtonLastTick=-1;navigationButtonSkipped=false;
            bool legacyComplete=Tutorials.NavigationVersion<2&&Tutorials.Read(GlitterTutorialFlag.ZoomButtonsShown)&&Tutorials.Read(GlitterTutorialFlag.DoubleTapLearned);
            navigationPinchFinished=Tutorials.Read(GlitterTutorialFlag.ZoomHintShown)||Tutorials.Read(GlitterTutorialFlag.PinchZoomed)||Tutorials.Read(GlitterTutorialFlag.ZoomButtonsShown)||Tutorials.Read(GlitterTutorialFlag.ZoomButtonUsed)||legacyComplete;
            navigationHeldMouse=false;navigationTouches.Clear();
            ResetStyleGuide();
            ResetForcedPointer();SetGuideCapture(false);referenceGuide.SetVisualVisible(false);
        }
        NavigationView CurrentNavigationView()=>new NavigationView{group=Selected,count=State.Count,zoom=Mathf.FloorToInt(board.Zoom*1000+.5f),x=Mathf.FloorToInt(board.Pan.x*1000+.5f),y=Mathf.FloorToInt(board.Pan.y*1000+.5f),width=Screen.width,height=Screen.height};
        void SaveNavigation(){Tutorials.SetNavigationVersion(5);session.Save();}
        void InvalidateNavigation(){navigationStable=-1;navigationHasSearch=false;navigationCheck=0;}
        void NavigationAutoColorSelected()
        {
            if(navigationDisabled||LevelIndex!=0||NavigationDoubleDone||Tutorials.Read(GlitterTutorialFlag.AutoColorExplained))return;
            Tutorials.Mark(GlitterTutorialFlag.AutoColorExplained,true);Tutorials.Mark(GlitterTutorialFlag.DoubleTapPending,true);SaveNavigation();InvalidateNavigation();ReserveDoubleHandoff();
        }
        void TickNavigation()
        {
            if(levelStartGuidesHeld||navigationDisabled)return;float now=Time.unscaledTime;
            if(navigationKind==NavigationKind.DoubleTap&&referenceGuide.VisualVisible&&referenceGuide.HandsVisible&&!NavigationBlocked&&!NavigationMotion)
            {if(navigationLastTick>=0)navigationRead+=Mathf.Max(0,now-navigationLastTick);navigationLastTick=now;}else navigationLastTick=-1;
            if(Completing||State.Complete){navigationDisabled=true;navigationForced=false;DismissNavigation();SetGuideCapture(false);return;}
            if(navigationKind==NavigationKind.Success&&now>=navigationSuccessUntil)DismissNavigation();
            if(LevelIndex==2&&!styleSelectionEnabled){if(navigationKind==NavigationKind.Style)DismissNavigation();return;}
            if(LevelIndex>2||navigationKind==NavigationKind.None&&(LevelIndex==0&&NavigationDoubleDone||LevelIndex==1&&navigationPinchFinished&&NavigationButtonTipDone))return;
            if(NavigationBlocked)
            {HideNavigationForBlock();return;}
            if(navigationKind==NavigationKind.Success){referenceGuide.SetVisualVisible(true);return;}
            if(navigationKind==NavigationKind.Style)
            {
                referenceGuide.SetVisualVisible(true);if(navigationStyleLastTick>=0)navigationStyleRead+=Mathf.Max(0,now-navigationStyleLastTick);navigationStyleLastTick=now;
                if(navigationStyleRead>=3)DismissNavigation();return;
            }
            if(LevelIndex==2){UpdateStyleGuide(now);return;}
            if(now<navigationCheck)return;navigationCheck=now+.1f;
            if(NavigationPointerHeld)navigationLastInput=now;
            var view=CurrentNavigationView();if(!navigationHasView||!view.Same(navigationView))
            {navigationView=view;navigationHasView=true;navigationStable=-1;if(navigationKind==NavigationKind.DoubleTap)DismissNavigation();}
            if(navigationKind==NavigationKind.Buttons)
            {
                referenceGuide.SetVisualVisible(true);if(navigationButtonLastTick>=0)navigationButtonRead+=Mathf.Max(0,now-navigationButtonLastTick);navigationButtonLastTick=now;
                if(navigationButtonRead>=3){Tutorials.Mark(GlitterTutorialFlag.ZoomButtonsShown,true);SaveNavigation();DismissNavigation();}return;
            }
            if(LevelIndex==1){UpdateSecondLevelNavigation(now);return;}UpdateDoubleGuide(now,view);
        }
        bool NavigationButtonTipDone=>navigationButtonSkipped||Tutorials.Read(GlitterTutorialFlag.ZoomButtonsShown)||Tutorials.Read(GlitterTutorialFlag.ZoomButtonUsed);
        void UpdateSecondLevelNavigation(float now)
        {
            if(!navigationPinchFinished)
            {
                if(NavigationMotion){navigationStable=-1;return;}
                if(board.Zoom>1.0001f){navigationPinchFinished=true;Tutorials.Mark(GlitterTutorialFlag.PinchZoomed,true);SaveNavigation();DismissNavigation();InvalidateNavigation();}
                else if(now-navigationEntered>=.6f&&board.MaxZoom>1.001f)ShowPinchGuide();
                else navigationPinchFinished=board.MaxZoom<=1.001f;return;
            }
            if(!NavigationButtonTipDone)
            {
                if(NavigationMotion||!NavigationIdleReady){navigationStable=-1;return;}
                if(navigationStable<0)navigationStable=now;if(now-navigationStable>=.5f)ShowZoomButtonGuide();
            }
        }
        void ShowPinchGuide()
        {
            if(navigationKind==NavigationKind.Pinch){referenceGuide.SetVisualVisible(true);return;}
            Tutorials.Mark(GlitterTutorialFlag.ZoomHintShown,true);session.Save();navigationKind=NavigationKind.Pinch;SetLocalActive(guidePanel,true);
            const string message="Pinch to zoom and see highlighted areas clearly.";
            referenceGuide.PinchLoopSeconds=.89f;referenceGuide.Present(GlitterReferenceGuide.Gesture.Pinch,message,Vector2.zero,Vector2.zero);referenceGuide.Compact(message,1000,160);UpdateNavigationGeometry();
        }
        void ShowZoomButtonGuide()
        {
            if(!zoomButton.activeInHierarchy){navigationButtonSkipped=true;return;}
            navigationKind=NavigationKind.Buttons;SetLocalActive(guidePanel,true);navigationButtonReset=board.ShouldResetZoom;
            referenceGuide.ActionRows();referenceGuide.SetHandsVisible(false);navigationButtonRead=0;navigationButtonLastTick=Time.unscaledTime;UpdateNavigationGeometry();
        }
        void NavigationZoomButtonPressed()
        {
            navigationPinchFinished=true;Tutorials.Mark(GlitterTutorialFlag.ZoomButtonUsed);Tutorials.Mark(GlitterTutorialFlag.PinchZoomed);SaveNavigation();
            if(FinishDoubleHint())return;DismissNavigation();InvalidateNavigation();
        }
        void UpdateDoubleGuide(float now,NavigationView view)
        {
            if(NavigationDoubleDone||!Tutorials.Read(GlitterTutorialFlag.DoubleTapPending))return;ReserveDoubleHandoff();
            if(navigationKind==NavigationKind.None&&!ForcedDoubleGuide&&!NavigationIdleReady)return;
            if(navigationKind==NavigationKind.DoubleTap&&!navigationInput.GestureDragged&&navigationInput.PointerActive){navigationStable=-1;return;}
            if(NavigationMotion||Selected>=0&&State.GroupCount[Selected]>0)
            {navigationStable=-1;if(navigationKind==NavigationKind.DoubleTap)DismissNavigation();return;}
            if(navigationStable<0){navigationStable=now;if(!ForcedDoubleGuide)return;}
            if(!ForcedDoubleGuide&&now-navigationStable<.5f)return;
            if(navigationKind==NavigationKind.DoubleTap&&navigationTarget>=0&&State.CanFill(navigationTarget)&&State.Board.Groups[navigationTarget]!=Selected)
            {
                if(TutorialOverUI(board.ScreenCenter(navigationTarget))){DismissNavigation();navigationHasSearch=false;return;}
                bool wasVisible=referenceGuide.VisualVisible&&referenceGuide.HandsVisible;referenceGuide.SetVisualVisible(true);UpdateNavigationGeometry();
                if(NavigationIdleReady&&!wasVisible)referenceGuide.ResumeDemo(navigationRead);return;
            }
            if(!navigationHasSearch||!view.Same(navigationSearchedView))
            {navigationSearchedView=view;navigationHasSearch=true;navigationTarget=GlitterTutorialTarget.Find(board,CanvasScale,Selected,DoubleTargetArea(),ScreenRect(board.viewport).center,TutorialOverUI);}
            navigationKind=NavigationKind.DoubleTap;navigationDoublePresented=true;SetLocalActive(guidePanel,true);
            const string message="Color switched automatically!\nDouble-tap a different number to switch colors.";
            referenceGuide.Present(navigationTarget>=0?GlitterReferenceGuide.Gesture.DoubleTap:GlitterReferenceGuide.Gesture.Text,message,Vector2.zero,Vector2.zero);
            referenceGuide.TwoLines(message);referenceGuide.SetHandArt(.8f);navigationForced=navigationTarget>=0;referenceGuide.ResumeDemo(navigationRead);navigationLastTick=now;UpdateNavigationGeometry();SetGuideCapture(ForcedDoubleGuide);
        }
        void ReserveDoubleHandoff(bool pointerReleased=false)
        {
            if(navigationForced||navigationKind!=NavigationKind.None||navigationDisabled||LevelIndex!=0||NavigationDoubleDone||!Tutorials.Read(GlitterTutorialFlag.DoubleTapPending)||NavigationBlocked||!gameObject.activeInHierarchy)return;
            if(navigationInput.PointerActive&&!pointerReleased||board.Moving||board.Rebounding||Mathf.Abs(board.Zoom-board.TargetZoom)>.001f||State.GroupCount[Selected]>0)return;
            if((paletteMotion.PointerDown||paletteMotion.Dragging)&&!pointerReleased)return;
            int target=GlitterTutorialTarget.Find(board,CanvasScale,Selected,DoubleTargetArea(),ScreenRect(board.viewport).center,TutorialOverUI);if(target<0||TutorialOverUI(board.ScreenCenter(target)))return;
            navigationTarget=target;navigationForced=true;navigationCheck=0;SetGuideCapture(true);
        }
        void UpdateNavigationGeometry()
        {
            if(navigationKind==NavigationKind.None||!referenceGuide.VisualVisible)return;
            if(navigationKind==NavigationKind.Style){UpdateStyleGuideGeometry();return;}
            if(navigationKind==NavigationKind.Pinch)
            {referenceGuide.SetGeometry(ScreenRect(board.viewport).center-new Vector2(0,60*CanvasScale),TutorialNoticeCenter());return;}
            if(navigationKind==NavigationKind.Buttons){UpdateZoomButtonGuideGeometry();return;}
            Vector2 target=navigationTarget>=0?board.ScreenCenter(navigationTarget):Vector2.zero;
            referenceGuide.SetGeometry(target,navigationKind==NavigationKind.Success?navigationSuccessCenter:TutorialNoticeCenter());
            if(navigationKind==NavigationKind.DoubleTap&&navigationTarget>=0)referenceGuide.HighlightScreen(DoubleTargetClickRect());
        }
        void UpdateZoomButtonGuideGeometry()
        {
            if(navigationButtonReset!=board.ShouldResetZoom){navigationButtonReset=board.ShouldResetZoom;referenceGuide.ActionRows();referenceGuide.SetHandsVisible(false);}
            Rect button=ScreenRect(zoomButton.transform);float factor=referenceGuide.Factor*CanvasScale,margin=24*factor,right=button.xMin-24*CanvasScale;
            float top=Screen.height-button.center.y-69*factor;top=Mathf.Max(top,Screen.height-TutorialHeaderClearTop());Vector2 center;
            if((right-margin)/factor>=840)
            {
                referenceGuide.SetActionPanelWidth((right-margin)/factor);Vector2 size=referenceGuide.PanelSize*factor;
                center=new Vector2(right-size.x*.5f,Screen.height-top-size.y*.5f);
            }
            else
            {
                referenceGuide.SetActionPanelWidth(900);Vector2 size=referenceGuide.PanelSize*factor;
                top=Mathf.Max(Screen.height-ScreenRect(board.viewport).yMax+27*CanvasScale,Screen.height-button.yMin+18*CanvasScale);
                float x=Mathf.Clamp(button.center.x,margin+size.x*.5f,Screen.width-margin-size.x*.5f);center=new Vector2(x,Screen.height-top-size.y*.5f);
            }
            referenceGuide.SetGeometry(button.center,center);referenceGuide.HighlightScreen(Grow(button,-12*CanvasScale));
        }
        Rect DoubleTargetClickRect()
        {
            float width=Mathf.Max(108*CanvasScale,board.CellSize*CanvasScale);Vector2 center=board.ScreenCenter(navigationTarget);
            Rect canvasRect=new Rect(0,ScreenRect(paletteScroll.transform).yMax+9*CanvasScale,Screen.width,0);canvasRect.yMax=ScreenRect(board.viewport).yMax;
            return Intersection(new Rect(center-Vector2.one*width*.5f,Vector2.one*width),canvasRect);
        }
        bool DoubleTargetReady=>navigationKind==NavigationKind.DoubleTap&&referenceGuide.VisualVisible&&navigationTarget>=0&&State.CanFill(navigationTarget)&&State.Board.Groups[navigationTarget]!=Selected;
        bool DoubleTargetContains(Vector2 point)
        {
            if(!DoubleTargetReady)return false;Rect r=DoubleTargetClickRect();if(!r.Contains(point))return false;float radius=Mathf.Min(r.width,r.height)*.16f;
            Vector2 inner=new Vector2(Mathf.Clamp(point.x,r.xMin+radius,r.xMax-radius),Mathf.Clamp(point.y,r.yMin+radius,r.yMax-radius));return (point-inner).sqrMagnitude<=radius*radius;
        }
        void HandleForcedDoubleTap(Vector2 point,bool shortTap=true)
        {
            if(!ForcedDoubleGuide)return;
            if(!shortTap||!DoubleTargetContains(point)){forcedTapAt=-1;return;}
            float now=GlitterTouchInput.UnscaledTime,limit=48*CanvasScale;
            if(forcedTapAt>=0&&now-forcedTapAt<DoubleTapInterval&&(point-forcedTapPosition).sqrMagnitude<=limit*limit)
            {
                int group=State.Board.Groups[navigationTarget];forcedTapAt=-1;Click();SelectGroupCore(group,false,true,true);
                if(Selected==group)NavigationDoubleSelected();return;
            }
            forcedTapAt=now;forcedTapPosition=point;
        }
        void NavigationDoubleSelected()
        {
            if(navigationDisabled||Tutorials.Read(GlitterTutorialFlag.DoubleTapLearned)||Completing||LevelIndex!=0&&!Tutorials.Read(GlitterTutorialFlag.AutoColorExplained)&&!Tutorials.Read(GlitterTutorialFlag.DoubleTapHandled)&&!Tutorials.Read(GlitterTutorialFlag.DoubleTapPending))return;
            Tutorials.Mark(GlitterTutorialFlag.DoubleTapLearned);Tutorials.Mark(GlitterTutorialFlag.DoubleTapHandled);Tutorials.Mark(GlitterTutorialFlag.DoubleTapPending,false);navigationForced=false;ResetForcedPointer();SaveNavigation();
            if(LevelIndex!=0)return;navigationSuccessCenter=ScreenRect(referenceGuide.panel).center;DismissNavigation();navigationKind=NavigationKind.Success;SetLocalActive(guidePanel,true);
            const string message="Color switched! Tap a highlighted area.";referenceGuide.Present(GlitterReferenceGuide.Gesture.Text,message,Vector2.zero,navigationSuccessCenter);referenceGuide.Compact(message,900);navigationSuccessUntil=Time.unscaledTime+2;SetGuideCapture(false);UpdateNavigationGeometry();
        }
        void NavigationSelection(bool manual,bool fromDouble)
        {if(manual&&!fromDouble&&FinishDoubleHint())return;if(navigationKind==NavigationKind.DoubleTap)DismissNavigation();InvalidateNavigation();}
        void NavigationFill()
        {navigationLastInput=Time.unscaledTime;if(FinishDoubleHint())return;if(navigationKind==NavigationKind.Success)DismissNavigation();InvalidateNavigation();}
        public void NavigationPointerPressed()
        {navigationLastInput=Time.unscaledTime;if(navigationKind==NavigationKind.None)InvalidateNavigation();if(navigationKind==NavigationKind.DoubleTap)referenceGuide.SetHandsVisible(false);}
        void NavigationZoomStarted(){navigationLastInput=Time.unscaledTime;if(FinishDoubleHint())return;InvalidateNavigation();}
        void NavigationScrollInput(){navigationLastInput=Time.unscaledTime;}
        bool FinishDoubleHint()
        {
            if(LevelIndex==0||!navigationDoublePresented||NavigationDoubleDone)return false;
            Tutorials.Mark(GlitterTutorialFlag.DoubleTapHandled,true);Tutorials.Mark(GlitterTutorialFlag.DoubleTapPending,false);SaveNavigation();DismissNavigation();InvalidateNavigation();return true;
        }
        void NavigationFocusChanged(bool focused)
        {if(!focused){ResetForcedPointer();navigationTouches.Clear();navigationHeldMouse=false;navigationStable=-1;navigationLastTick=navigationButtonLastTick=navigationStyleLastTick=-1;if(navigationKind!=NavigationKind.None)referenceGuide.SetVisualVisible(false);}SetGuideCapture(ForcedDoubleGuide&&focused);}
        void HideNavigationForBlock()
        {
            if(ForcedDoubleGuide)ResetForcedPointer();navigationStable=-1;navigationButtonLastTick=navigationStyleLastTick=-1;
            if(navigationKind!=NavigationKind.None)referenceGuide.SetVisualVisible(false);
        }
        void DismissNavigation()
        {
            ResetForcedPointer();bool wasVisible=navigationKind!=NavigationKind.None;navigationKind=NavigationKind.None;navigationLastTick=navigationButtonLastTick=navigationStyleLastTick=-1;
            if(ForcedDoubleGuide){SetLocalActive(guidePanel,true);referenceGuide.SetVisualVisible(false);}else if(wasVisible)SetLocalActive(guidePanel,false);
        }
        bool TutorialOverUI(Vector2 point)
        {
            var palette=ScreenRect(paletteScroll.transform);if(point.x<0||point.x>=Screen.width||point.y>Screen.height||point.y<=palette.yMax+9*CanvasScale)return true;
            foreach(var entry in new[]{settingsEntry,zoomButton,skinButton,cycleButton})if(entry.activeInHierarchy&&ScreenRect(entry.transform).Contains(point))return true;
            if(galleryEntry&&galleryEntry.gameObject.activeInHierarchy&&ScreenRect(galleryEntry).Contains(point))return true;
            foreach(var button in toolButtons)if(button.gameObject.activeInHierarchy&&ScreenRect(button.transform).Contains(point))return true;
            return progressView.ContainsScreenPoint(point);
        }
        Rect DoubleTargetArea()
        {
            float u=CanvasScale;var viewport=ScreenRect(board.viewport);float top=Screen.height-viewport.yMax,paletteTop=Screen.height-ScreenRect(paletteScroll.transform).yMax-9*u;
            var clear=new Rect(108*u,top+240*u,Screen.width-216*u,paletteTop-top-465*u);
            float noticeTop=Screen.height-TutorialNoticeTop(),targetTop=Mathf.Max(clear.yMin,noticeTop+160*u+30*u);
            clear.height-=targetTop-clear.yMin;clear.y=targetTop;
            Rect screenClear=new Rect(clear.x,Screen.height-clear.yMax,clear.width,clear.height);Vector2 size=new Vector2(Screen.width*.68f,viewport.height*.6f);
            return Intersection(new Rect(viewport.center-size*.5f,size),screenClear);
        }
        static Rect Intersection(Rect a,Rect b)
        {float x=Mathf.Max(a.xMin,b.xMin),y=Mathf.Max(a.yMin,b.yMin);return new Rect(x,y,Mathf.Max(0,Mathf.Min(a.xMax,b.xMax)-x),Mathf.Max(0,Mathf.Min(a.yMax,b.yMax)-y));}
        static Rect Grow(Rect rect,float amount)=>new Rect(rect.x-amount,rect.y-amount,rect.width+amount*2,rect.height+amount*2);
    }
}
