#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using UnityEngine;

namespace GlitterPixel
{
    public sealed partial class GlitterFillObservation
    {
        [Serializable] class InterfaceSample
        {
            public float time,displayed,pulse;public int count,visible,pendingGroups;
            public bool fillActive,navigationMotion,styleBusy,toolBlocked,idleBlocked,progressProcessing,ribbonProcessing,judgment,skinSwitching;public string skin;
        }
        [Serializable] class InterfaceShot {public string name;public InterfaceSample sample;}
        [Serializable] class InterfaceEvidence
        {
            public string scope="18.6 real partial fill and first milestone; original skin switch cancels old feedback while progress pulse remains; copied profile and Editor focus callback; predicate contracts, not tool-lesson eligibility or Android GUI",savePath,error;
            public int mainBefore,mainAfter,coinsBefore,coinsAfter;public bool fillBlocked,fillReleased,pulseOnlyBlocked,pulseReleased,skinCanceled,unchanged,originalFocus;
            public List<InterfaceSample> samples=new List<InterfaceSample>();public List<InterfaceShot> poses=new List<InterfaceShot>();public string[] screenshots;
        }
        InterfaceEvidence interfaceEvidence;bool interfaceSampling;
        bool InterfaceProperty(string name)=>(bool)typeof(GlitterApp).GetProperty(name,BindingFlags.Instance|BindingFlags.NonPublic).GetValue(app);
        InterfaceSample InterfaceNow()=>new InterfaceSample{time=Time.unscaledTime-started,displayed=app.progressView.Displayed,pulse=app.progressView.Pulses[0],count=app.State.Count,visible=app.State.Visible,pendingGroups=FirstField<int>("feedbacks"),fillActive=app.board.HasFillAnimation,navigationMotion=InterfaceProperty("NavigationMotion"),styleBusy=InterfaceProperty("StyleTransitionBusy"),toolBlocked=InterfaceProperty("ToolIntroBlocked"),idleBlocked=InterfaceProperty("IdleHintBlocked"),progressProcessing=app.progressView.Processing,ribbonProcessing=app.progressRibbons.Processing,judgment=app.judgmentFeedback.Playing,skinSwitching=app.SkinSwitching,skin=app.Player.skin};
        public void BeginFeedbackInterfaces(GlitterApp owner)
        {app=owner;interfaceEvidence=new InterfaceEvidence{savePath=GlitterPlayer.SavePath};itemId="18.6";Application.logMessageReceived+=InterfaceLog;StartCoroutine(ObserveFeedbackInterfaces());}
        void InterfaceLog(string message,string stack,LogType type)
        {if(interfaceEvidence!=null&&string.IsNullOrEmpty(interfaceEvidence.error)&&(type==LogType.Exception||type==LogType.Error)&&stack.Contains("GlitterPixel")){interfaceEvidence.error=message;StopAllCoroutines();Finish();}}
        IEnumerator ObserveFeedbackInterfaces()
        {
            while(app.State==null)yield return null;interfaceEvidence.originalFocus=FirstField<bool>("applicationFocused");interfaceEvidence.mainBefore=app.Player.currentLevel;interfaceEvidence.coinsBefore=app.Player.coins;int[] stock={app.Player.hints,app.Player.bombs,app.Player.magic};app.gameObject.SendMessage("OnApplicationFocus",true,SendMessageOptions.RequireReceiver);app.LoadLevel(10);IsolateGuideInput();app.UseGem();started=Time.unscaledTime;interfaceSampling=true;StartCoroutine(Capture());
            app.SelectGroup(1,true);JudgmentTap(1);while(app.State.Visible<app.State.Count||app.progressView.Processing)yield return null;
            var sample=InterfaceNow();interfaceEvidence.fillBlocked=sample.fillActive&&sample.navigationMotion&&sample.styleBusy&&sample.toolBlocked&&sample.idleBlocked;captureQueue.Enqueue("fill-animation-blocked");
            while(app.board.HasFillAnimation)yield return null;yield return null;sample=InterfaceNow();interfaceEvidence.fillReleased=!sample.navigationMotion&&!sample.styleBusy&&!sample.toolBlocked&&!sample.idleBlocked;captureQueue.Enqueue("fill-animation-released");yield return null;
            progressFillFinished=false;StartCoroutine(FillProgress(.31f));while(!app.Ribbons.Any(t=>t.index==0))yield return null;while(app.progressRibbons.Processing||!progressFillFinished)yield return null;
            app.UseYarn();yield return null;sample=InterfaceNow();interfaceEvidence.skinCanceled=sample.skin=="yarn"&&!sample.judgment&&sample.pendingGroups==0&&!sample.fillActive&&!sample.ribbonProcessing;
            interfaceEvidence.pulseOnlyBlocked=sample.pulse>0&&sample.progressProcessing&&!sample.navigationMotion&&sample.styleBusy&&sample.toolBlocked&&sample.idleBlocked;captureQueue.Enqueue("pulse-only-blocked");yield return null;
            while(app.progressView.Processing)yield return null;yield return null;sample=InterfaceNow();interfaceEvidence.pulseReleased=!sample.styleBusy&&!sample.toolBlocked&&!sample.idleBlocked;captureQueue.Enqueue("pulse-released");yield return null;
            interfaceEvidence.mainAfter=app.Player.currentLevel;interfaceEvidence.coinsAfter=app.Player.coins;interfaceEvidence.unchanged=stock.SequenceEqual(new[]{app.Player.hints,app.Player.bombs,app.Player.magic})&&interfaceEvidence.mainBefore==interfaceEvidence.mainAfter&&interfaceEvidence.coinsBefore==interfaceEvidence.coinsAfter;interfaceSampling=false;app.gameObject.SendMessage("OnApplicationFocus",interfaceEvidence.originalFocus,SendMessageOptions.RequireReceiver);app.SaveProgress();finishing=true;
        }
    }
}
#endif
