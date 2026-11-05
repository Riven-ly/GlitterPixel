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
        [Serializable] class GalleryLifecycleEvidence
        {
            public string scope,mode,savePath,error;public bool savingWhenClosed,reopened,feedbackOnReopened,savingWhenLeft,savedAfterLeave,noStaleFeedback,fullFiles,temporaryClean,homeToGallery,detailOpened,detailToList,listToHome,loadedCurrent,loadedOrder,selectedSkinKept,noOldOverlay,mainUnchanged,coinsUnchanged,stockUnchanged;
            public int beforeMain,afterMain,beforeCoins,afterCoins,playRequests;public string[] exported,screenshots;public List<GalleryDetailSample> poses=new List<GalleryDetailSample>();
        }
        GalleryLifecycleEvidence galleryLifecycleEvidence;EventSystem galleryLifecycleEvents;bool galleryLifecycleEventsEnabled;
        public void BeginGalleryLifecycle(GlitterApp owner,string mode)
        {app=owner;galleryLifecycleEvidence=new GalleryLifecycleEvidence{mode=mode,savePath=GlitterPlayer.SavePath,scope=mode=="actions"?"20.5 real in-flight exports: close/reopen within same Gallery controller retains original callback; leaving Gallery ends controller UI callbacks, while platform export already started completes. Copied genuine completed profile, no forced delays or qualifications.":"20.6 current Home->Gallery->independent detail->list->Home->Play transition only. Reuses current copied profile after 20.5; no replay of scoring/fill/coin/renderer test suites. Editor UI callbacks, not Android physical UI."};Application.logMessageReceived+=GalleryLifecycleLog;app.HomePlayRequestedObserved+=GalleryLifecyclePlay;StartCoroutine(ObserveGalleryLifecycle());}
        void GalleryLifecyclePlay()=>galleryLifecycleEvidence.playRequests++;
        void GalleryLifecycleLog(string message,string stack,LogType type)
        {if(galleryLifecycleEvidence!=null&&string.IsNullOrEmpty(galleryLifecycleEvidence.error)&&(type==LogType.Error||type==LogType.Exception)&&stack.Contains("GlitterPixel")){galleryLifecycleEvidence.error=message;StopAllCoroutines();Finish();}}
        void ReleaseGalleryLifecycleObservation()
        {Application.logMessageReceived-=GalleryLifecycleLog;if(galleryLifecycleEvents!=null)galleryLifecycleEvents.enabled=galleryLifecycleEventsEnabled;if(app!=null){app.HomePlayRequestedObserved-=GalleryLifecyclePlay;if(app.galleryView!=null)app.galleryView.scroll.ObservationInputHeld=false;}}
        IEnumerator WaitLifecycleList()
        {
            float until=Time.realtimeSinceStartup+20;yield return null;yield return null;
            while(app.GalleryPreviews.Busy||app.GalleryPreviews.Selected.Length==0||app.GalleryPreviews.Selected.Any(item=>app.galleryView.cards[item.Index].artwork.texture==null))
            {if(Time.realtimeSinceStartup>until){galleryLifecycleEvidence.error="Current lifecycle list did not finish loading.";Finish();yield break;}yield return null;}
        }
        IEnumerator ObserveGalleryLifecycle()
        {
            while(app.State==null)yield return null;var e=galleryLifecycleEvidence;var view=app.galleryView;var detail=view.detail;e.beforeMain=app.Player.currentLevel;e.beforeCoins=app.Player.coins;int[] stock={app.Player.hints,app.Player.bombs,app.Player.magic};string selected=app.Player.skin;
            galleryLifecycleEvents=EventSystem.current;galleryLifecycleEventsEnabled=galleryLifecycleEvents.enabled;galleryLifecycleEvents.enabled=false;view.scroll.ObservationInputHeld=true;StartCoroutine(Capture());
            if(e.mode=="actions")
            {
                app.OpenGallery();yield return WaitLifecycleList();if(finished)yield break;int index=view.LatestCompleted;var level=view.cards[index].Entry.Level;view.cards[index].button.onClick.Invoke();detail.save.onClick.Invoke();e.savingWhenClosed=detail.ActionBusy;detail.Close();view.cards[index].button.onClick.Invoke();e.reopened=detail.Showing&&!detail.ActionBusy;
                while(view.LastSavedPath.Length==0||!detail.feedback.gameObject.activeSelf)yield return null;e.feedbackOnReopened=detail.Showing&&detail.Index==index&&detail.feedbackText.text=="Saved to Artwork";yield return GalleryShot("save-completes-on-reopened-detail");
                long firstSeconds=long.Parse(Path.GetFileNameWithoutExtension(view.LastSavedPath).Split('_').Last());while(DateTimeOffset.UtcNow.ToUnixTimeSeconds()<=firstSeconds)yield return null;
                string folder=Path.Combine(Path.GetDirectoryName(e.savePath),"SavedArtwork");int files=Directory.GetFiles(folder,"*.png").Length;detail.save.onClick.Invoke();e.savingWhenLeft=detail.ActionBusy;detail.Close();app.SystemBack();
                float until=Time.realtimeSinceStartup+15;while(Directory.GetFiles(folder,"*.png").Length==files){if(Time.realtimeSinceStartup>until){e.error="The already-started platform export did not finish after leaving Gallery.";Finish();yield break;}yield return null;}
                yield return null;e.savedAfterLeave=app.homePage.activeSelf&&Directory.GetFiles(folder,"*.png").Length==files+1;e.noStaleFeedback=!detail.Showing&&!detail.feedback.gameObject.activeSelf;e.exported=Directory.GetFiles(folder,"*.png");var original=GlitterGalleryPng.Decode(File.ReadAllBytes(app.ArtworkCache.DescribeGallery(level).Completion),1024);e.fullFiles=e.exported.All(path=>GlitterGalleryPng.Decode(File.ReadAllBytes(path),1024).SequenceEqual(original));string temp=Path.Combine(Path.GetDirectoryName(e.savePath),"Artwork","Exports");e.temporaryClean=Directory.GetFiles(temp).Length==0;yield return GalleryShot("save-finished-with-home-kept");
            }
            else
            {
                int index=app.Player.currentLevel;int[] order=app.State.Order.ToArray();yield return GalleryShot("current-home-before-gallery");app.homeView.galleryButton.onClick.Invoke();e.homeToGallery=app.galleryPage.activeSelf&&!app.homePage.activeSelf;yield return WaitLifecycleList();if(finished)yield break;view.cards[view.LatestCompleted].button.onClick.Invoke();e.detailOpened=detail.Showing&&detail.artwork.texture!=null&&detail.artwork.texture.width==1024;while(detail.OpenAge<.3)yield return null;yield return GalleryShot("independent-detail-in-current-chain");
                detail.closeButton.GetComponent<UnityEngine.UI.Button>().onClick.Invoke();e.detailToList=app.galleryPage.activeSelf&&!detail.Showing;view.backButton.GetComponent<UnityEngine.UI.Button>().onClick.Invoke();e.listToHome=app.homePage.activeSelf&&!app.galleryPage.activeSelf;app.homeView.playButton.onClick.Invoke();while(app.homePage.activeSelf)yield return null;e.loadedCurrent=app.gamePage.activeSelf&&app.LevelIndex==index&&e.playRequests==1;e.loadedOrder=app.State.Order.SequenceEqual(order);e.selectedSkinKept=app.Player.skin==selected&&app.board.Skin==selected;e.noOldOverlay=!detail.Showing&&!app.galleryPage.activeSelf&&!app.completionPage.activeSelf&&!app.Modal;yield return GalleryShot("play-current-after-gallery-return");
            }
            e.afterMain=app.Player.currentLevel;e.afterCoins=app.Player.coins;e.mainUnchanged=e.afterMain==e.beforeMain;e.coinsUnchanged=e.afterCoins==e.beforeCoins;e.stockUnchanged=stock.SequenceEqual(new[]{app.Player.hints,app.Player.bombs,app.Player.magic});finishing=true;
        }
    }
}
#endif
