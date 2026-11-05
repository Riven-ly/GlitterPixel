#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;

namespace GlitterPixel
{
    public sealed partial class GlitterFillObservation
    {
        [Serializable] class CompletionUISample
        {public double time;public string stage,timeValue,combo,rating,message;public double cardsAt;public bool ready,nextEnabled,bonus,sourcePlaying;public float sourceTime;public Vector2[] cardPositions;public float[] cardScales,cardAlpha,badgeScales,badgeAlpha;}
        [Serializable] class CompletionUIShot {public string name;public CompletionUISample sample;}
        [Serializable] class CompletionUIEvidence
        {
            public string scope="19.4 actual completed level reentry from copied natural completion save; UI flow/sound cue/cancel callback, no fake grade/receipt/unlock; replay/share/coin flight remain19.5/19.7/19.6",path,savePath,error;public bool sound,initiallyDisabled,ready,coinsUnchanged,mainUnchanged,cancelMode,canceled,restored,noStaleCallbacks;public int mainBefore,mainAfter,coinsBefore,coinsAfter;public List<CompletionUISample> samples=new List<CompletionUISample>();public List<CompletionUIShot> poses=new List<CompletionUIShot>();public string[] screenshots;
        }
        CompletionUIEvidence completionUIEvidence;bool completionUISampling,completionMidCaptured;EventSystem completionEvents;bool completionEventsWasEnabled;string completionLastStage;double completionStageAt;
        CompletionUISample CompletionUINow()
        {
            var view=app.completionView;var sample=new CompletionUISample{time=view.Elapsed,stage=view.Stage,timeValue=view.values[0].text,combo=view.values[1].text,rating=view.values[2].text,message=view.messageText.text,cardsAt=view.CardsBeganAt,ready=view.Ready,nextEnabled=view.next.interactable,bonus=view.bonus.gameObject.activeInHierarchy,sourcePlaying=app.completionSource.isPlaying,sourceTime=app.completionSource.time,cardPositions=new Vector2[3],cardScales=new float[3],cardAlpha=new float[3],badgeScales=new float[3],badgeAlpha=new float[3]};for(int i=0;i<3;i++){sample.cardPositions[i]=view.cards[i].anchoredPosition;sample.cardScales[i]=view.cards[i].localScale.x;sample.cardAlpha[i]=view.cardOpacity[i].alpha;sample.badgeScales[i]=view.badges[i].localScale.x;sample.badgeAlpha[i]=view.badgeOpacity[i].alpha;}return sample;
        }
        public void BeginCompletionUI(GlitterApp owner,bool sound,bool cancel=false)
        {app=owner;completionUIEvidence=new CompletionUIEvidence{sound=sound,cancelMode=cancel,path=cancel?"cancel":sound?"sound":"silent",savePath=GlitterPlayer.SavePath};itemId="19.4";Application.logMessageReceived+=CompletionUILog;StartCoroutine(ObserveCompletionUI());}
        void CompletionUILog(string message,string stack,LogType type)
        {if(completionUIEvidence!=null&&string.IsNullOrEmpty(completionUIEvidence.error)&&(type==LogType.Exception||type==LogType.Error)&&stack.Contains("GlitterPixel")){completionUIEvidence.error=message;StopAllCoroutines();Finish();}}
        IEnumerator ObserveCompletionUI()
        {
            while(app.State==null)yield return null;completionUIEvidence.mainBefore=app.Player.currentLevel;completionUIEvidence.coinsBefore=app.Player.coins;if(app.Player.sound!=completionUIEvidence.sound)app.ToggleSetting(1);completionEvents=EventSystem.current;completionEventsWasEnabled=completionEvents.enabled;completionEvents.enabled=false;app.LoadLevel(10);completionUISampling=true;StartCoroutine(Capture());completionUIEvidence.initiallyDisabled=!app.completionView.next.interactable&&!app.completionView.Ready;captureQueue.Enqueue("initial");
            if(completionUIEvidence.cancelMode)
            {
                while(app.completionView.Stage!="card1-value")yield return null;yield return new WaitForSecondsRealtime(.17f);captureQueue.Enqueue("before-cancel");yield return null;app.LoadLevel(11);yield return null;completionUIEvidence.canceled=!app.completionView.Showing&&!app.completionView.Ready;completionUIEvidence.restored=app.LevelIndex==11&&app.State.Count==0&&app.gamePage.activeInHierarchy&&!app.completionPage.activeInHierarchy;captureQueue.Enqueue("new-level");yield return new WaitForSecondsRealtime(1.45f);completionUIEvidence.noStaleCallbacks=!app.completionView.Showing&&!app.completionView.Ready&&!app.completionPage.activeInHierarchy&&app.LevelIndex==11;captureQueue.Enqueue("after-old-deadline");yield return null;
            }
            else {while(!app.completionView.Ready)yield return null;completionUIEvidence.ready=app.completionView.next.interactable;captureQueue.Enqueue("ready");yield return new WaitForSecondsRealtime(.3f);captureQueue.Enqueue("settled");yield return null;}
            completionUISampling=false;completionUIEvidence.mainAfter=app.Player.currentLevel;completionUIEvidence.coinsAfter=app.Player.coins;completionUIEvidence.mainUnchanged=completionUIEvidence.mainBefore==completionUIEvidence.mainAfter;completionUIEvidence.coinsUnchanged=completionUIEvidence.coinsBefore==completionUIEvidence.coinsAfter;finishing=true;
        }
        void TickCompletionUIObservation()
        {
            if(!completionUISampling)return;var sample=CompletionUINow();completionUIEvidence.samples.Add(sample);if(sample.stage!=completionLastStage){completionLastStage=sample.stage;completionStageAt=sample.time;completionMidCaptured=false;if(sample.stage.Length>0)captureQueue.Enqueue(sample.stage);}
            if(completionUIEvidence.cancelMode&&!completionMidCaptured&&(sample.stage=="card0-enter"&&sample.time-completionStageAt>=.1||sample.stage=="card0-value"&&sample.time-completionStageAt>=.2)){completionMidCaptured=true;captureQueue.Enqueue(sample.stage+"-middle");}
        }
    }
}
#endif
