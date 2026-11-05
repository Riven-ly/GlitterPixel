#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using UnityEngine;
using UnityEngine.EventSystems;

namespace GlitterPixel
{
    public sealed partial class GlitterFillObservation
    {
        [Serializable] class ToolGuideSample
        {
            public float time,alpha,gesture,zoom,stable,toolAge;public string current,armed,presenting;public int selected,target,inventory,committed,visible;
            public bool targetMode,guide,activeGroup,viewMatches,offered,learned,modal;public Vector2 pan;
        }
        [Serializable] class ToolGuideShot{public string name;public ToolGuideSample sample;}
        [Serializable] class ToolGuideEvidence
        {
            public string scope="17.4 original unlock-level Editor entry using progress_number=max(main,selected); copied genuine profile, no stock/config/main-progress/lesson flags assigned. Callback/router observations, not Android physical touch",id,savePath,error;
            public int mainBefore,mainAfter,index,initialSelected,inventoryBefore,inventoryAfterCancel,inventoryAfterHit,countBefore,countAfter,chosenTarget,rawClick,actualToolCell;
            public float initialZoom;public bool eligible,entryPasses,paletteBlocked,wrongTargetBlocked,dragCancelled,multiPointerCancelled,pauseCancelledWithoutLearning,offeredResumesWithSavedAttempt,learnedAfterHit,learnedDidNotReoffer,focusHidAndRestored,targetRemapped,unexpectedUnlockPopup;
            public List<ToolGuideSample> samples=new List<ToolGuideSample>();public List<ToolGuideShot> poses=new List<ToolGuideShot>();public string[] screenshots;
        }
        ToolGuideEvidence toolGuide;bool toolSampling;
        string ToolId=>FirstField<string>("toolIntroId");
        bool ToolIsVisible=>FirstField<bool>("toolIntroVisible")&&app.referenceGuide.VisualVisible;
        bool ToolIsTarget=>FirstField<bool>("toolIntroTargetMode");
        bool ToolLearned=>app.Player.toolTutorials.Contains("context_learned_"+toolGuide.id);
        bool ToolOffered=>app.Player.toolTutorials.Contains("context_offered_"+toolGuide.id);
        ToolGuideSample ToolSample()=>new ToolGuideSample
        {
            time=Time.unscaledTime-started,alpha=app.referenceGuide.opacity.alpha,gesture=app.referenceGuide.Elapsed,zoom=app.board.Zoom,stable=FirstField<float>("toolIntroStable"),toolAge=app.ToolAge,current=ToolId,armed=app.Armed,presenting=app.PresentingTool,
            selected=app.Selected,target=FirstField<int>("toolIntroCell"),inventory=app.Player.Count(toolGuide.id),committed=app.State.Count,visible=app.State.Visible,targetMode=ToolIsTarget,guide=ToolIsVisible,activeGroup=app.ToolTutorialActive,
            viewMatches=(bool)typeof(GlitterApp).GetMethod("ToolIntroViewMatches",BindingFlags.NonPublic|BindingFlags.Instance).Invoke(app,null),offered=ToolOffered,learned=ToolLearned,modal=app.Modal,pan=app.board.Pan
        };
        void ToolInvoke(string method,params object[] args)=>typeof(GlitterApp).GetMethod(method,BindingFlags.NonPublic|BindingFlags.Instance).Invoke(app,args);
        void ToolPress(Vector2 point,int id=-1,bool touch=false)=>ToolInvoke("ToolGuideTargetPress",point,id,touch);
        void ToolMove(Vector2 point)=>ToolInvoke("ToolGuideTargetMove",point);
        void ToolRelease(Vector2 point,int id=-1,bool cancelled=false)=>ToolInvoke("ToolGuideTargetRelease",point,id,cancelled);
        public void BeginToolTutorial(GlitterApp owner,string id)
        {app=owner;toolGuide=new ToolGuideEvidence{id=id,savePath=GlitterPlayer.SavePath};itemId="17.4";Application.logMessageReceived+=ToolGuideLog;StartCoroutine(ObserveToolTutorial());}
        void ToolGuideLog(string message,string stack,LogType type)
        {if(toolGuide!=null&&string.IsNullOrEmpty(toolGuide.error)&&(type==LogType.Error||type==LogType.Exception)&&stack.Contains("GlitterPixel")){toolGuide.error=message;finishing=true;}}
        bool RayHits(Vector2 point,GameObject target)
        {var e=new PointerEventData(guideEventSystem){position=point};var hits=new List<RaycastResult>();guideEventSystem.RaycastAll(e,hits);return hits.Count>0&&hits[0].gameObject==target;}
        Vector2 CenterScreen(Transform target){var r=(RectTransform)target;return RectTransformUtility.WorldToScreenPoint(null,r.TransformPoint(r.rect.center));}
        IEnumerator WaitTool(bool target)
        {
            float until=Time.unscaledTime+5;
            while(Time.unscaledTime<until&&(ToolId!=toolGuide.id||ToolIsTarget!=target||!ToolIsVisible||target&&!ToolSample().viewMatches))yield return null;
            if(ToolId!=toolGuide.id||ToolIsTarget!=target||!ToolIsVisible){toolGuide.error="The original "+toolGuide.id+" lesson did not reach "+(target?"target":"entry")+" mode.";finishing=true;}
        }
        IEnumerator ObserveToolTutorial()
        {
            while(app.State==null)yield return null;toolGuide.mainBefore=app.Player.currentLevel;toolGuide.index=app.Config.Unlock(toolGuide.id)-1;app.LoadLevel(toolGuide.index);IsolateGuideInput();started=Time.unscaledTime;toolSampling=true;StartCoroutine(Capture());
            toolGuide.initialSelected=app.Selected;toolGuide.initialZoom=app.board.Zoom;toolGuide.inventoryBefore=app.Player.Count(toolGuide.id);toolGuide.countBefore=app.State.Count;toolGuide.eligible=FirstField<List<string>>("toolIntroEligible").Contains(toolGuide.id);
            yield return WaitTool(false);if(finishing)yield break;toolGuide.unexpectedUnlockPopup=app.unlockPanel.activeSelf;captureQueue.Enqueue("entry-start");
            yield return new WaitForSecondsRealtime(.09f);captureQueue.Enqueue("entry-fade-middle");
            while(app.referenceGuide.Elapsed%1.25f<.25f||app.referenceGuide.Elapsed%1.25f>.31f)yield return null;captureQueue.Enqueue("entry-contact");yield return null;
            int button=Array.IndexOf(new[]{"hint","bomb","magic"},toolGuide.id);Vector2 entry=CenterScreen(app.toolButtons[button].transform);
            toolGuide.entryPasses=!app.GuideBlocksPoint(entry);toolGuide.paletteBlocked=app.GuideBlocksPoint(app.PaletteSource(app.State.NextGroup(-1)))&&app.TutorialCapturesPointer;
            app.toolButtons[button].onClick.Invoke();
            if(toolGuide.id!="hint")
            {
                yield return WaitTool(true);if(finishing)yield break;captureQueue.Enqueue("target-start");yield return new WaitForSecondsRealtime(.16f);captureQueue.Enqueue("target-middle");yield return null;
                if(toolGuide.id=="bomb")
                {
                    int before=app.State.Count;ToolPress(Vector2.zero);ToolRelease(Vector2.zero);toolGuide.wrongTargetBlocked=app.State.Count==before&&app.Player.Count(toolGuide.id)==toolGuide.inventoryBefore&&app.PresentingTool.Length==0;
                    Vector2 point=app.board.ScreenCenter(FirstField<int>("toolIntroCell"));Vector2 pan=app.board.Pan;ToolPress(point);yield return null;ToolMove(point+Vector2.right*13);yield return null;ToolRelease(point+Vector2.right*13);
                    toolGuide.dragCancelled=app.State.Count==before&&app.Player.Count(toolGuide.id)==toolGuide.inventoryBefore&&app.PresentingTool.Length==0&&app.board.Pan==pan;
                    yield return WaitTool(true);if(finishing)yield break;point=app.board.ScreenCenter(FirstField<int>("toolIntroCell"));ToolPress(point,17,true);yield return null;ToolPress(point,18,true);ToolRelease(point,18);ToolRelease(point,17);
                    toolGuide.multiPointerCancelled=app.State.Count==before&&app.Player.Count(toolGuide.id)==toolGuide.inventoryBefore&&app.PresentingTool.Length==0;yield return WaitTool(true);if(finishing)yield break;
                }
                else
                {
                    app.gameObject.SendMessage("OnApplicationFocus",false,SendMessageOptions.RequireReceiver);yield return null;bool hidden=!ToolIsVisible;
                    app.gameObject.SendMessage("OnApplicationFocus",true,SendMessageOptions.RequireReceiver);yield return WaitTool(true);if(finishing)yield break;toolGuide.focusHidAndRestored=hidden&&ToolIsTarget&&app.Armed=="magic";captureQueue.Enqueue("focus-restored");
                }
                Vector2 first=app.board.ScreenCenter(FirstField<int>("toolIntroCell"));ToolPress(first);ToolRelease(first);
            }
            captureQueue.Enqueue("before-cancel");yield return new WaitForSecondsRealtime(toolGuide.id=="magic"?.42f:.12f);
            app.gameObject.SendMessage("OnApplicationPause",true,SendMessageOptions.RequireReceiver);toolGuide.inventoryAfterCancel=app.Player.Count(toolGuide.id);
            toolGuide.pauseCancelledWithoutLearning=!ToolLearned&&app.Player.Count(toolGuide.id)==toolGuide.inventoryBefore&&app.State.Count==toolGuide.countBefore;captureQueue.Enqueue("paused-no-learning");yield return new WaitForSecondsRealtime(.07f);app.gameObject.SendMessage("OnApplicationPause",false,SendMessageOptions.RequireReceiver);
            yield return WaitTool(false);if(finishing)yield break;captureQueue.Enqueue("resumed-entry");yield return null;
            app.LoadLevel(toolGuide.index);yield return WaitTool(false);if(finishing)yield break;toolGuide.offeredResumesWithSavedAttempt=FirstField<bool>("hadSavedAttempt")&&toolGuide.eligible&&ToolOffered&&!ToolLearned;captureQueue.Enqueue("offered-reload-entry");yield return null;
            app.toolButtons[button].onClick.Invoke();
            if(toolGuide.id!="hint")
            {
                yield return WaitTool(true);if(finishing)yield break;toolGuide.chosenTarget=FirstField<int>("toolIntroCell");var rect=(Rect)typeof(GlitterApp).GetMethod("ToolTutorialClickRect",BindingFlags.NonPublic|BindingFlags.Instance).Invoke(app,null);
                Vector2 point=rect.center+Vector2.right*rect.width*.3f;var raw=app.board.ScreenCell(point);toolGuide.rawClick=app.State.Board.Index(raw.x,raw.y);ToolPress(point);ToolRelease(point);toolGuide.actualToolCell=app.ToolCell;toolGuide.targetRemapped=toolGuide.actualToolCell==toolGuide.chosenTarget;
            }
            captureQueue.Enqueue("successful-use-start");float until=Time.unscaledTime+4;while(!ToolLearned&&Time.unscaledTime<until)yield return null;toolGuide.learnedAfterHit=ToolLearned;toolGuide.inventoryAfterHit=app.Player.Count(toolGuide.id);toolGuide.countAfter=app.State.Count;captureQueue.Enqueue("learned-at-success");
            while(app.State.Visible<app.State.Count)yield return null;yield return new WaitForSecondsRealtime(.35f);captureQueue.Enqueue("after-success");yield return null;
            app.LoadLevel(toolGuide.index);yield return new WaitForSecondsRealtime(.85f);toolGuide.learnedDidNotReoffer=ToolLearned&&!FirstField<List<string>>("toolIntroEligible").Contains(toolGuide.id)&&ToolId.Length==0;toolGuide.mainAfter=app.Player.currentLevel;captureQueue.Enqueue("learned-reload");yield return null;finishing=true;
        }
    }
}
#endif
