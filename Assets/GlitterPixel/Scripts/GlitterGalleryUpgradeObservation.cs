#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using UnityEngine;
using UnityEngine.EventSystems;

namespace GlitterPixel
{
    public sealed partial class GlitterFillObservation
    {
        [Serializable] class GalleryOriginalArtwork {public string completionPath,coverPath;}
        [Serializable] class GalleryUpgradeEvidence
        {
            public string scope="20.5 owned Artwork failures in copied genuine completed profile: cover/full PNG corruption or an empty directory at the copied temporary cover path. UI callbacks and actual worker/I/O; no player qualification/bitmap/currency assigned. Not private-data migration or Android raster validation.",mode,savePath,error,styleWithoutHistory;
            public bool loadingState,closedWhileActive,finishedAfterClose,previewUpdated,fullPreserved,coverMatches,firstFailureWait,retryDelay,secondAttempt,regenerated,missingGeneratedOnce,readyImage,closedRetryCanceled,retryVisible,failedActionsHidden,manualRetry,leaveSaved,noStaleUi,mainUnchanged,coinsUnchanged,stockUnchanged;
            public int beforeMain,afterMain,beforeCoins,afterCoins,attempts,renders;public long retryAt,secondStart;public List<GalleryDetailSample> poses=new List<GalleryDetailSample>();public string[] screenshots;
        }
        GalleryUpgradeEvidence galleryUpgradeEvidence;EventSystem galleryUpgradeEvents;bool galleryUpgradeEventsEnabled;
        public void BeginGalleryUpgrade(GlitterApp owner,string mode)
        {app=owner;galleryUpgradeEvidence=new GalleryUpgradeEvidence{mode=mode,savePath=GlitterPlayer.SavePath};itemId="20.5";Application.logMessageReceived+=GalleryUpgradeLog;StartCoroutine(ObserveGalleryUpgrade());}
        void GalleryUpgradeLog(string message,string stack,LogType type)
        {if(galleryUpgradeEvidence!=null&&string.IsNullOrEmpty(galleryUpgradeEvidence.error)&&(type==LogType.Error||type==LogType.Exception)&&stack.Contains("GlitterPixel")){galleryUpgradeEvidence.error=message;StopAllCoroutines();Finish();}}
        void ReleaseGalleryUpgradeObservation()
        {Application.logMessageReceived-=GalleryUpgradeLog;if(galleryUpgradeEvents!=null)galleryUpgradeEvents.enabled=galleryUpgradeEventsEnabled;if(app!=null&&app.galleryView!=null)app.galleryView.scroll.ObservationInputHeld=false;}
        IEnumerator WaitUpgradeList()
        {
            float until=Time.realtimeSinceStartup+20;yield return null;yield return null;
            while(app.GalleryPreviews.Busy||app.GalleryPreviews.Selected.Length==0||app.GalleryPreviews.Selected.Any(item=>app.galleryView.cards[item.Index].artwork.texture==null))
            {if(Time.realtimeSinceStartup>until){galleryUpgradeEvidence.error="Current upgrade list did not finish loading.";Finish();yield break;}yield return null;}
        }
        static string GalleryHash(string path){using(var hash=SHA256.Create())return BitConverter.ToString(hash.ComputeHash(File.ReadAllBytes(path))).Replace("-","");}
        static void BreakCopiedGalleryPng(string path){var bytes=File.ReadAllBytes(path);bytes[bytes.Length/2]^=1;File.WriteAllBytes(path,bytes);}
        IEnumerator ObserveGalleryUpgrade()
        {
            while(app.State==null)yield return null;var e=galleryUpgradeEvidence;var view=app.galleryView;var detail=view.detail;var upgrade=view.Upgrades;
            e.beforeMain=app.Player.currentLevel;e.beforeCoins=app.Player.coins;int[] stock={app.Player.hints,app.Player.bombs,app.Player.magic};int renders=app.ArtworkCache.RenderCount;
            galleryUpgradeEvents=EventSystem.current;galleryUpgradeEventsEnabled=galleryUpgradeEvents.enabled;galleryUpgradeEvents.enabled=false;view.scroll.ObservationInputHeld=true;
            app.ShowHome();app.OpenGallery();yield return WaitUpgradeList();if(finished)yield break;StartCoroutine(Capture());int index=view.LatestCompleted;var level=view.cards[index].Entry.Level;var files=app.ArtworkCache.DescribeGallery(level);
            var original=JsonUtility.FromJson<GalleryOriginalArtwork>(File.ReadAllText("work/glitter-pixel/verification/19-artwork-natural.json"));var expectedFull=GlitterGalleryPng.Decode(File.ReadAllBytes(original.completionPath),1024);var expectedCover=GlitterGalleryPng.Decode(File.ReadAllBytes(original.coverPath),512);string initialFull=GalleryHash(files.Completion);
            e.styleWithoutHistory=app.ArtworkCache.ResolveStyle(level,new GlitterLevelSave()).Skin;
            view.cards[index].button.onClick.Invoke();e.loadingState=detail.Showing&&detail.Loading&&!detail.ActionsVisible&&!detail.retry.gameObject.activeSelf&&detail.artwork.texture==null;
            if(e.mode=="cover")
            {
                while(!upgrade.Running)yield return null;e.closedWhileActive=upgrade.Running;detail.Close();while(upgrade.Busy)yield return null;
                e.finishedAfterClose=!detail.Showing&&app.galleryPage.activeSelf&&view.cards[index].Entry.Status=="ready";yield return WaitUpgradeList();if(finished)yield break;e.previewUpdated=view.cards[index].artwork.texture!=null&&view.cards[index].artwork.texture.width==512;
                e.fullPreserved=GalleryHash(files.Completion)==initialFull;e.coverMatches=GlitterGalleryPng.Decode(File.ReadAllBytes(files.Cover),512).SequenceEqual(expectedCover);view.cards[index].button.onClick.Invoke();e.readyImage=detail.Showing&&!detail.Loading&&detail.artwork.texture!=null&&detail.artwork.texture.width==1024;yield return GalleryShot("repaired-cover-reopened-detail");detail.Close();
                // One more outstanding cover job exercises the controller's leave-and-wait path.
                BreakCopiedGalleryPng(files.Cover);app.GalleryPreviews.Invalidate(level.level_id);view.SchedulePreviews();yield return WaitUpgradeList();if(finished)yield break;view.cards[index].button.onClick.Invoke();while(!upgrade.Running)yield return null;detail.Close();app.SystemBack();
                e.leaveSaved=app.homePage.activeSelf&&!upgrade.Busy&&app.ArtworkCache.GalleryStatus(level)=="ready";e.noStaleUi=!detail.Showing&&!app.galleryPage.activeSelf;yield return GalleryShot("leave-waits-for-outstanding-cover");
            }
            else if(e.mode=="full")
            {
                while(upgrade.RetryAt==0)yield return null;e.retryAt=upgrade.RetryAt;e.firstFailureWait=upgrade.Attempts==1&&detail.Loading&&!detail.retry.gameObject.activeSelf;yield return GalleryShot("corrupt-full-first-failure-wait");
                while(upgrade.Attempts<2)yield return null;e.secondStart=(long)(Time.realtimeSinceStartupAsDouble*1000);e.retryDelay=e.secondStart>=e.retryAt;while(upgrade.Busy)yield return null;
                e.secondAttempt=upgrade.Attempts==2;e.regenerated=app.ArtworkCache.RenderCount-renders==1&&GlitterGalleryPng.Decode(File.ReadAllBytes(app.ArtworkCache.DescribeGallery(level).Completion),1024).SequenceEqual(expectedFull);e.readyImage=detail.Showing&&!detail.Loading&&detail.ActionsVisible&&detail.artwork.texture!=null;e.coverMatches=GlitterGalleryPng.Decode(File.ReadAllBytes(files.Cover),512).SequenceEqual(expectedCover);yield return GalleryShot("second-attempt-frozen-yarn-ready");detail.Close();
                // Missing files use a recipe immediately; retain the same genuine completed record.
                var missing=app.ArtworkCache.DescribeGallery(level);File.Delete(missing.Completion);File.Delete(missing.Cover);File.Delete(missing.Mapping);int attempts=upgrade.Attempts;view.cards[index].button.onClick.Invoke();while(upgrade.Busy)yield return null;
                e.missingGeneratedOnce=upgrade.Attempts-attempts==1&&app.ArtworkCache.RenderCount-renders==2&&detail.Showing&&!detail.Loading&&GlitterGalleryPng.Decode(File.ReadAllBytes(app.ArtworkCache.DescribeGallery(level).Completion),1024).SequenceEqual(expectedFull);yield return GalleryShot("missing-cache-first-attempt-ready");
            }
            else
            {
                while(upgrade.RetryAt==0)yield return null;int attempts=upgrade.Attempts;yield return GalleryShot("cover-write-failure-retry-wait");detail.Close();yield return new WaitForSecondsRealtime(.45f);e.closedRetryCanceled=upgrade.Attempts==attempts&&!upgrade.Busy&&upgrade.RetryAt==0;
                view.cards[index].button.onClick.Invoke();while(upgrade.Busy)yield return null;e.secondAttempt=upgrade.Attempts-attempts==2;e.retryVisible=detail.Showing&&detail.retry.gameObject.activeSelf&&detail.feedbackText.text=="Couldn't load. Try again.";e.failedActionsHidden=!detail.Loading&&!detail.ActionsVisible&&detail.artwork.texture==null;yield return GalleryShot("two-failures-visible-retry");
                Directory.Delete(files.Cover+".tmp");attempts=upgrade.Attempts;detail.retry.onClick.Invoke();while(upgrade.Busy)yield return null;e.manualRetry=upgrade.Attempts-attempts==1&&!detail.Loading&&detail.ActionsVisible&&!detail.retry.gameObject.activeSelf&&detail.artwork.texture!=null;e.fullPreserved=GalleryHash(files.Completion)==initialFull;e.coverMatches=GlitterGalleryPng.Decode(File.ReadAllBytes(files.Cover),512).SequenceEqual(expectedCover);yield return GalleryShot("manual-retry-cover-repaired");
            }
            e.attempts=upgrade.Attempts;e.renders=app.ArtworkCache.RenderCount-renders;e.afterMain=app.Player.currentLevel;e.afterCoins=app.Player.coins;e.mainUnchanged=e.afterMain==e.beforeMain;e.coinsUnchanged=e.afterCoins==e.beforeCoins;e.stockUnchanged=stock.SequenceEqual(new[]{app.Player.hints,app.Player.bombs,app.Player.magic});finishing=true;
        }
    }
}
#endif
