using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace GlitterPixel
{
    public sealed partial class GlitterGameplayPanel
    {
        [System.NonSerialized] public GlitterReferenceGuide referenceGuide;
        public CanvasGroup zoomButtonOpacity;
        bool firstNextPending;
        bool FirstTutorialShowing=>tutorialPhase>0||firstNextPending;
        bool IsTulipOpening => LevelIndex == 0 && session.CurrentLevel?.artwork_id == "symbol_spring_tulip";
        bool CanToggleZoom=>!levelStartGuidesHeld&&State!=null&&gameObject.activeInHierarchy&&!Completing&&!board.IsHintMove&&tutorialPhase==0&&!Modal&&!board.ButtonZoomActive;

        void ResetFirstTutorial()
        {tutorialPhase=0;guideTarget=-1;firstNextPending=false;}
        void BeginTutorial()
        {
            tutorialPhase=1;guideGroup=State.NextGroup(-1);Selected=board.Selected=-1;board.MarkDirty();RefreshChrome();
            ShowGuide("Select a "+(session.Skin=="yarn"?"Yarn":session.Skin=="gem"?"Gem":"Color")+" to start coloring.",-1);
        }
        int TutorialTarget(int group)
        {
            // board_controller.gd:2235. Components use board data, and ties use exact doubled-center distance then y/x.
            var b=State.Board;var candidates=new HashSet<int>(b.Pixels[group]);var seen=new HashSet<int>();
            int best=-1,bestSize=-1,bestDistance=int.MaxValue;
            foreach(int seed in b.Pixels[group])
            {
                if(!seen.Add(seed))continue;var queue=new List<int>{seed};int chosen=seed,distance=int.MaxValue;
                for(int head=0;head<queue.Count;head++)
                {
                    int cell=queue[head];var p=b.Cell(cell);int dx=2*p.x-(b.Width-1),dy=2*p.y-(b.Height-1),squared=dx*dx+dy*dy;
                    if(squared<distance||squared==distance&&cell<chosen){chosen=cell;distance=squared;}
                    for(int y=-1;y<=1;y++)for(int x=-1;x<=1;x++)
                    {if(x==0&&y==0)continue;int next=b.Index(p.x+x,p.y+y);if(candidates.Contains(next)&&seen.Add(next))queue.Add(next);}
                }
                if(queue.Count>bestSize||queue.Count==bestSize&&(distance<bestDistance||distance==bestDistance&&chosen<best))
                {best=chosen;bestSize=queue.Count;bestDistance=distance;}
            }
            return best;
        }
        void BeginTutorialFocus(int group)
        {
            tutorialPhase=2;SetLocalActive(guidePanel,false);guideTarget=TutorialTarget(group);board.HintTarget=guideTarget;
            if (IsTulipOpening)
            {
                RevealTutorialTarget();
                return;
            }
            int target=guideTarget,token=++hintGeneration,page=generation;var b=State.Board;var p=b.Cell(target);
            const float minimumGuideCellSize=54f;
            float zoom=Mathf.Min(board.MaxZoom,Mathf.Max(1.8f,minimumGuideCellSize/Mathf.Max(.001f,board.BaseCell)));
            Vector2 pan=board.ClampPan(new Vector2(p.x+.5f-b.Width*.5f,p.y+.5f-b.Height*.5f),zoom);
            Vector2 delta=(pan-board.Pan)*board.BaseCell*zoom;bool already=Mathf.Abs(zoom-board.Zoom)<=.001f&&Mathf.Abs(delta.x)<=1.5f&&Mathf.Abs(delta.y)<=1.5f;
            float duration=already?.12f:b.Width*b.Height>20000?.3f:.5f;if(already)pan.y+=16f/(board.BaseCell*zoom);
            board.MoveTo(zoom,pan,duration,true,()=>
            {
                if(token!=hintGeneration||page!=generation||tutorialPhase!=2)return;
                RevealTutorialTarget();
            },linear:already,renderInterval:b.Width*b.Height>20000?.032f:0);
        }
        void RevealTutorialTarget()
        {
            tutorialPhase=3;
            board.StartHintPulse(guideTarget, new Color32(204, 32, 109, 255));
            ShowGuide("Tap any highlighted area to fill that region.",guideTarget);
        }
        void InterruptTutorialFocus()
        {
            // The native awaiting caller advances to TARGET_CELL even when its free focus was cancelled.
            if(tutorialPhase==2)RevealTutorialTarget();
        }
        void CompleteFirstTutorial()
        {
            Tutorials.Mark(GlitterTutorialFlag.TutorialDone,true);session.Save();tutorialPhase=0;board.ClearHint();
            firstNextPending=session.AutoSwitch&&!State.Complete;SetLocalActive(guidePanel,false);RefreshChrome();
        }
        void OnTutorialAutoColor()
        {
            if(!firstNextPending)return;firstNextPending=false;SetLocalActive(guidePanel,false);RefreshChrome();NavigationAutoColorSelected();
        }
        void DismissFirstNext()
        {
            if(tutorialPhase>0)return;firstNextPending=false;RefreshChrome();
        }
        void ShowGuide(string text,int cell)
        {
            if(levelStartGuidesHeld)return;
            guideTarget=cell;SetLocalActive(guidePanel,true);referenceGuide.Present(GlitterReferenceGuide.Gesture.Tap,text,Vector2.zero,Vector2.zero);
            if(tutorialPhase==1)referenceGuide.ColorSelection=true;
            else{referenceGuide.SetHandArt(.8f);if(tutorialPhase==3)referenceGuide.Compact(text,1000,160);}
            UpdateGuide();
        }
        void UpdateGuide()
        {
            bool zoomAvailable=CanToggleZoom;
            zoomClick.interactable=zoomAvailable;
            zoomButtonOpacity.alpha=zoomAvailable||board.ButtonZoomActive?1:.45f;
            if(levelStartGuidesHeld)return;
            if(navigationKind!=NavigationKind.None){UpdateNavigationGeometry();return;}
            if(toolIntroMounted){UpdateToolTutorialGeometry();return;}
            if(!guidePanel.activeSelf||State==null)return;
            Vector2 target=guideTarget>=0?board.ScreenCenter(guideTarget):PaletteSource(guideGroup);Vector2 center;
            if(tutorialPhase==1)
            {
                referenceGuide.SetHandOffset(Vector2.zero);center=TutorialPalettePanelCenter(target);
            }
            else
            {
                float edge=(board.CellSize*.5f+18)*CanvasScale;float direction=target.x<Screen.width*.75f?1:-1;
                referenceGuide.SetHandOffset(new Vector2(direction*edge,-edge));center=TutorialNoticeCenter();
            }
            referenceGuide.SetGeometry(target,center);
        }
        Vector2 TutorialPalettePanelCenter(Vector2 target)
        {
            float u=CanvasScale,factor=referenceGuide.Factor*u,height=referenceGuide.PanelSize.y*factor;
            float targetY=Screen.height-target.y;
            float topY=Screen.height-TutorialNoticeTop(),bottomY=Screen.height-TutorialBottomControlsTop()-18*u;
            float above=targetY-190*factor-18*u-height*.5f+60*u;
            float below=targetY+190*factor+18*u+height*.5f;
            float y=above-height*.5f<topY?below:above;y=Mathf.Clamp(y,topY+height*.5f,Mathf.Max(topY+height*.5f,bottomY-height*.5f));
            return new Vector2(Screen.width*.5f,Screen.height-y);
        }
        Vector2 TutorialNoticeCenter()
        {
            return new Vector2(Screen.width*.5f,TutorialNoticeTop()-referenceGuide.PanelSize.y*referenceGuide.Factor*CanvasScale*.5f);
        }
        float TutorialNoticeTop()
        {
            float headerBottom=ScreenRect(progressView.transform).yMin;
            if(settingsEntry.activeInHierarchy)headerBottom=Mathf.Min(headerBottom,ScreenRect(settingsEntry.transform).yMin);
            return Mathf.Min(headerBottom,ScreenRect(board.viewport).yMax)-18*CanvasScale;
        }
        float TutorialBottomControlsTop()
        {
            float top=ScreenRect(paletteScroll.transform).yMax;
            if(zoomButton.activeInHierarchy)top=Mathf.Max(top,ScreenRect(zoomButton.transform).yMax);
            if(galleryEntry&&galleryEntry.gameObject.activeInHierarchy)top=Mathf.Max(top,ScreenRect(galleryEntry).yMax);
            if(skinButton.activeInHierarchy)top=Mathf.Max(top,ScreenRect(skinButton.transform).yMax);
            if(cycleButton.activeInHierarchy)top=Mathf.Max(top,ScreenRect(cycleButton.transform).yMax);
            foreach(var button in toolButtons)
                if(button.gameObject.activeInHierarchy)top=Mathf.Max(top,ScreenRect(button.transform).yMax);
            return top;
        }
        static Rect ScreenRect(Transform transform)
        {
            var rect=((RectTransform)transform).rect;
            Vector2 low=GlitterUICoordinates.WorldToScreenPoint(transform,transform.TransformPoint(rect.min));
            Vector2 high=GlitterUICoordinates.WorldToScreenPoint(transform,transform.TransformPoint(rect.max));
            return new Rect(low,high-low);
        }
    }
}
