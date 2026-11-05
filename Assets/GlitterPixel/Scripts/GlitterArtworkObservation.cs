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
        [Serializable] class ArtworkSample
        {public string selected,live,frozen,variant;public bool inferred,ready,cached;public int renders,previewCount;}
        [Serializable] class ArtworkShot {public string name;public ArtworkSample sample;}
        [Serializable] class ArtworkEvidence
        {
            public string scope="19.7.2 copied profile; natural completion/frozen style/cache or original default for missing legacy history; Editor callbacks, not Android UI/full storage failure audit",mode,savePath,cacheRoot,error,completionPath,coverPath,firstSkin,firstVariant,selectedAfterSwitch,reenteredSkin;
            public bool completedByFill,naturalRecorded,cachedPngReady,profileRoot,independentReplay,frozenOnReentry,cacheReused,mappingPreferred,legacyMarked,selectionKept,stockUnchanged;
            public int mainBefore,mainAfter,coinsBefore,coinsAfter,renders;public long firstWriteTicks,reentryWriteTicks;public List<ArtworkShot> poses=new List<ArtworkShot>();public string[] screenshots;
        }
        ArtworkEvidence artworkEvidence;
        UnityEngine.EventSystems.EventSystem artworkEvents;bool artworkEventsEnabled;
        void ReleaseArtworkObservation(){Application.logMessageReceived-=ArtworkLog;if(artworkEvents!=null)artworkEvents.enabled=artworkEventsEnabled;}
        ArtworkSample ArtworkNow()
        {var record=FirstField<GlitterLevelSave>("levelSave");var job=app.CurrentArtworkJob;return new ArtworkSample{selected=app.Player.skin,live=app.board.Skin,frozen=record.completionSkin,variant=record.completionVariant,inferred=record.completionStyleInferred,ready=job!=null&&job.Completed&&job.Success,cached=job!=null&&job.FromCache,renders=app.ArtworkCache.RenderCount,previewCount=app.completionReplay.ActivatedCount};}
        public void BeginArtwork(GlitterApp owner,string mode)
        {app=owner;artworkEvidence=new ArtworkEvidence{mode=mode,savePath=GlitterPlayer.SavePath};itemId="19.7.2";Application.logMessageReceived+=ArtworkLog;StartCoroutine(ObserveArtwork());}
        void ArtworkLog(string message,string stack,LogType type)
        {if(artworkEvidence!=null&&string.IsNullOrEmpty(artworkEvidence.error)&&(type==LogType.Exception||type==LogType.Error)&&stack.Contains("GlitterPixel")){artworkEvidence.error=message;StopAllCoroutines();Finish();}}
        IEnumerator ObserveArtwork()
        {
            while(app.State==null)yield return null;artworkEvidence.mainBefore=app.Player.currentLevel;artworkEvidence.coinsBefore=app.Player.coins;int[] stock={app.Player.hints,app.Player.bombs,app.Player.magic};string originalSelection=app.Player.skin;app.LoadLevel(10);
            if(artworkEvidence.mode=="natural")IsolateGuideInput();else{artworkEvents=UnityEngine.EventSystems.EventSystem.current;artworkEventsEnabled=artworkEvents.enabled;artworkEvents.enabled=false;}StartCoroutine(Capture());
            if(artworkEvidence.mode=="natural")
            {
                app.UseYarn();app.SelectGroup(10,true);FinishJudgmentGroup(10);while(app.State.Visible<app.State.Count||FirstField<int>("feedbacks")>0||app.board.HasGroupFeedback||app.board.HasFillAnimation)yield return null;app.SelectGroup(0,true);int seed=app.State.Board.Pixels[0].First(app.State.CanFill);app.Tap(app.board.ScreenCenter(seed));artworkEvidence.completedByFill=app.State.Complete;
            }
            while(app.CurrentArtworkJob==null||!app.CurrentArtworkJob.Completed)yield return null;var job=app.CurrentArtworkJob;
            if(!job.Success){artworkEvidence.error=job.Error;finishing=true;yield break;}
            artworkEvidence.cacheRoot=app.ArtworkCache.Root;artworkEvidence.profileRoot=app.ArtworkCache.Root==Path.Combine(Path.GetDirectoryName(GlitterPlayer.SavePath),"Artwork");artworkEvidence.completionPath=job.CompletionPath;artworkEvidence.coverPath=job.CoverPath;artworkEvidence.cachedPngReady=File.Exists(job.CompletionPath)&&File.Exists(job.CoverPath);artworkEvidence.firstWriteTicks=File.GetLastWriteTimeUtc(job.CompletionPath).Ticks;var record=FirstField<GlitterLevelSave>("levelSave");artworkEvidence.firstSkin=record.completionSkin;artworkEvidence.firstVariant=record.completionVariant;
            while(!app.completionView.Ready)yield return null;captureQueue.Enqueue("completed-fixed-style");yield return null;
            if(artworkEvidence.mode=="natural")
            {
                artworkEvidence.naturalRecorded=record.completed&&record.completionSkin=="yarn"&&record.completionVariant=="thread"&&!record.completionStyleInferred;
                app.completionView.replay.onClick.Invoke();yield return new WaitForSecondsRealtime(.85f);artworkEvidence.independentReplay=app.completionReplay.Playing&&app.completionReplay.ActivatedCount>0&&app.completionReplay.ActivatedCount<app.State.Board.Total&&File.GetLastWriteTimeUtc(job.CompletionPath).Ticks==artworkEvidence.firstWriteTicks;captureQueue.Enqueue("replay-keeps-full-cache");yield return null;
                int renderCount=app.ArtworkCache.RenderCount;app.LoadLevel(11);app.UseShimmer();yield return null;artworkEvidence.selectedAfterSwitch=app.Player.skin;app.LoadLevel(10);yield return null;artworkEvidence.reenteredSkin=app.board.Skin;artworkEvidence.frozenOnReentry=app.board.Skin=="yarn"&&app.Player.skin=="shimmer"&&FirstField<GlitterLevelSave>("levelSave").completionSkin=="yarn";artworkEvidence.selectionKept=app.Player.skin==artworkEvidence.selectedAfterSwitch;artworkEvidence.reentryWriteTicks=File.GetLastWriteTimeUtc(app.CurrentArtworkJob.CompletionPath).Ticks;artworkEvidence.cacheReused=app.CurrentArtworkJob.FromCache&&app.ArtworkCache.RenderCount==renderCount&&artworkEvidence.reentryWriteTicks==artworkEvidence.firstWriteTicks;
                var differentSelection=new GlitterLevelSave{completionSkin="shimmer",completionVariant="single"};artworkEvidence.mappingPreferred=app.ArtworkCache.ResolveStyle(app.Levels[10],differentSelection).Skin=="yarn";captureQueue.Enqueue("reentered-yarn-global-shimmer");yield return null;
            }
            else
            {artworkEvidence.legacyMarked=record.completionStyleInferred&&record.completionSkin=="gem"&&app.board.Skin=="gem";artworkEvidence.selectionKept=app.Player.skin==originalSelection;}
            artworkEvidence.renders=app.ArtworkCache.RenderCount;artworkEvidence.mainAfter=app.Player.currentLevel;artworkEvidence.coinsAfter=app.Player.coins;artworkEvidence.stockUnchanged=stock.SequenceEqual(new[]{app.Player.hints,app.Player.bombs,app.Player.magic});finishing=true;
        }
    }
}
#endif
