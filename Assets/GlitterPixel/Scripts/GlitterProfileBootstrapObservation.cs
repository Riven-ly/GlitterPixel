#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEngine.EventSystems;

namespace GlitterPixel
{
    public sealed partial class GlitterFillObservation
    {
        [Serializable] class ProfileBootstrapSample
        {public string name,skin,preview,board,gemVariant,pending,entry;public bool owners,home,game,gallery;public int index,count,version;}
        [Serializable] class ProfileBootstrapEvidence
        {
            public string scope="21.2 actual App on copied genuine current profile; copied main intentionally broken, backup exact user bytes. Normal launch API/Home/Play/manual-skin/Gallery callbacks. No player qualification/amount/order assigned; not standalone OS argument/Android launch, original private DB migration or full transaction/clock proof.",savePath,error;
            public bool recovered,homeEntry,ownsGameplay,deferred,lastPending,releaseKeepsPending,acquireApplies,manualClears,gemVariantKept,galleryRefresh,homeRefresh,playedYarn,savedV2,mainUnchanged,coinsUnchanged,stockUnchanged,orderUnchanged;
            public int beforeMain,afterMain,beforeCoins,afterCoins;public List<ProfileBootstrapSample> poses=new List<ProfileBootstrapSample>();public string[] screenshots;
        }
        ProfileBootstrapEvidence profileBootstrapEvidence;EventSystem profileBootstrapEvents;bool profileBootstrapEventsEnabled;
        public void BeginProfileBootstrap(GlitterApp owner)
        {app=owner;profileBootstrapEvidence=new ProfileBootstrapEvidence{savePath=GlitterPlayer.SavePath};itemId="21.2";Application.logMessageReceived+=ProfileBootstrapLog;StartCoroutine(ObserveProfileBootstrap());}
        void ProfileBootstrapLog(string message,string stack,LogType type)
        {if(profileBootstrapEvidence!=null&&string.IsNullOrEmpty(profileBootstrapEvidence.error)&&(type==LogType.Error||type==LogType.Exception)&&stack.Contains("GlitterPixel")){profileBootstrapEvidence.error=message;StopAllCoroutines();Finish();}}
        void ReleaseProfileBootstrapObservation()
        {Application.logMessageReceived-=ProfileBootstrapLog;if(profileBootstrapEvents!=null)profileBootstrapEvents.enabled=profileBootstrapEventsEnabled;if(app!=null&&app.galleryView!=null)app.galleryView.scroll.ObservationInputHeld=false;}
        ProfileBootstrapSample ProfileBootstrapNow(string name)
        {return new ProfileBootstrapSample{name=name,skin=app.Player.skin,preview=app.homeView.preview.Skin,board=app.board.Skin,gemVariant=app.Player.gemVariant,pending=app.LaunchEntries.PendingEntryId,entry=app.LaunchEntries.CurrentEntryId,owners=app.LaunchEntries.HasOwners,home=app.homePage.activeSelf,game=app.gamePage.activeSelf,gallery=app.galleryPage.activeSelf,index=app.LevelIndex,count=app.State.Count,version=app.Player.version};}
        IEnumerator ObserveProfileBootstrap()
        {
            while(app.State==null)yield return null;var e=profileBootstrapEvidence;e.beforeMain=app.Player.currentLevel;e.beforeCoins=app.Player.coins;int[] order=app.State.Order.ToArray(),stock={app.Player.hints,app.Player.bombs,app.Player.magic};
            profileBootstrapEvents=EventSystem.current;profileBootstrapEventsEnabled=profileBootstrapEvents.enabled;profileBootstrapEvents.enabled=false;app.galleryView.scroll.ObservationInputHeld=true;StartCoroutine(Capture());
            e.recovered=app.Player.LoadedFromBackup&&app.Player.LoadedSchemaVersion==1&&app.homePage.activeSelf;app.ApplyLaunchEntry("gem_multiline");e.homeEntry=app.homePage.activeSelf&&!app.LaunchEntries.HasOwners&&app.Player.skin=="gem"&&app.Player.gemVariant=="multiline"&&app.homeView.preview.Skin=="gem";yield return GalleryShot("recovered-profile-gem-multiple-home");
            app.PlayCurrent();while(app.homePage.activeSelf)yield return null;e.ownsGameplay=app.gamePage.activeSelf&&app.LaunchEntries.HasOwners&&app.board.Skin=="gem";
            app.ApplyLaunchEntry("yarn");e.deferred=app.Player.skin=="gem"&&app.board.Skin=="gem"&&app.LaunchEntries.PendingEntryId=="yarn";app.ApplyLaunchEntry("shimmer");e.lastPending=app.LaunchEntries.PendingEntryId=="shimmer"&&app.Player.skin=="gem";
            app.ShowHome();e.releaseKeepsPending=!app.LaunchEntries.HasOwners&&app.LaunchEntries.PendingEntryId=="shimmer"&&app.Player.skin=="gem";app.PlayCurrent();while(app.homePage.activeSelf)yield return null;e.acquireApplies=app.LaunchEntries.HasOwners&&app.Player.skin=="shimmer"&&app.board.Skin=="shimmer"&&app.LaunchEntries.PendingEntryId=="";e.gemVariantKept=app.Player.gemVariant=="multiline";yield return GalleryShot("next-acquire-applies-last-entry");
            app.ApplyLaunchEntry("yarn");app.UseGem();while(app.SkinSwitching)yield return null;e.manualClears=app.Player.skin=="gem"&&app.LaunchEntries.PendingEntryId=="";e.gemVariantKept&=app.Player.gemVariant=="multiline";
            app.ShowHome();app.OpenGallery();yield return null;app.ApplyLaunchEntry("yarn");e.galleryRefresh=app.galleryPage.activeSelf&&app.galleryView.Ready&&!app.galleryView.detail.Showing&&!app.LaunchEntries.HasOwners&&app.Player.skin=="yarn"&&app.LaunchEntries.PendingEntryId=="";
            float until=Time.realtimeSinceStartup+20;yield return null;yield return null;while(app.GalleryPreviews.Busy){if(Time.realtimeSinceStartup>until){e.error="Gallery did not finish the entry reload.";Finish();yield break;}yield return null;}yield return GalleryShot("gallery-reloaded-for-yarn-entry");
            app.ShowHome();e.homeRefresh=app.homeView.preview.Skin=="yarn";app.PlayCurrent();while(app.homePage.activeSelf)yield return null;e.playedYarn=app.Player.skin=="yarn"&&app.board.Skin=="yarn"&&app.LaunchEntries.HasOwners;yield return GalleryShot("saved-current-order-with-yarn-entry");
            app.SaveProgress();var reread=GlitterPlayer.Load(app.Config,e.savePath);e.savedV2=reread.version==2&&reread.skin=="yarn"&&reread.gemVariant=="multiline";e.afterMain=app.Player.currentLevel;e.afterCoins=app.Player.coins;e.mainUnchanged=e.afterMain==e.beforeMain;e.coinsUnchanged=e.afterCoins==e.beforeCoins;e.stockUnchanged=stock.SequenceEqual(new[]{app.Player.hints,app.Player.bombs,app.Player.magic});e.orderUnchanged=app.State.Order.SequenceEqual(order);finishing=true;
        }
    }
}
#endif
