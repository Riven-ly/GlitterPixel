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
        [Serializable] class ReplaySample {public double time,age;public int count,mainVisible,renders;public float surfaceClock;public bool playing,mainIntact;public Vector2Int size;}
        [Serializable] class ReplayShot {public string name;public ReplaySample sample;}
        [Serializable] class ReplayEvidence
        {
            public string scope="19.5 natural completed copied profile; independent preview initial/manual/restart/exit and main state comparison; Editor callbacks, not physical Android",skin,savePath,error;
            public bool separateMaterial,separateTextures,mainIntact=true,initialClear,initialEnded,manualClear,restartClear,released,continuousCorrect,stockUnchanged,mainUnchanged,coinsUnchanged;
            public int total,mainBefore,mainAfter,coinsBefore,coinsAfter;public double initialAt;public List<ReplaySample> samples=new List<ReplaySample>();public List<ReplayShot> poses=new List<ReplayShot>();public string[] screenshots;
        }
        ReplayEvidence replayEvidence;double replayObservedAt;bool replaySampling;GlitterState replayMain;bool[] replayArrived,replayCommitted;int[] replayOrder;EventSystem replayEvents;bool replayEventsEnabled;
        bool MainReplayIntact()=>app.State==replayMain&&app.State.Arrived.SequenceEqual(replayArrived)&&app.State.Committed.SequenceEqual(replayCommitted)&&app.State.Order.SequenceEqual(replayOrder)&&app.State.Visible==replayMain.Board.Total;
        ReplaySample ReplayNow()=>new ReplaySample{time=Time.realtimeSinceStartupAsDouble-replayObservedAt,age=app.completionReplay.ReplayAge,count=app.completionReplay.ActivatedCount,mainVisible=app.State.Visible,renders=app.completionReplay.RenderCount,surfaceClock=app.completionReplay.SurfaceClock,playing=app.completionReplay.Playing,mainIntact=MainReplayIntact(),size=app.completionReplay.RenderSize};
        public void BeginReplay(GlitterApp owner,string skin)
        {app=owner;replayEvidence=new ReplayEvidence{skin=skin,savePath=GlitterPlayer.SavePath};itemId="19.5";Application.logMessageReceived+=ReplayLog;StartCoroutine(ObserveReplay());}
        void ReplayLog(string message,string stack,LogType type)
        {if(replayEvidence!=null&&string.IsNullOrEmpty(replayEvidence.error)&&(type==LogType.Exception||type==LogType.Error)&&stack.Contains("GlitterPixel")){replayEvidence.error=message;StopAllCoroutines();Finish();}}
        IEnumerator ObserveReplay()
        {
            while(app.State==null)yield return null;replayEvidence.mainBefore=app.Player.currentLevel;replayEvidence.coinsBefore=app.Player.coins;int[] stock={app.Player.hints,app.Player.bombs,app.Player.magic};replayEvents=EventSystem.current;replayEventsEnabled=replayEvents.enabled;replayEvents.enabled=false;if(replayEvidence.skin=="gem")app.UseGem();else if(replayEvidence.skin=="yarn")app.UseYarn();else app.UseShimmer();app.LoadLevel(10);
            replayMain=app.State;replayArrived=(bool[])app.State.Arrived.Clone();replayCommitted=(bool[])app.State.Committed.Clone();replayOrder=app.State.Order.ToArray();replayEvidence.total=replayMain.Board.Total;replayObservedAt=Time.realtimeSinceStartupAsDouble;replaySampling=true;StartCoroutine(Capture());captureQueue.Enqueue("initial-full");var preview=app.completionReplay;replayEvidence.separateMaterial=preview.PreviewMaterial!=app.board.DisplayMaterial;replayEvidence.separateTextures=preview.PreviewColors!=app.board.image.texture&&preview.PreviewStates!=app.board.DisplayMaterial.GetTexture("pixel_data_tex");
            while(!preview.Playing)yield return null;replayEvidence.initialAt=app.completionView.Elapsed;replayEvidence.initialClear=preview.ActivatedCount==0;captureQueue.Enqueue("initial-gray");yield return null;while(preview.ReplayAge<1&&preview.Playing)yield return null;captureQueue.Enqueue("initial-middle");yield return null;while(preview.Playing)yield return null;replayEvidence.initialEnded=preview.ActivatedCount==replayEvidence.total;captureQueue.Enqueue("initial-end");yield return null;
            int renderBefore=preview.RenderCount;float clockBefore=preview.SurfaceClock;yield return new WaitForSecondsRealtime(.18f);replayEvidence.continuousCorrect=replayEvidence.skin=="shimmer"?preview.RenderCount>renderBefore&&preview.SurfaceClock>clockBefore:preview.RenderCount==renderBefore;
            app.completionView.replay.onClick.Invoke();replayEvidence.manualClear=preview.Playing&&preview.ActivatedCount==0;captureQueue.Enqueue("manual-gray");yield return null;while(preview.ReplayAge<.7&&preview.Playing)yield return null;captureQueue.Enqueue("manual-middle");yield return null;app.completionView.replay.onClick.Invoke();replayEvidence.restartClear=preview.Playing&&preview.ActivatedCount==0;captureQueue.Enqueue("restart-gray");yield return null;replayEvidence.mainIntact&=MainReplayIntact();
            replaySampling=false;app.LoadLevel(11);yield return null;replayEvidence.released=!preview.Playing&&preview.Image==null&&preview.PreviewMaterial==null;captureQueue.Enqueue("next-level");yield return null;replayEvidence.stockUnchanged=stock.SequenceEqual(new[]{app.Player.hints,app.Player.bombs,app.Player.magic});replayEvidence.mainAfter=app.Player.currentLevel;replayEvidence.coinsAfter=app.Player.coins;replayEvidence.mainUnchanged=replayEvidence.mainBefore==replayEvidence.mainAfter;replayEvidence.coinsUnchanged=replayEvidence.coinsBefore==replayEvidence.coinsAfter;finishing=true;
        }
        void TickReplayObservation(){if(replaySampling){var sample=ReplayNow();replayEvidence.samples.Add(sample);replayEvidence.mainIntact&=sample.mainIntact;}}
    }
}
#endif
