#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace GlitterPixel
{
    public sealed partial class GlitterFillObservation
    {
        [Serializable] class TailSample
        {public double time,fireworkAge;public int level,count,bursts,confetti;public bool fireworks,background,clip,chrome,legacyResult;public string phase;public float zoom;public Vector2 pan;}
        [Serializable] class TailShot {public string name;public TailSample sample;}
        [Serializable] class TailEvidence
        {
            public string scope="19.3 tail only: direct visual component full3.15s ending, then actual copied-save completion canceled during shrink by scene-load callback; no actual qualification/stock/main assignments, not Android GUI",savePath,error;
            public bool naturalEnded,sixBursts,canceledDuringShrink,restored,noStaleCallbacks,stockUnchanged;public double endAge,cancelAt;public int mainBefore,mainAfter,coinsBefore,coinsAfter;
            public List<TailSample> samples=new List<TailSample>();public List<TailShot> poses=new List<TailShot>();public string[] screenshots;
        }
        TailEvidence tailEvidence;double tailStarted;bool tailSampling;
        TailSample TailNow()=>new TailSample{time=Time.realtimeSinceStartupAsDouble-tailStarted,fireworkAge=app.completionFireworks.Elapsed,level=app.LevelIndex,count=app.State.Count,bursts=app.completionFireworks.BurstCount,confetti=app.completionFireworks.ConfettiCount,fireworks=app.completionFireworks.Playing,background=app.completionTransitionBackground.activeInHierarchy,clip=app.completionBoardClip.enabled,chrome=app.progressView.gameObject.activeInHierarchy,legacyResult=app.completionPage.activeInHierarchy,phase=app.CompletionPhase,zoom=app.board.Zoom,pan=app.board.Pan};
        public void BeginCompletionTail(GlitterApp owner)
        {app=owner;tailEvidence=new TailEvidence{savePath=GlitterPlayer.SavePath};itemId="19.3-tail";Application.logMessageReceived+=TailLog;StartCoroutine(ObserveCompletionTail());}
        void TailLog(string message,string stack,LogType type)
        {if(tailEvidence!=null&&string.IsNullOrEmpty(tailEvidence.error)&&(type==LogType.Exception||type==LogType.Error)&&stack.Contains("GlitterPixel")){tailEvidence.error=message;StopAllCoroutines();Finish();}}
        IEnumerator ObserveCompletionTail()
        {
            while(app.State==null)yield return null;tailEvidence.mainBefore=app.Player.currentLevel;tailEvidence.coinsBefore=app.Player.coins;int[] stock={app.Player.hints,app.Player.bombs,app.Player.magic};app.LoadLevel(10);IsolateGuideInput();app.UseGem();tailStarted=Time.realtimeSinceStartupAsDouble;tailSampling=true;StartCoroutine(Capture());
            var canvas=(RectTransform)app.canvas.transform;var center=app.CompletionSlot.center;var screen=RectTransformUtility.WorldToScreenPoint(null,canvas.TransformPoint(new Vector2(canvas.rect.xMin+center.x,canvas.rect.yMax-center.y)));app.completionFireworks.Play(screen);captureQueue.Enqueue("fireworks-start");yield return null;
            while(app.completionFireworks.Elapsed<1.85)yield return null;tailEvidence.sixBursts=app.completionFireworks.BurstCount==6;captureQueue.Enqueue("all-bursts");yield return null;while(app.completionFireworks.Elapsed<3.05)yield return null;captureQueue.Enqueue("near-end");yield return null;while(app.completionFireworks.Playing)yield return null;tailEvidence.endAge=app.completionFireworks.Elapsed;tailEvidence.naturalEnded=!app.completionFireworks.gameObject.activeInHierarchy;captureQueue.Enqueue("ended");yield return null;
            app.SelectGroup(10,true);FinishJudgmentGroup(10);while(app.State.Visible<app.State.Count||FirstField<int>("feedbacks")>0||app.board.HasGroupFeedback||app.board.HasFillAnimation)yield return null;app.SelectGroup(0,true);JudgmentTap(0);while(app.CompletionPhase!="shrink")yield return null;tailEvidence.cancelAt=Time.realtimeSinceStartupAsDouble-tailStarted;yield return new WaitForSecondsRealtime(.22f);tailEvidence.canceledDuringShrink=app.CompletionPhase=="shrink"&&!app.completionBoardClip.enabled&&app.completionTransitionBackground.activeInHierarchy;captureQueue.Enqueue("before-cancel");yield return null;
            app.LoadLevel(11);yield return null;tailEvidence.restored=app.LevelIndex==11&&app.State.Count==0&&app.completionBoardClip.enabled&&!app.completionTransitionBackground.activeInHierarchy&&!app.completionFireworks.Playing&&app.progressView.gameObject.activeInHierarchy&&app.board.Zoom==1&&app.board.Pan==Vector2.zero;captureQueue.Enqueue("new-level-restored");yield return new WaitForSecondsRealtime(1.05f);tailEvidence.noStaleCallbacks=app.LevelIndex==11&&app.CompletionPhase==""&&!app.completionPage.activeInHierarchy&&!app.completionFireworks.Playing;captureQueue.Enqueue("no-stale-overlay");yield return null;
            tailEvidence.stockUnchanged=stock.SequenceEqual(new[]{app.Player.hints,app.Player.bombs,app.Player.magic});tailEvidence.mainAfter=app.Player.currentLevel;tailEvidence.coinsAfter=app.Player.coins;tailSampling=false;app.SaveProgress();finishing=true;
        }
    }
}
#endif
