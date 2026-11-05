#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEngine.EventSystems;

namespace GlitterPixel
{
    public sealed partial class GlitterFillObservation
    {
        [Serializable] class ZoomGuideSample
        {
            public float time,sinceEntry,gesture,zoom,read,panelWidth;public Vector2 rightHand,leftHand;public string kind;
            public bool visible,modal,mask,shown,pinched,buttonsDone,buttonUsed,resetIcon;public int level,committed;
        }
        [Serializable] class ZoomGuideShot{public string name;public ZoomGuideSample sample;}
        [Serializable] class ZoomGuideEvidence
        {
            public string scope="17.3 same-version pinch guide and zoom-button instruction; ordinary gameplay preparation and wheel/callback entry methods; Android physical touch remains item23",savePath,checkpoint,path,error;
            public bool shownBeforeZoom,pinchSucceeded,readingPaused,reloadedWithoutGuide,buttonClosedGuide,buttonUsedSaved,sourceProgressPrepared;
            public float firstVisibleAt,readBeforeSettings,readWhileSettings,readAfterSettings,readAtExit,zoomAtPinchEnd,zoomButtonTarget,zoomButtonEnd,resetEnd;
            public int countBefore,countAfter;public List<ZoomGuideSample> samples=new List<ZoomGuideSample>();public List<ZoomGuideShot> poses=new List<ZoomGuideShot>();public string[] screenshots;
        }
        ZoomGuideEvidence zoomGuide;bool zoomSampling;
        string ZoomKind=>FirstField<object>("navigationKind").ToString();
        ZoomGuideSample ZoomSample()=>new ZoomGuideSample
        {
            time=Time.unscaledTime-started,sinceEntry=Time.unscaledTime-FirstField<float>("navigationEntered"),gesture=app.referenceGuide.Elapsed,zoom=app.board.Zoom,read=FirstField<float>("navigationButtonRead"),panelWidth=app.referenceGuide.PanelSize.x,
            rightHand=app.referenceGuide.hands[0].rectTransform.anchoredPosition,leftHand=app.referenceGuide.hands[1].rectTransform.anchoredPosition,kind=ZoomKind,visible=app.referenceGuide.VisualVisible&&app.guidePanel.activeInHierarchy,modal=app.Modal,mask=app.referenceGuide.focus.gameObject.activeInHierarchy,
            shown=app.Player.zoomHintShown,pinched=app.Player.pinchZoomed,buttonsDone=app.Player.zoomButtonsShown,buttonUsed=app.Player.zoomButtonUsed,resetIcon=app.board.ShouldResetZoom,level=app.LevelIndex,committed=app.State.Count
        };
        public void BeginZoomTutorial(GlitterApp owner,bool buttonPath)
        {
            app=owner;itemId="17.3";zoomGuide=new ZoomGuideEvidence{savePath=GlitterPlayer.SavePath,path=buttonPath?"button":"reading"};Application.logMessageReceived+=ZoomGuideLog;StartCoroutine(ObserveZoomTutorial(buttonPath));
        }
        void ZoomGuideLog(string message,string stack,LogType type)
        {if(zoomGuide!=null&&string.IsNullOrEmpty(zoomGuide.error)&&(type==LogType.Exception||type==LogType.Error)&&stack.Contains("GlitterPixel")){zoomGuide.error=message;finishing=true;}}
        void IsolateGuideInput()
        {
            guideEventSystem=EventSystem.current;guideEventsEnabled=guideEventSystem.enabled;guideEventSystem.enabled=false;
            guideInput=app.board.viewport.GetComponentInParent<GlitterBoardInput>();guideInputEnabled=guideInput.enabled;guideInput.enabled=false;
            guidePaletteInputHeld=app.paletteMotion.ObservationInputHeld;app.paletteMotion.ObservationInputHeld=true;
            guideRawEnabled=app.GetComponent<GlitterGuideInput>().enabled;app.GetComponent<GlitterGuideInput>().enabled=false;guideInputCaptured=true;
        }
        IEnumerator ObserveZoomTutorial(bool buttonPath)
        {
            while(app.State==null)yield return null;app.PlayCurrent();IsolateGuideInput();StartCoroutine(Capture());
            while(app.Player.currentLevel<1)
            {
                while(!app.State.Complete)
                {
                    while(app.InputBlocked)yield return null;int group=app.State.NextGroup(-1);app.SelectGroup(group,true);
                    Vector2 center=new Vector2((app.State.Board.Width-1)*.5f,(app.State.Board.Height-1)*.5f);
                    int seed=app.State.Board.Pixels[group].Where(app.State.CanFill).OrderBy(i=>((Vector2)app.State.Board.Cell(i)-center).sqrMagnitude).First();
                    app.Tap(app.board.ScreenCenter(seed));while(app.State.Visible<app.State.Count)yield return null;
                }
                while(!app.completionPage.activeInHierarchy)yield return null;int previous=app.LevelIndex;app.NextLevel();while(app.LevelIndex==previous)yield return null;
            }
            zoomGuide.sourceProgressPrepared=app.Player.currentLevel>=1&&app.LevelIndex==1;started=Time.unscaledTime;zoomSampling=true;zoomGuide.countBefore=app.State.Count;
            if(!buttonPath)
            {
                app.SaveProgress();zoomGuide.checkpoint=Path.Combine(Path.GetDirectoryName(GlitterPlayer.SavePath),"level2-entry.json");File.Copy(GlitterPlayer.SavePath,zoomGuide.checkpoint);
                UnityEditor.SessionState.SetString("GlitterPixel17ZoomCheckpoint",zoomGuide.checkpoint);
            }
            float deadline=Time.unscaledTime+6;while(ZoomKind!="Pinch"&&Time.unscaledTime<deadline)yield return null;
            if(ZoomKind!="Pinch"){zoomGuide.error="Genuine level2 entry did not present its pinch guide.";finishing=true;yield break;}
            zoomGuide.firstVisibleAt=Time.unscaledTime-FirstField<float>("navigationEntered");zoomGuide.shownBeforeZoom=app.Player.zoomHintShown&&!app.Player.pinchZoomed;captureQueue.Enqueue("pinch-start");
            if(!buttonPath)
            {
                while(app.referenceGuide.Elapsed<.30f)yield return null;captureQueue.Enqueue("pinch-out-middle");
                while(app.referenceGuide.Elapsed<.81f)yield return null;captureQueue.Enqueue("pinch-apart");
                while(app.referenceGuide.Elapsed<.86f)yield return null;captureQueue.Enqueue("pinch-return");
                while(app.referenceGuide.Elapsed<.92f)yield return null;captureQueue.Enqueue("pinch-next-loop");yield return null;
            }
            app.board.RequestWheelZoom(1.6f);app.OnManualZoom();captureQueue.Enqueue("wheel-middle");
            deadline=Time.unscaledTime+5;while(!app.Player.pinchZoomed&&Time.unscaledTime<deadline)yield return null;
            zoomGuide.pinchSucceeded=app.Player.pinchZoomed;zoomGuide.zoomAtPinchEnd=app.board.Zoom;captureQueue.Enqueue("pinch-learned");
            deadline=Time.unscaledTime+5;while(ZoomKind!="Buttons"&&Time.unscaledTime<deadline)yield return null;
            if(ZoomKind!="Buttons"){zoomGuide.error="The zoom-button guide did not follow stable/idle zoom.";finishing=true;yield break;}
            captureQueue.Enqueue("buttons-start");yield return new WaitForSecondsRealtime(buttonPath?.25f:1.05f);
            if(buttonPath)
            {
                var rt=(RectTransform)app.zoomButton.transform;var point=RectTransformUtility.WorldToScreenPoint(null,rt.TransformPoint(rt.rect.center));var e=new PointerEventData(guideEventSystem){button=PointerEventData.InputButton.Left,position=point};
                var press=app.zoomButton.GetComponent<GlitterZoomPress>();press.OnPointerDown(e);captureQueue.Enqueue("zoom-pressed");yield return null;press.OnPointerUp(e);app.zoomButton.GetComponent<UnityEngine.UI.Button>().onClick.Invoke();
                zoomGuide.buttonClosedGuide=ZoomKind=="None"&&!app.guidePanel.activeInHierarchy;zoomGuide.buttonUsedSaved=app.Player.zoomButtonUsed;zoomGuide.zoomButtonTarget=app.board.MaxZoom;captureQueue.Enqueue("zoom-begin");
                yield return new WaitForSecondsRealtime(.15f);captureQueue.Enqueue("zoom-middle");while(app.board.Moving)yield return null;zoomGuide.zoomButtonEnd=app.board.Zoom;captureQueue.Enqueue("zoom-end");yield return null;
                app.zoomButton.GetComponent<UnityEngine.UI.Button>().onClick.Invoke();yield return new WaitForSecondsRealtime(.16f);captureQueue.Enqueue("full-picture-middle");while(app.board.Moving)yield return null;zoomGuide.resetEnd=app.board.Zoom;captureQueue.Enqueue("full-picture-end");
            }
            else
            {
                zoomGuide.readBeforeSettings=FirstField<float>("navigationButtonRead");app.OpenSettings();yield return new WaitForSecondsRealtime(.65f);
                zoomGuide.readWhileSettings=FirstField<float>("navigationButtonRead");zoomGuide.readingPaused=Mathf.Abs(zoomGuide.readWhileSettings-zoomGuide.readBeforeSettings)<.001f&&!app.referenceGuide.VisualVisible;captureQueue.Enqueue("reading-hidden-by-settings");
                app.CloseSettings();while(app.Modal)yield return null;while(!app.referenceGuide.VisualVisible)yield return null;zoomGuide.readAfterSettings=FirstField<float>("navigationButtonRead");captureQueue.Enqueue("reading-restored");
                deadline=Time.unscaledTime+5;while(!app.Player.zoomButtonsShown&&Time.unscaledTime<deadline)yield return null;zoomGuide.readAtExit=FirstField<float>("navigationButtonRead");captureQueue.Enqueue("reading-finished");
            }
            yield return null;app.LoadLevel(1);yield return new WaitForSecondsRealtime(.85f);zoomGuide.reloadedWithoutGuide=ZoomKind=="None"&&!app.guidePanel.activeInHierarchy;zoomGuide.countAfter=app.State.Count;captureQueue.Enqueue("reloaded-without-guide");yield return null;finishing=true;
        }
    }
}
#endif
