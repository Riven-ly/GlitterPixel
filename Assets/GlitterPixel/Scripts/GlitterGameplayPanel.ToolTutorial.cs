using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace GlitterPixel
{
    public sealed partial class GlitterGameplayPanel
    {
        readonly List<string> toolIntroEligible=new List<string>(),toolIntroPending=new List<string>();
        string toolIntroId="";
        bool toolIntroMounted,toolIntroTargetMode,toolIntroEntryPrepared,toolIntroVisible,toolIntroHasView;
        readonly HashSet<string> reportedToolGuides = new HashSet<string>();
        float toolIntroStable,toolIntroFade,toolIntroRevealAt;
        int toolIntroCell=-1,toolIntroEntryCell=-1;
        ToolIntroView toolIntroView;
        internal bool hardIntroActive;
        public event Action ToolTutorialVisibilityChanged;
        struct ToolIntroView{public float zoom;public Vector2 pan;public int count,width,height;}
        bool ToolRecord(string id,string key)=>Tutorials.HasToolRecord("context_"+key+"_"+id);
        void SetToolRecord(string id,string key){string token="context_"+key+"_"+id;if(!Tutorials.HasToolRecord(token))Tutorials.AddToolRecord(token);}
        bool ToolIntroPending=>toolIntroPending.Count>0||toolIntroId.Length>0;
        bool ToolIntroHasLesson
        {
            get{foreach(string id in toolIntroEligible)if(LevelIndex+1==Config.Unlock(id)&&(ToolRecord(id,"offered")||session.CountTool(id)>0))return true;return false;}
        }
        bool ToolIntroCaptureInput=>!levelStartGuidesHeld&&toolIntroId.Length>0&&applicationFocused&&!applicationPaused&&!Modal&&gameObject.activeInHierarchy&&!Completing&&!FirstTutorialShowing&&navigationKind==NavigationKind.None;
        public bool TutorialCapturesPointer=>ForcedDoubleGuide&&!Modal&&!applicationPaused&&applicationFocused||ToolIntroCaptureInput;
        bool ToolIntroBlocked=>!applicationFocused||applicationPaused||!gameObject.activeInHierarchy||State.Complete||Completing||Modal||FirstTutorialShowing||navigationKind!=NavigationKind.None||hardIntroActive||skinSwitching||board.Moving||board.Rebounding||navigationInput.GestureDragged||NavigationPointerHeld||Mathf.Abs(board.Zoom-board.TargetZoom)>.001f||pendingAutoGroup>=0||Flights.Count>0||Threads.Count>0||shimmerFill.PendingCount>0||feedbacks>0||board.HasGroupFeedback||board.HasFillAnimation||presenting||bombWaves.Count>0||Armed.Length>0&&Armed!=toolIntroId||paletteMotion.TutorialTransitionActive||judgmentFeedback.Playing||progressView.Processing||receiptPresentation;
        Button ToolIntroButton=>toolButtons[Array.IndexOf(toolIds,toolIntroId)];
        void ClearToolTutorial()
        {
            bool wasVisible=toolIntroVisible;
            toolIntroEligible.Clear();toolIntroPending.Clear();toolIntroId="";toolIntroMounted=toolIntroTargetMode=toolIntroEntryPrepared=toolIntroVisible=toolIntroHasView=false;
            reportedToolGuides.Clear();
            toolIntroStable=toolIntroFade=0;toolIntroCell=toolIntroEntryCell=-1;referenceGuide.opacity.alpha=1;hardIntroActive=false;ResetToolGuideInput();
            if(wasVisible)ToolTutorialVisibilityChanged?.Invoke();
        }
        void SetupToolTutorial(bool gameplay)
        {
            if(!gameplay||Tutorials.Read(GlitterTutorialFlag.NavigationSuppressedOnUpgrade)||State.Complete||toolAccessLevel!=LevelIndex+1)return;
            bool fresh=!hadSavedAttempt&&State.Count==0;
            foreach(string id in toolIds)if(LevelIndex+1==Config.Unlock(id)&&!ToolRecord(id,"learned")&&(fresh||ToolRecord(id,"offered")))
            {toolIntroEligible.Add(id);toolIntroPending.Add(id);}
        }
        void PrepareInitialToolTutorialView()
        {
            foreach(string id in toolIntroEligible)
            {
                if(id=="hint"||session.CountTool(id)<=0)continue;toolIntroId=id;MountToolTutorial(false);PrepareToolTutorialView();toolIntroId="";return;
            }
        }
        bool ToolTutorialDefersColor
        {get{foreach(string id in toolIntroEligible)if(id!="hint"&&session.CountTool(id)>0)return true;return false;}}
        void TickToolTutorial(float delta)
        {
            if(levelStartGuidesHeld)return;
            if(Completing){toolIntroPending.Clear();DismissToolTutorial();return;}
            if(toolIntroId.Length>0&&(LevelIndex+1!=Config.Unlock(toolIntroId)||toolAccessLevel<Config.Unlock(toolIntroId)||session.CountTool(toolIntroId)<=0))DismissToolTutorial();
            if(toolIntroId.Length>0&&Armed.Length>0&&Armed!=toolIntroId)CancelTool();
            if(toolIntroTargetMode&&Armed!=toolIntroId&&!presenting){toolIntroTargetMode=false;MountToolTutorial();}
            if(toolIntroId.Length==0&&toolIntroPending.Count==0)return;
            if(ToolIntroBlocked)
            {
                bool heldTap=!navigationInput.GestureDragged&&(navigationInput.PointerActive||navigationHeldMouse||navigationTouches.Count==1);
                if(!heldTap||!ToolIntroViewMatches())toolIntroHasView=false;toolIntroStable=0;SetToolTutorialVisible(false);return;
            }
            toolIntroStable+=delta;float delay=toolIntroEntryPrepared&&!toolIntroTargetMode?.2f:.6f;if(toolIntroStable<delay)return;
            if(toolIntroId.Length==0)
            {
                while(toolIntroPending.Count>0)
                {
                    string id=toolIntroPending[0];toolIntroPending.RemoveAt(0);
                    if(LevelIndex+1!=Config.Unlock(id)||session.CountTool(id)<=0)continue;var entry=toolButtons[Array.IndexOf(toolIds,id)];
                    if(!entry.gameObject.activeInHierarchy||!entry.IsInteractable())continue;
                    SetToolRecord(id,"offered");session.Save();toolIntroId=id;toolIntroTargetMode=Armed==id;MountToolTutorial(false);break;
                }
            }
            if(!toolIntroMounted||toolIntroId.Length==0)return;
            if(!ToolIntroButton.gameObject.activeInHierarchy||!ToolIntroButton.IsInteractable()){SetToolTutorialVisible(false);return;}
            PrepareToolTutorialView();
            if(toolIntroTargetMode&&!ToolIntroViewMatches())
            {
                if(!ToolTutorialTargetVisible(toolIntroCell))toolIntroCell=FindToolTutorialTarget();toolIntroView=CurrentToolIntroView();toolIntroHasView=true;
            }
            SetToolTutorialVisible(true);toolIntroFade=Mathf.Min(.2f,Time.unscaledTime-toolIntroRevealAt);referenceGuide.opacity.alpha=toolIntroFade/.2f;UpdateToolTutorialGeometry();
        }
        void PrepareToolTutorialView()
        {
            if(toolIntroId=="hint"||toolIntroId.Length==0||toolIntroTargetMode||toolIntroEntryPrepared)return;
            toolIntroEntryPrepared=true;float zoom=Mathf.Min(board.MaxZoom,1.8f);if(zoom<=board.Zoom+.001f)return;
            toolIntroEntryCell=FindToolTutorialTarget();if(toolIntroEntryCell<0)return;var b=State.Board;var p=b.Cell(toolIntroEntryCell);
            board.Zoom=zoom;board.Pan=board.ClampPan(new Vector2(p.x+.5f-b.Width*.5f,p.y+.5f-b.Height*.5f),zoom);board.SetTutorialView();
        }
        void MountToolTutorial(bool showNow=true)
        {
            SetToolTutorialVisible(false);ResetToolGuideInput();toolIntroMounted=true;toolIntroCell=-1;
            string message=toolIntroTargetMode?(toolIntroId=="bomb"?"Use a bomb to complete a large section of coloring.":"Tap a number to complete the color fill for the entire set."):
                toolIntroId=="hint"?"Tap to find your next spot to color.":toolIntroId=="bomb"?"Tap to try a Color Bomb!":"Tap to try a Magic Wand!";
            referenceGuide.Present(GlitterReferenceGuide.Gesture.Tap,message,Vector2.zero,Vector2.zero);referenceGuide.Compact(message,900,156);referenceGuide.SetHandArt(.8f);referenceGuide.ColorSelection=!toolIntroTargetMode;
            if(toolIntroTargetMode&&ToolTutorialTargetVisible(toolIntroEntryCell))toolIntroCell=toolIntroEntryCell;if(toolIntroTargetMode)toolIntroEntryCell=-1;
            toolIntroHasView=false;SetToolTutorialVisible(showNow&&!toolIntroTargetMode);
        }
        void SetToolTutorialVisible(bool visible)
        {
            if(!toolIntroMounted)return;
            bool changed=toolIntroVisible!=visible;
            if(visible&&!toolIntroVisible){toolIntroFade=0;toolIntroRevealAt=Time.unscaledTime;referenceGuide.opacity.alpha=0;ResetIdleHint();}
            toolIntroVisible=visible;referenceGuide.SetVisualVisible(visible);
            if(visible)SetLocalActive(guidePanel,true);
            if (changed && visible && reportedToolGuides.Add(toolIntroId))
            {
                switch (toolIntroId)
                {
                    case "hint":
                        OtherSdkManager.Instance.CustomEvent("game_guide1");
                        break;
                    case "bomb":
                        OtherSdkManager.Instance.CustomEvent("game_guide2");
                        break;
                    case "magic":
                        OtherSdkManager.Instance.CustomEvent("game_guide3");
                        break;
                }
            }
            if(changed)ToolTutorialVisibilityChanged?.Invoke();
        }
        void DismissToolTutorial()
        {
            bool mounted=toolIntroMounted;SetToolTutorialVisible(false);toolIntroMounted=false;toolIntroId="";toolIntroTargetMode=toolIntroHasView=false;toolIntroStable=0;ResetToolGuideInput();
            referenceGuide.opacity.alpha=1;if(mounted&&navigationKind==NavigationKind.None&&tutorialPhase==0)SetLocalActive(guidePanel,false);
        }
        void ToolTutorialToolsChanged()
        {if(toolIntroId.Length>0&&!toolIntroTargetMode&&Armed==toolIntroId){toolIntroTargetMode=true;MountToolTutorial();}}
        void LearnToolTutorial(string id)
        {
            if(!toolIntroEligible.Contains(id))return;SetToolRecord(id,"learned");SetToolRecord(id,"offered");session.Save();toolIntroPending.Remove(id);if(toolIntroId==id)DismissToolTutorial();
            if(id!="hint"&&session.AutoSwitch&&Selected<0&&pendingAutoGroup<0&&!Completing){int group=State.NextGroup(-1);if(group>=0)SelectGroup(group,false);}
        }
        void ToolTutorialFocusChanged(bool focused)
        {if(!focused){toolIntroStable=0;ResetToolGuideInput();SetToolTutorialVisible(false);}}
        ToolIntroView CurrentToolIntroView()=>new ToolIntroView{zoom=board.Zoom,pan=board.Pan,count=State.Count,width=Screen.width,height=Screen.height};
        static bool ToolFloatNear(float a,float b)=>a==b||Mathf.Abs(a-b)<Mathf.Max(.00001f,.00001f*Mathf.Abs(a));
        bool ToolIntroViewMatches()=>toolIntroHasView&&ToolFloatNear(toolIntroView.zoom,board.Zoom)&&ToolFloatNear(toolIntroView.pan.x,board.Pan.x)&&ToolFloatNear(toolIntroView.pan.y,board.Pan.y)&&toolIntroView.count==State.Count&&toolIntroView.width==Screen.width&&toolIntroView.height==Screen.height;
        Rect ToolTutorialTargetArea()
        {
            float u=CanvasScale;float top=Screen.height-TutorialNoticeCenter().y+referenceGuide.PanelSize.y*referenceGuide.Factor*u*.5f+42*u;
            float bottom=Screen.height-ScreenRect(toolButtons[0].transform).yMax-60*u;return new Rect(36*u,Screen.height-bottom,Mathf.Max(1,Screen.width-72*u),Mathf.Max(0,bottom-top));
        }
        bool ToolTutorialTargetVisible(int cell)
        {if(!toolIntroMounted||!State.CanFill(cell))return false;Vector2 center=board.ScreenCenter(cell);return ToolTutorialTargetArea().Contains(center)&&!TutorialOverUI(center);}
        int FindToolTutorialTarget()
        {
            Rect area=ToolTutorialTargetArea();
            if(toolIntroId!="hint")
            {
                var colored=new HashSet<int>();for(int g=0;g<State.Board.GroupColors.Length;g++)
                {Color c=((Color)State.Board.GroupColors[g]).linear;float luminance=c.r*.2126f+c.g*.7152f+c.b*.0722f;if(1.05f/(luminance+.05f)>=1.5f)colored.Add(g);}
                float cellSize=board.CellSize*CanvasScale;Vector2 first=board.ScreenCenter(0)+new Vector2(-cellSize*.5f,cellSize*.5f),last=board.ScreenCenter(State.Board.Width*State.Board.Height-1)+new Vector2(cellSize*.5f,-cellSize*.5f);
                Rect art=Intersection(area,new Rect(first.x,last.y,last.x-first.x,first.y-last.y));
                if(art.width>0&&art.height>0)foreach(float fraction in new[]{.5f,.75f,1f})
                {Vector2 size=art.size*fraction;int cell=GlitterTutorialTarget.Find(board,CanvasScale,Selected,new Rect(art.center-size*.5f,size),art.center,TutorialOverUI,-1,colored.Contains);if(cell>=0)return cell;}
                return GlitterTutorialTarget.Find(board,CanvasScale,Selected,area,area.center,TutorialOverUI);
            }
            int best=-1;float distance=float.PositiveInfinity;
            for(int y=0;y<11;y++)for(int x=0;x<11;x++)
            {
                Vector2 screen=new Vector2(area.xMin+area.width*(x+.5f)/11,area.yMax-area.height*(y+.5f)/11);var p=board.ScreenCell(screen);int cell=State.Board.Index(p.x,p.y);
                if(!State.CanFill(cell))continue;Vector2 center=board.ScreenCenter(cell);if(!area.Contains(center)||TutorialOverUI(center))continue;float d=(center-area.center).sqrMagnitude;if(d<distance){best=cell;distance=d;}
            }
            return best;
        }
        Rect ToolTutorialClickRect()
        {float width=Mathf.Max(108*CanvasScale,board.CellSize*CanvasScale);Vector2 center=board.ScreenCenter(toolIntroCell);return Intersection(new Rect(center-Vector2.one*width*.5f,Vector2.one*width),ToolTutorialTargetArea());}
        bool ToolTutorialContains(Vector2 point)
        {
            if(toolIntroCell<0)return false;Rect rect=ToolTutorialClickRect();if(!rect.Contains(point))return false;float radius=Mathf.Min(rect.width,rect.height)*.16f;
            Vector2 nearest=new Vector2(Mathf.Clamp(point.x,rect.xMin+radius,rect.xMax-radius),Mathf.Clamp(point.y,rect.yMin+radius,rect.yMax-radius));return (point-nearest).sqrMagnitude<=radius*radius;
        }
        int ResolveToolTutorialTarget(string id,Vector2 screen,int raw)
        {
            if(toolIntroId!=id||id=="hint")return raw;
            if(!toolIntroTargetMode||!applicationFocused||applicationPaused||Modal||!toolIntroMounted||!ToolIntroViewMatches()||navigationInput.GestureDragged||board.Rebounding||Mathf.Abs(board.Zoom-board.TargetZoom)>.001f||TutorialOverUI(screen))return -1;
            if(!ToolTutorialTargetVisible(toolIntroCell)||!ToolTutorialContains(screen))return -1;return toolIntroCell;
        }
        void UpdateToolTutorialGeometry()
        {
            if(!toolIntroMounted||!toolIntroVisible||!referenceGuide.VisualVisible||toolIntroId.Length==0)return;
            if(toolIntroTargetMode)
            {
                bool valid=toolIntroCell>=0;Vector2 target=valid?board.ScreenCenter(toolIntroCell):Vector2.zero;referenceGuide.SetGeometry(target,TutorialNoticeCenter());referenceGuide.SetHandsVisible(valid);
                if(valid){float edge=(board.CellSize*.5f+18)*CanvasScale;referenceGuide.SetHandOffset(new Vector2(target.x<Screen.width*.75f?edge:-edge,-edge));referenceGuide.HighlightScreen(ToolTutorialClickRect());}
                else referenceGuide.focus.gameObject.SetActive(false);
            }
            else
            {
                Rect rect=ScreenRect(ToolIntroButton.transform);float height=referenceGuide.PanelSize.y*referenceGuide.Factor*CanvasScale;Vector2 center=new Vector2(Screen.width*.5f,rect.yMax+36*CanvasScale+height*.5f);
                referenceGuide.SetGeometry(rect.center,center);referenceGuide.HighlightScreen(Grow(rect,4.5f*CanvasScale));
            }
        }
    }
}
