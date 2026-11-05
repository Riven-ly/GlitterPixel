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
        [Serializable] class SequenceSample
        {public double time;public string phase;public float zoom,sweep;public Vector2 pan,center,size;public bool clip,background,chrome,fireworks;public int burst,confetti,count,visible,pending;}
        [Serializable] class SequenceEvent {public string phase;public double time;}
        [Serializable] class SequenceShot {public string name;public SequenceSample sample;}
        [Serializable] class SequenceEvidence
        {
            public string scope="19.3 genuine completion of previously recorded level11 in copied profile; Editor callbacks/camera pose, not physical Android; legacy result page/replay outside this evidence",skin,savePath,error;
            public int mainBefore,mainAfter,coinsBefore,coinsAfter,total;public bool completedByFill,stockUnchanged;public Vector2 startPanScreen;public float startZoom,resetDuration;
            public int width,height;public int[] sweepCells;public float[] sweepDelays;public List<SequenceSample> samples=new List<SequenceSample>();public List<SequenceEvent> phases=new List<SequenceEvent>();public List<SequenceShot> poses=new List<SequenceShot>();public string[] screenshots;
        }
        SequenceEvidence sequenceEvidence;bool sequenceSampling,resetMiddle,sweepMiddle,shrinkMiddle,fireworkMiddle;double sequenceStarted;
        SequenceSample SequenceNow()
        {
            var rect=app.board.image.rectTransform;return new SequenceSample{time=Time.realtimeSinceStartupAsDouble-sequenceStarted,phase=app.CompletionPhase,zoom=app.board.Zoom,pan=app.board.Pan,center=app.DesignPoint(RectTransformUtility.WorldToScreenPoint(null,rect.TransformPoint(rect.rect.center))),size=rect.rect.size,sweep=app.board.CompletionSweepElapsed,clip=app.completionBoardClip.enabled,background=app.completionTransitionBackground.activeInHierarchy,chrome=app.progressView.gameObject.activeInHierarchy,fireworks=app.completionFireworks.Playing,burst=app.completionFireworks.BurstCount,confetti=app.completionFireworks.ConfettiCount,count=app.State.Count,visible=app.State.Visible,pending=FirstField<int>("feedbacks")};
        }
        public void BeginCompletionSequence(GlitterApp owner,string skin)
        {app=owner;sequenceEvidence=new SequenceEvidence{skin=skin,savePath=GlitterPlayer.SavePath};itemId="19.3";Application.logMessageReceived+=SequenceLog;StartCoroutine(ObserveCompletionSequence());}
        void SequenceLog(string message,string stack,LogType type)
        {if(sequenceEvidence!=null&&string.IsNullOrEmpty(sequenceEvidence.error)&&(type==LogType.Exception||type==LogType.Error)&&stack.Contains("GlitterPixel")){sequenceEvidence.error=message;StopAllCoroutines();Finish();}}
        void RecordSequencePhase(string phase)
        {
            sequenceEvidence.phases.Add(new SequenceEvent{phase=phase,time=Time.realtimeSinceStartupAsDouble-sequenceStarted});
            if(phase=="overlay"){sequenceSampling=false;sequenceEvidence.mainAfter=app.Player.currentLevel;sequenceEvidence.coinsAfter=app.Player.coins;finishing=true;return;}
            captureQueue.Enqueue(phase+"-start");
        }
        IEnumerator ObserveCompletionSequence()
        {
            while(app.State==null)yield return null;sequenceEvidence.mainBefore=app.Player.currentLevel;sequenceEvidence.coinsBefore=app.Player.coins;int[] stock={app.Player.hints,app.Player.bombs,app.Player.magic};app.LoadLevel(10);IsolateGuideInput();if(sequenceEvidence.skin=="gem")app.UseGem();else if(sequenceEvidence.skin=="yarn")app.UseYarn();else app.UseShimmer();
            app.SelectGroup(10,true);FinishJudgmentGroup(10);while(app.State.Visible<app.State.Count||FirstField<int>("feedbacks")>0||app.board.HasGroupFeedback||app.board.HasFillAnimation)yield return null;app.SelectGroup(0,true);int seed=app.State.Board.Pixels[0].First(app.State.CanFill);
            if(sequenceEvidence.skin=="gem")
            {var p=app.State.Board.Cell(seed);app.board.MoveTo(3,new Vector2(p.x+.5f-app.State.Board.Width*.5f,p.y+.5f-app.State.Board.Height*.5f),.3f,false);while(app.board.Moving)yield return null;}
            sequenceEvidence.total=app.State.Board.Total;sequenceEvidence.width=app.State.Board.Width;sequenceEvidence.height=app.State.Board.Height;sequenceEvidence.startZoom=app.board.Zoom;sequenceEvidence.startPanScreen=app.board.Pan*app.board.CellSize;sequenceEvidence.resetDuration=GlitterApp.CompletionResetDuration(app.board.Zoom,sequenceEvidence.startPanScreen);
            sequenceStarted=Time.realtimeSinceStartupAsDouble;started=Time.unscaledTime;sequenceSampling=true;app.CompletionPhaseObserved+=RecordSequencePhase;StartCoroutine(Capture());captureQueue.Enqueue("before-last-fill");app.Tap(app.board.ScreenCenter(seed));sequenceEvidence.completedByFill=app.State.Complete;sequenceEvidence.stockUnchanged=stock.SequenceEqual(new[]{app.Player.hints,app.Player.bombs,app.Player.magic});
        }
        void TickSequenceObservation()
        {
            if(!sequenceSampling)return;var sample=SequenceNow();sequenceEvidence.samples.Add(sample);double since=sequenceEvidence.phases.Count==0?0:sample.time-sequenceEvidence.phases[sequenceEvidence.phases.Count-1].time;
            if(sample.phase=="reset"&&since>=sequenceEvidence.resetDuration*.5&&!resetMiddle){resetMiddle=true;captureQueue.Enqueue("reset-middle");}
            if(sample.phase=="sweep"&&since>=.45&&!sweepMiddle)
            {sweepMiddle=true;captureQueue.Enqueue("sweep-middle");const BindingFlags flags=BindingFlags.Instance|BindingFlags.NonPublic;sequenceEvidence.sweepCells=(int[])typeof(GlitterBoardView).GetField("completionCells",flags).GetValue(app.board);sequenceEvidence.sweepDelays=(float[])typeof(GlitterBoardView).GetField("completionDelays",flags).GetValue(app.board);}
            if(sample.phase=="shrink"&&since>=.28&&!shrinkMiddle){shrinkMiddle=true;captureQueue.Enqueue("shrink-middle");}
            if(sample.phase=="fireworks"&&since>=.35&&!fireworkMiddle){fireworkMiddle=true;captureQueue.Enqueue("fireworks-middle");}
        }
    }
}
#endif
