#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;

namespace GlitterPixel
{
    public sealed partial class GlitterFillObservation
    {
        [Serializable] class IntegratedShot {public string name;public int level,visible,wallet,header,preview;public string phase,viewStage;public bool home,result,reward;}
        [Serializable] class IntegratedEvidence
        {
            public string scope="19.8 current-version natural final two colors -> original completion -> static results/manual replay/full export -> actual coin collection -> Home -> completed reentry. Copied profile/Editor callbacks; individual style algorithms and cancellation evidence reused, Android/system-share/mixer/storage-upgrade outside this evidence",savePath,error,exportPath,completionPath,coverPath;
            public bool completedByFill,phaseOrder,onceReward,cacheReady,frozenYarn,savedWhilePartial,exported,receiptSettled,arrivalsTotal,homeReached,feedbackCleared,reentryNoAward,reentryNoOffer,mainStateIntact,stockUnchanged;
            public int beforeMain,afterMain,beforeCoins,afterCoins,total,reward,previewAtSave;public List<SequenceEvent> phases=new List<SequenceEvent>();public List<int> arrivals=new List<int>();public List<IntegratedShot> poses=new List<IntegratedShot>();public string[] screenshots;
        }
        IntegratedEvidence integratedEvidence;double integratedAt;
        void IntegratedPhase(string phase)=>integratedEvidence.phases.Add(new SequenceEvent{phase=phase,time=Time.realtimeSinceStartupAsDouble-integratedAt});
        void IntegratedCoin(int value,bool audio)=>integratedEvidence.arrivals.Add(value);
        void ReleaseIntegratedObservation(){Application.logMessageReceived-=IntegratedLog;if(app!=null){app.CompletionPhaseObserved-=IntegratedPhase;app.CompletionCoinArrived-=IntegratedCoin;}}
        IntegratedShot IntegratedFrame(string name)=>new IntegratedShot{name=name,level=app.LevelIndex,visible=app.State.Visible,wallet=app.Player.coins,header=app.completionCoinBalance.Balance,preview=app.completionReplay.ActivatedCount,phase=app.CompletionPhase,viewStage=app.completionView.Stage,home=app.homePage.activeSelf,result=app.completionPage.activeSelf,reward=app.completionView.HasReward};
        public void BeginCompletionIntegration(GlitterApp owner)
        {app=owner;integratedEvidence=new IntegratedEvidence{savePath=GlitterPlayer.SavePath};itemId="19.8";Application.logMessageReceived+=IntegratedLog;app.CompletionPhaseObserved+=IntegratedPhase;app.CompletionCoinArrived+=IntegratedCoin;StartCoroutine(ObserveCompletionIntegration());}
        void IntegratedLog(string message,string stack,LogType type)
        {if(integratedEvidence!=null&&string.IsNullOrEmpty(integratedEvidence.error)&&(type==LogType.Exception||type==LogType.Error)&&stack.Contains("GlitterPixel")){integratedEvidence.error=message;StopAllCoroutines();Finish();}}
        IEnumerator ObserveCompletionIntegration()
        {
            while(app.State==null)yield return null;integratedEvidence.beforeMain=app.Player.currentLevel;integratedEvidence.beforeCoins=app.Player.coins;int[] stock={app.Player.hints,app.Player.bombs,app.Player.magic};app.LoadLevel(10);IsolateGuideInput();app.UseYarn();app.SelectGroup(10,true);FinishJudgmentGroup(10);while(app.State.Visible<app.State.Count||FirstField<int>("feedbacks")>0||app.board.HasGroupFeedback||app.board.HasFillAnimation)yield return null;app.SelectGroup(0,true);int seed=app.State.Board.Pixels[0].First(app.State.CanFill);integratedAt=Time.realtimeSinceStartupAsDouble;StartCoroutine(Capture());app.Tap(app.board.ScreenCenter(seed));integratedEvidence.completedByFill=app.State.Complete;
            while(!app.completionPage.activeSelf||!app.completionView.Ready)yield return null;integratedEvidence.total=app.State.Board.Total;var record=FirstField<GlitterLevelSave>("levelSave");var receipt=record.CompletionReceipt;integratedEvidence.reward=receipt.@base;integratedEvidence.onceReward=app.Player.coins==integratedEvidence.beforeCoins+receipt.@base;while(!app.CurrentArtworkJob.Completed)yield return null;var job=app.CurrentArtworkJob;integratedEvidence.cacheReady=job.Success;integratedEvidence.completionPath=job.CompletionPath;integratedEvidence.coverPath=job.CoverPath;integratedEvidence.frozenYarn=record.completionSkin=="yarn"&&app.board.Skin=="yarn";captureQueue.Enqueue("final-results");yield return null;
            app.completionView.replay.onClick.Invoke();while(app.completionReplay.ReplayAge<.9)yield return null;integratedEvidence.previewAtSave=app.completionReplay.ActivatedCount;integratedEvidence.savedWhilePartial=integratedEvidence.previewAtSave>0&&integratedEvidence.previewAtSave<integratedEvidence.total;app.completionView.save.onClick.Invoke();while(app.completionView.SaveBusy)yield return null;integratedEvidence.exportPath=app.LastSavedArtworkPath;integratedEvidence.exported=integratedEvidence.exportPath.Length>0&&File.Exists(integratedEvidence.exportPath);integratedEvidence.mainStateIntact=app.State.Visible==integratedEvidence.total&&app.State.Arrived.Count(v=>v)==integratedEvidence.total;captureQueue.Enqueue("export-full-during-replay");yield return null;
            app.resultNext.onClick.Invoke();integratedEvidence.receiptSettled=receipt.settled;captureQueue.Enqueue("collect-begin");yield return null;while(app.completionPage.activeSelf)yield return null;integratedEvidence.homeReached=app.homePage.activeSelf;integratedEvidence.arrivalsTotal=integratedEvidence.arrivals.Sum()==integratedEvidence.reward;integratedEvidence.feedbackCleared=!app.completionView.actionFeedback.gameObject.activeSelf;captureQueue.Enqueue("home-after-collection");yield return null;
            int wallet=app.Player.coins;app.LoadLevel(10);yield return null;integratedEvidence.reentryNoAward=app.Player.coins==wallet;integratedEvidence.reentryNoOffer=!app.completionView.HasReward&&record.CompletionReceipt.settled;captureQueue.Enqueue("completed-reentry");yield return null;integratedEvidence.phaseOrder=integratedEvidence.phases.Select(p=>p.phase).SequenceEqual(new[]{"wait-group-feedback","hold","reset","sweep","shrink","fireworks","overlay"});integratedEvidence.afterMain=app.Player.currentLevel;integratedEvidence.afterCoins=app.Player.coins;integratedEvidence.stockUnchanged=stock.SequenceEqual(new[]{app.Player.hints,app.Player.bombs,app.Player.magic});finishing=true;
        }
    }
}
#endif
