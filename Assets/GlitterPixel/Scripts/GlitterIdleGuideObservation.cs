#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using UnityEngine;

namespace GlitterPixel
{
    public sealed partial class GlitterFillObservation
    {
        [Serializable] class IdleGuideSample
        {
            public float time,idle,gesture,zoom;public bool shown,panel,focus,primary,modal,blocked;public string navigation,tool;public Vector2 rightHand,leftHand;
        }
        [Serializable] class IdleGuideShot{public string name;public IdleGuideSample sample;}
        [Serializable] class IdleGuideEvidence
        {
            public string scope="17.6 original10-second idle hint at untouched normal level4; actual elapsed time and source input/lifecycle callbacks, no counter/config assignment; physical Android mapping remains23",savePath,error;
            public float delay,scaleLimit,heldAt,heldIdle,firstWait,secondWait;public int mainBefore,mainAfter,countBefore,countAfter;
            public bool independentLayer,noEarlyShow,heldBlocked,inputHid,keyboardReset,touchHeldBlocked,pauseReset,focusReset,modalBlocked,resumed,zoomLimitBlocked,toolBlocked,noPanel;
            public List<IdleGuideSample> samples=new List<IdleGuideSample>();public List<IdleGuideShot> poses=new List<IdleGuideShot>();public string[] screenshots;
        }
        IdleGuideEvidence idleGuide;bool idleSampling,idleLastVisible;float idleLastSample=-1;
        IdleGuideSample IdleSample()=>new IdleGuideSample
        {
            time=Time.unscaledTime-started,idle=FirstField<float>("idleSeconds"),gesture=app.idleZoomGuide.Elapsed,zoom=app.board.Zoom,shown=app.idleZoomGuide.VisualVisible,panel=app.idleZoomGuide.panel.gameObject.activeInHierarchy,focus=app.idleZoomGuide.focus.gameObject.activeInHierarchy,
            primary=app.referenceGuide.VisualVisible,modal=app.Modal,blocked=(bool)typeof(GlitterApp).GetProperty("IdleHintBlocked",BindingFlags.NonPublic|BindingFlags.Instance).GetValue(app),navigation=FirstField<object>("navigationKind").ToString(),tool=FirstField<string>("toolIntroId"),rightHand=app.idleZoomGuide.hands[0].rectTransform.anchoredPosition,leftHand=app.idleZoomGuide.hands[1].rectTransform.anchoredPosition
        };
        public void BeginIdleGuide(GlitterApp owner)
        {app=owner;idleGuide=new IdleGuideEvidence{savePath=GlitterPlayer.SavePath};itemId="17.6";Application.logMessageReceived+=IdleGuideLog;StartCoroutine(ObserveIdleGuide());}
        void IdleGuideLog(string message,string stack,LogType type)
        {if(idleGuide!=null&&string.IsNullOrEmpty(idleGuide.error)&&(type==LogType.Exception||type==LogType.Error)&&stack.Contains("GlitterPixel")){idleGuide.error=message;finishing=true;}}
        IEnumerator WaitIdleAppearance()
        {
            float limit=Time.unscaledTime+idleGuide.delay+3;while(!app.idleZoomGuide.VisualVisible&&Time.unscaledTime<limit)yield return null;
            if(!app.idleZoomGuide.VisualVisible){idleGuide.error="The original idle delay did not produce its gesture.";finishing=true;}
        }
        IEnumerator ObserveIdleGuide()
        {
            while(app.State==null)yield return null;idleGuide.mainBefore=app.Player.currentLevel;app.LoadLevel(3);IsolateGuideInput();started=Time.unscaledTime;idleSampling=true;StartCoroutine(Capture());
            idleGuide.delay=app.Config.IdleZoomHintDelaySeconds;idleGuide.scaleLimit=app.Config.IdleZoomHintScale;idleGuide.countBefore=app.State.Count;idleGuide.independentLayer=app.idleZoomGuide!=app.referenceGuide;
            while(FirstField<float>("idleSeconds")<idleGuide.delay-.6f)yield return null;idleGuide.heldAt=FirstField<float>("idleSeconds");idleGuide.noEarlyShow=!app.idleZoomGuide.VisualVisible;
            ToolInvoke("IdleMouseButton",1,true);yield return new WaitForSecondsRealtime(1);idleGuide.heldIdle=FirstField<float>("idleSeconds");idleGuide.heldBlocked=idleGuide.heldIdle==0&&!app.idleZoomGuide.VisualVisible;
            ToolInvoke("IdleMouseButton",1,false);float released=Time.unscaledTime;yield return WaitIdleAppearance();if(finishing)yield break;idleGuide.firstWait=Time.unscaledTime-released;idleGuide.noPanel=!app.idleZoomGuide.panel.gameObject.activeInHierarchy&&!app.idleZoomGuide.focus.gameObject.activeInHierarchy;captureQueue.Enqueue("idle-start");
            while(app.idleZoomGuide.Elapsed<.3f)yield return null;captureQueue.Enqueue("idle-middle");while(app.idleZoomGuide.Elapsed<.81f)yield return null;captureQueue.Enqueue("idle-apart");while(app.idleZoomGuide.Elapsed<.86f)yield return null;captureQueue.Enqueue("idle-return");yield return null;
            ToolInvoke("IdleMouseMotion",FirstField<Vector2>("idleMouse")+Vector2.right);idleGuide.inputHid=!app.idleZoomGuide.VisualVisible&&FirstField<float>("idleSeconds")==0;captureQueue.Enqueue("mouse-reset");yield return new WaitForSecondsRealtime(.15f);app.IdleKeyboardInput();idleGuide.keyboardReset=FirstField<float>("idleSeconds")==0;
            ToolInvoke("IdleTouchEvent",31,TouchPhase.Began);yield return new WaitForSecondsRealtime(.15f);idleGuide.touchHeldBlocked=FirstField<float>("idleSeconds")==0;ToolInvoke("IdleTouchEvent",31,TouchPhase.Ended);
            yield return new WaitForSecondsRealtime(.15f);app.gameObject.SendMessage("OnApplicationPause",true,SendMessageOptions.RequireReceiver);idleGuide.pauseReset=FirstField<float>("idleSeconds")==0&&!app.idleZoomGuide.VisualVisible;yield return new WaitForSecondsRealtime(.05f);app.gameObject.SendMessage("OnApplicationPause",false,SendMessageOptions.RequireReceiver);
            yield return new WaitForSecondsRealtime(.15f);app.gameObject.SendMessage("OnApplicationFocus",false,SendMessageOptions.RequireReceiver);idleGuide.focusReset=FirstField<float>("idleSeconds")==0;app.gameObject.SendMessage("OnApplicationFocus",true,SendMessageOptions.RequireReceiver);
            app.OpenSettings();yield return new WaitForSecondsRealtime(.3f);idleGuide.modalBlocked=FirstField<float>("idleSeconds")==0&&!app.idleZoomGuide.VisualVisible;captureQueue.Enqueue("modal-blocked");app.CloseSettings();while(app.Modal)yield return null;
            float closed=Time.unscaledTime;yield return WaitIdleAppearance();if(finishing)yield break;idleGuide.secondWait=Time.unscaledTime-closed;idleGuide.resumed=true;captureQueue.Enqueue("resumed-idle");yield return null;
            app.board.RequestWheelZoom(2.2f/app.board.Zoom);app.OnManualZoom();while(Mathf.Abs(app.board.Zoom-app.board.TargetZoom)>.001f)yield return null;yield return new WaitForSecondsRealtime(.15f);idleGuide.zoomLimitBlocked=app.board.Zoom>=idleGuide.scaleLimit&&FirstField<float>("idleSeconds")==0&&!app.idleZoomGuide.VisualVisible;captureQueue.Enqueue("zoom-limit");
            app.LoadLevel(2);float until=Time.unscaledTime+5;while((FirstField<string>("toolIntroId")!="hint"||!FirstField<bool>("toolIntroVisible"))&&Time.unscaledTime<until)yield return null;yield return new WaitForSecondsRealtime(.25f);
            idleGuide.toolBlocked=FirstField<bool>("toolIntroVisible")&&!app.idleZoomGuide.VisualVisible&&FirstField<float>("idleSeconds")==0;captureQueue.Enqueue("tool-mutual-exclusion");idleGuide.countAfter=app.State.Count;idleGuide.mainAfter=app.Player.currentLevel;yield return null;finishing=true;
        }
    }
}
#endif
