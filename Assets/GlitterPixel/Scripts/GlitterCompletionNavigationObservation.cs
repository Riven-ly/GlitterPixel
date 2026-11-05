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
        [Serializable] class ContinueSample
        {public int level,main,wallet,visible;public bool result,home,game,continuing,nextEnabled,prepared,discarded;public string preparedId;}
        [Serializable] class ContinueShot {public string name;public ContinueSample sample;}
        [Serializable] class ContinueEvidence
        {
            public string scope="19.7.4 natural completed copied records; actual Next/SystemBack events. wait-cancel additionally invokes original-equivalent controller/queue lifecycle directly, not physical UI/qualification assignment",mode,savePath,error;
            public bool earlyNextBlocked,backIgnoredDuringReveal,backIgnoredReady,preparedBeforeClick,routeCorrect,rawBoardReused,restoredSavedOrder,reenteredWithoutReward,continueOnce,audioStopped,pendingWaitObserved,pendingButtonBlocked,canceledWait,noStaleCallbacks,stockUnchanged,mainUnchanged,coinsUnchanged;
            public int mainBefore,mainAfter,coinsBefore,coinsAfter,continues;public List<ContinueShot> poses=new List<ContinueShot>();public string[] screenshots;
        }
        ContinueEvidence continueEvidence;EventSystem continueEvents;bool continueEventsEnabled;
        ContinueSample ContinueNow()
        {var job=app.CompletionNextPreparation;return new ContinueSample{level=app.LevelIndex,main=app.Player.currentLevel,wallet=app.Player.coins,visible=app.State.Visible,result=app.completionPage.activeSelf,home=app.homePage.activeSelf,game=app.gamePage.activeSelf,continuing=app.ContinuingCompletion,nextEnabled=app.resultNext.interactable,prepared=job!=null&&job.Completed&&job.Success,discarded=job!=null&&job.Discarded,preparedId=job?.LevelId??""};}
        public void BeginCompletionNavigation(GlitterApp owner,string mode)
        {app=owner;continueEvidence=new ContinueEvidence{mode=mode,savePath=GlitterPlayer.SavePath};itemId="19.7.4";Application.logMessageReceived+=ContinueLog;app.CompletionContinueObserved+=CountContinue;StartCoroutine(ObserveCompletionNavigation());}
        void CountContinue()=>continueEvidence.continues++;
        void ReleaseContinueObservation(){Application.logMessageReceived-=ContinueLog;if(continueEvents!=null)continueEvents.enabled=continueEventsEnabled;if(app!=null)app.CompletionContinueObserved-=CountContinue;}
        void ContinueLog(string message,string stack,LogType type)
        {if(continueEvidence!=null&&string.IsNullOrEmpty(continueEvidence.error)&&(type==LogType.Exception||type==LogType.Error)&&stack.Contains("GlitterPixel")){continueEvidence.error=message;StopAllCoroutines();Finish();}}
        void InvokeContinueContract(string name)=>typeof(GlitterApp).GetMethod(name,BindingFlags.Instance|BindingFlags.NonPublic).Invoke(app,null);
        IEnumerator ObserveCompletionNavigation()
        {
            while(app.State==null)yield return null;continueEvidence.mainBefore=app.Player.currentLevel;continueEvidence.coinsBefore=app.Player.coins;int[] stock={app.Player.hints,app.Player.bombs,app.Player.magic};int from=continueEvidence.mode=="home"?10:0;app.LoadLevel(from);continueEvents=EventSystem.current;continueEventsEnabled=continueEvents.enabled;continueEvents.enabled=false;StartCoroutine(Capture());
            var state=app.State;app.SystemBack();continueEvidence.backIgnoredDuringReveal=app.State==state&&app.completionPage.activeSelf;app.NextLevel();continueEvidence.earlyNextBlocked=app.State==state&&continueEvidence.continues==0&&!app.CollectingCompletionCoins;while(!app.completionView.Ready)yield return null;app.SystemBack();continueEvidence.backIgnoredReady=app.State==state&&app.completionPage.activeSelf;
            var prepared=app.CompletionNextPreparation;while(!prepared.Completed)yield return null;continueEvidence.preparedBeforeClick=prepared.Success;captureQueue.Enqueue("ready-and-prefetched");yield return null;
            if(continueEvidence.mode=="wait-cancel")
            {
                InvokeContinueContract("DiscardNextLevelPreparation");InvokeContinueContract("StartNextLevelPreparation");prepared=app.CompletionNextPreparation;InvokeContinueContract("ContinueAfterCompletion");InvokeContinueContract("ContinueAfterCompletion");continueEvidence.pendingWaitObserved=!prepared.Completed&&app.ContinuingCompletion;continueEvidence.pendingButtonBlocked=!app.resultNext.interactable;captureQueue.Enqueue("pending-continue");yield return new WaitForEndOfFrame();app.LoadLevel(2);yield return null;while(!prepared.Completed)yield return null;continueEvidence.canceledWait=app.LevelIndex==2&&!app.completionPage.activeSelf&&!app.ContinuingCompletion;yield return new WaitForSecondsRealtime(.3f);continueEvidence.noStaleCallbacks=app.LevelIndex==2&&!app.homePage.activeSelf&&!app.completionPage.activeSelf;captureQueue.Enqueue("after-wait-cancel");yield return null;
            }
            else
            {
                int expected=from+1;int[] saved=app.Player.Level(app.Levels[expected]).order.ToArray();app.resultNext.onClick.Invoke();app.resultNext.onClick.Invoke();while(app.completionPage.activeSelf)yield return null;continueEvidence.routeCorrect=app.LevelIndex==expected&&(continueEvidence.mode=="home"?app.homePage.activeSelf:app.gamePage.activeSelf);continueEvidence.rawBoardReused=ReferenceEquals(app.State.Board,prepared.Board);continueEvidence.restoredSavedOrder=app.State.Order.SequenceEqual(saved);continueEvidence.audioStopped=!app.completionSource.isPlaying;captureQueue.Enqueue("continued");yield return null;app.LoadLevel(from);yield return null;continueEvidence.reenteredWithoutReward=continueEvidence.mode=="home"?!app.completionView.HasReward:!app.completionView.HasReward;captureQueue.Enqueue("reentered-no-new-reward");yield return null;
            }
            continueEvidence.continueOnce=continueEvidence.continues==1;continueEvidence.mainAfter=app.Player.currentLevel;continueEvidence.coinsAfter=app.Player.coins;continueEvidence.mainUnchanged=continueEvidence.mainBefore==continueEvidence.mainAfter;continueEvidence.coinsUnchanged=continueEvidence.coinsBefore==continueEvidence.coinsAfter;continueEvidence.stockUnchanged=stock.SequenceEqual(new[]{app.Player.hints,app.Player.bombs,app.Player.magic});finishing=true;
        }
    }
}
#endif
