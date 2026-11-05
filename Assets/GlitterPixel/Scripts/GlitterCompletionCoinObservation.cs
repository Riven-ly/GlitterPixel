#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.EventSystems;

namespace GlitterPixel
{
    public sealed partial class GlitterFillObservation
    {
        [Serializable] class CoinSample
        {public double time,age;public int wallet,display,sent,particles,level;public float pulse;public bool held,running,collecting,modal,foreground,settled,home;}
        [Serializable] class CoinArrival
        {public double time,age;public int amount,display;public bool audio,foreground;}
        [Serializable] class CoinShot
        {public string name;public CoinSample sample;public float unit;public Vector2 origin,target;public GlitterCompletionCoinPose[] poses;public bool[] sent;}
        [Serializable] class CoinEvidence
        {
            public string scope="19.6 actual Next/receipt in natural completed copied profile; Editor focus/forced scene lifecycle, not Android OS/hardware or file-failure verification",path,savePath,error;
            public bool heldBefore,settledBeforeFlight,hiddenReward,blockedDuringFlight,arrivalsMatch,releaseMatches,routeMatches,canceled,reenteredSettled,noStaleCallbacks,stockUnchanged,mainUnchanged,walletUnchanged;
            public int walletBefore,walletAfter,mainBefore,mainAfter,reward;public double finishedAt=-1,exitedAt=-1;public GlitterCompletionCoin[] plan;
            public List<CoinSample> samples=new List<CoinSample>();public List<CoinArrival> arrivals=new List<CoinArrival>();public List<CoinShot> poses=new List<CoinShot>();public string[] screenshots;
        }
        CoinEvidence coinEvidence;double coinObservedAt;bool coinSampling;EventSystem coinEvents;bool coinEventsEnabled;
        CoinSample CoinNow()=>new CoinSample{time=Time.realtimeSinceStartupAsDouble-coinObservedAt,age=app.completionCoins.Elapsed,wallet=app.Player.coins,display=app.completionCoinBalance.Balance,sent=app.completionCoins.SentCount,particles=app.completionCoins.AliveParticles,level=app.LevelIndex,pulse=app.completionCoinBalance.Pulse,held=app.completionCoinBalance.Held,running=app.completionCoins.Running,collecting=app.CollectingCompletionCoins,modal=app.Modal,foreground=app.CompletionForeground,settled=FirstField<GlitterLevelSave>("levelSave").CompletionReceipt?.settled??false,home=app.homePage.activeInHierarchy};
        CoinShot CoinFrame(string name)=>new CoinShot{name=name,sample=CoinNow(),unit=app.completionCoins.Unit,origin=app.completionCoins.Origin,target=app.completionCoinBalance.CoinCenter,poses=app.completionCoins.Poses(),sent=app.completionCoins.Coins.Select(c=>c.sent).ToArray()};
        public void BeginCompletionCoins(GlitterApp owner,string path)
        {app=owner;coinEvidence=new CoinEvidence{path=path,savePath=GlitterPlayer.SavePath};itemId="19.6";Application.logMessageReceived+=CoinLog;app.CompletionCoinArrived+=RecordCoinArrival;StartCoroutine(ObserveCompletionCoins());}
        void CoinLog(string message,string stack,LogType type)
        {if(coinEvidence!=null&&string.IsNullOrEmpty(coinEvidence.error)&&(type==LogType.Exception||type==LogType.Error)&&stack.Contains("GlitterPixel")){coinEvidence.error=message;StopAllCoroutines();Finish();}}
        void OnDisable(){ReleaseArtworkObservation();ReleaseActionObservation();ReleaseContinueObservation();ReleaseIntegratedObservation();ReleaseHomeObservation();ReleaseGalleryObservation();ReleaseGalleryPreviewObservation();ReleaseGalleryDetailObservation();ReleaseGalleryUpgradeObservation();ReleaseGalleryLifecycleObservation();ReleaseProfileBootstrapObservation();ReleaseProgressRuntimeObservation();if(coinEvidence==null)return;Application.logMessageReceived-=CoinLog;if(app!=null)app.CompletionCoinArrived-=RecordCoinArrival;}
        void RecordCoinArrival(int amount,bool audio)=>coinEvidence.arrivals.Add(new CoinArrival{time=Time.realtimeSinceStartupAsDouble-coinObservedAt,age=app.completionCoins.Elapsed,amount=amount,display=app.completionCoinBalance.Balance,audio=audio,foreground=app.CompletionForeground});
        void TickCoinObservation()
        {if(!coinSampling)return;var sample=CoinNow();coinEvidence.samples.Add(sample);if(coinEvidence.finishedAt<0&&!sample.running&&sample.collecting)coinEvidence.finishedAt=sample.time;}
        IEnumerator ObserveCompletionCoins()
        {
            while(app.State==null)yield return null;coinEvents=EventSystem.current;coinEventsEnabled=coinEvents.enabled;coinEvents.enabled=false;app.LoadLevel(10);app.gameObject.SendMessage("OnApplicationFocus",true,SendMessageOptions.RequireReceiver);
            coinEvidence.walletBefore=app.Player.coins;coinEvidence.mainBefore=app.Player.currentLevel;int[] stock={app.Player.hints,app.Player.bombs,app.Player.magic};var receipt=FirstField<GlitterLevelSave>("levelSave").CompletionReceipt;coinEvidence.reward=receipt.@base;coinEvidence.heldBefore=app.completionCoinBalance.Held&&app.completionCoinBalance.Balance==receipt.BeforeCollection(app.Player.coins);
            StartCoroutine(Capture());while(!app.completionView.Ready)yield return null;coinObservedAt=Time.realtimeSinceStartupAsDouble;captureQueue.Enqueue("ready");yield return null;
            coinSampling=true;app.resultNext.onClick.Invoke();coinEvidence.plan=app.completionCoins.Coins.ToArray();coinEvidence.settledBeforeFlight=receipt.settled&&app.Player.coins==coinEvidence.walletBefore&&app.completionCoins.Elapsed==0;coinEvidence.hiddenReward=!app.completionView.rewardIcon.gameObject.activeSelf&&!app.completionView.rewardGlow.gameObject.activeSelf;
            coinEvidence.blockedDuringFlight=app.Modal&&!app.resultNext.interactable&&!app.resultBonus.interactable;app.NextLevel();app.ClaimBonus();captureQueue.Enqueue("birth");yield return null;
            while(app.completionCoins.Elapsed<.2)yield return null;captureQueue.Enqueue("pile");yield return null;while(app.completionCoins.Elapsed<.56)yield return null;captureQueue.Enqueue("flight-middle");yield return null;
            if(coinEvidence.path=="cancel")
            {
                while(app.completionCoins.SentCount<3)yield return null;captureQueue.Enqueue("cancel-before");yield return null;coinSampling=false;int arrived=coinEvidence.arrivals.Sum(a=>a.amount);app.LoadLevel(11);yield return null;coinEvidence.canceled=!app.CollectingCompletionCoins&&!app.completionCoins.Running&&app.completionCoins.AliveParticles==0&&!app.Modal;captureQueue.Enqueue("cancel-after");yield return new WaitForSecondsRealtime(1);
                coinEvidence.noStaleCallbacks=app.LevelIndex==11&&!app.homePage.activeSelf&&coinEvidence.arrivals.Sum(a=>a.amount)==arrived;app.LoadLevel(10);yield return null;coinEvidence.reenteredSettled=!app.completionView.HasReward&&!app.completionCoinBalance.Held&&app.completionCoinBalance.Balance==app.Player.coins;captureQueue.Enqueue("reentered-settled");yield return null;
            }
            else
            {
                app.gameObject.SendMessage("OnApplicationFocus",false,SendMessageOptions.RequireReceiver);while(app.completionCoins.SentCount<2)yield return null;captureQueue.Enqueue("arrival-background");yield return null;app.gameObject.SendMessage("OnApplicationFocus",true,SendMessageOptions.RequireReceiver);
                while(app.completionCoins.SentCount<5)yield return null;captureQueue.Enqueue("arrivals-middle");yield return null;while(app.completionCoins.Running)yield return null;captureQueue.Enqueue("flight-finished");yield return null;coinEvidence.releaseMatches=!app.completionCoinBalance.Held&&app.completionCoinBalance.Balance==app.Player.coins;
                while(app.CollectingCompletionCoins)yield return null;coinEvidence.exitedAt=Time.realtimeSinceStartupAsDouble-coinObservedAt;coinSampling=false;coinEvidence.routeMatches=app.homePage.activeSelf&&!app.completionPage.activeSelf&&!app.Modal;captureQueue.Enqueue("continued-home");yield return null;coinEvidence.arrivalsMatch=coinEvidence.arrivals.Count==Math.Min(10,Math.Max(1,coinEvidence.reward))&&coinEvidence.arrivals.Sum(a=>a.amount)==coinEvidence.reward;
                app.LoadLevel(10);yield return null;coinEvidence.reenteredSettled=!app.completionView.HasReward&&!app.completionCoinBalance.Held&&app.completionCoinBalance.Balance==app.Player.coins;while(!app.completionView.Ready)yield return null;app.NextLevel();coinEvidence.noStaleCallbacks=!app.completionCoins.Running&&app.homePage.activeSelf;
            }
            coinEvidence.stockUnchanged=stock.SequenceEqual(new[]{app.Player.hints,app.Player.bombs,app.Player.magic});coinEvidence.walletAfter=app.Player.coins;coinEvidence.mainAfter=app.Player.currentLevel;coinEvidence.walletUnchanged=coinEvidence.walletAfter==coinEvidence.walletBefore;coinEvidence.mainUnchanged=coinEvidence.mainAfter==coinEvidence.mainBefore;finishing=true;
        }
    }
}
#endif
