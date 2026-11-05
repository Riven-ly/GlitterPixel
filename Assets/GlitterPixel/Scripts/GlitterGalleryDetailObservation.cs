#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace GlitterPixel
{
    public sealed partial class GlitterFillObservation
    {
        [Serializable] class GalleryDetailSample
        {public string name,text,status;public double enter,clock,feedbackAge;public float shade,effect,scale,feedbackAlpha,feedbackWidth;public int index,attempts;public bool showing,loading,retry,actions,busy,feedback;}
        [Serializable] class GalleryDetailEvidence
        {
            public string scope="20.5 genuine copied completed profile and frozen Artwork. Real UI callbacks/frames/CPU files in Editor; direct SystemBack callback, no Android physical gallery/share/font/raster claim.",mode,savePath,error,savedPath;
            public bool start,middle,entered,independentImage,sourceGeometry,shadeBlocks,closeButton,resetOnReopen,actionDuringEnter,sharedGate,savedFullPng,feedbackLayout,feedbackReplaced,feedbackAcrossOldEnd,feedbackFade,feedbackEnded,backClosesDetail,backReturnsHome,noAutoRender,mainUnchanged,coinsUnchanged,stockUnchanged;
            public int beforeMain,afterMain,beforeCoins,afterCoins,saves,shares;public List<GalleryDetailSample> samples=new List<GalleryDetailSample>();public List<GalleryDetailSample> poses=new List<GalleryDetailSample>();public string[] screenshots;
        }
        GalleryDetailEvidence galleryDetailEvidence;EventSystem galleryDetailEvents;bool galleryDetailEventsEnabled;
        public void BeginGalleryDetail(GlitterApp owner,string mode)
        {app=owner;galleryDetailEvidence=new GalleryDetailEvidence{mode=mode,savePath=GlitterPlayer.SavePath};itemId="20.5";Application.logMessageReceived+=GalleryDetailLog;app.galleryView.DetailActionStarted+=GalleryDetailAction;StartCoroutine(ObserveGalleryDetail());}
        void GalleryDetailAction(bool saving){if(saving)galleryDetailEvidence.saves++;else galleryDetailEvidence.shares++;}
        void GalleryDetailLog(string message,string stack,LogType type)
        {if(galleryDetailEvidence!=null&&string.IsNullOrEmpty(galleryDetailEvidence.error)&&(type==LogType.Error||type==LogType.Exception)&&stack.Contains("GlitterPixel")){galleryDetailEvidence.error=message;StopAllCoroutines();Finish();}}
        void ReleaseGalleryDetailObservation()
        {Application.logMessageReceived-=GalleryDetailLog;if(galleryDetailEvents!=null)galleryDetailEvents.enabled=galleryDetailEventsEnabled;if(app!=null&&app.galleryView!=null){app.galleryView.DetailActionStarted-=GalleryDetailAction;app.galleryView.scroll.ObservationInputHeld=false;}}
        GalleryDetailSample GalleryDetailNow(string name)
        {
            var detail=app.galleryView.detail;return new GalleryDetailSample{name=name,text=detail.feedbackText.text,status=detail.Index<0?"":app.galleryView.cards[detail.Index].Entry.Status,enter=detail.OpenAge,clock=detail.effect.Elapsed,feedbackAge=detail.FeedbackAge,shade=detail.shadeOpacity.alpha,effect=detail.effectOpacity.alpha,scale=detail.panel.localScale.x,feedbackAlpha=detail.feedbackOpacity.alpha,feedbackWidth=detail.feedback.rect.width,index=detail.Index,attempts=app.galleryView.Upgrades.Attempts,showing=detail.Showing,loading=detail.Loading,retry=detail.retry.gameObject.activeSelf,actions=detail.ActionsVisible,busy=detail.ActionBusy,feedback=detail.feedback.gameObject.activeSelf};
        }
        IEnumerator WaitDetailList()
        {
            float until=Time.realtimeSinceStartup+20;yield return null;yield return null;
            while(app.GalleryPreviews.Busy||app.GalleryPreviews.Selected.Length==0||app.GalleryPreviews.Selected.Any(item=>app.galleryView.cards[item.Index].artwork.texture==null))
            {if(Time.realtimeSinceStartup>until){galleryDetailEvidence.error="Gallery list did not finish before the detail observation.";Finish();yield break;}yield return null;}
        }
        IEnumerator ObserveGalleryDetail()
        {
            while(app.State==null)yield return null;var evidence=galleryDetailEvidence;var gallery=app.galleryView;var detail=gallery.detail;
            evidence.beforeMain=app.Player.currentLevel;evidence.beforeCoins=app.Player.coins;int[] stock={app.Player.hints,app.Player.bombs,app.Player.magic};int renders=app.ArtworkCache.RenderCount;
            galleryDetailEvents=EventSystem.current;galleryDetailEventsEnabled=galleryDetailEvents.enabled;galleryDetailEvents.enabled=false;gallery.scroll.ObservationInputHeld=true;app.ShowHome();app.OpenGallery();yield return WaitDetailList();if(finished)yield break;StartCoroutine(Capture());
            int index=gallery.LatestCompleted;var level=gallery.cards[index].Entry.Level;var state=app.State;gallery.cards[index].button.onClick.Invoke();evidence.start=detail.Showing&&detail.OpenAge==0&&Mathf.Abs(detail.panel.localScale.x-.88f)<.00001f&&detail.shadeOpacity.alpha==0&&detail.effectOpacity.alpha==0;
            evidence.independentImage=ReferenceEquals(state,app.State)&&detail.artwork.texture!=gallery.cards[index].artwork.texture&&detail.artwork.texture.width==1024&&detail.artworkClip.rect.size==new Vector2(538,538);evidence.sourceGeometry=detail.effect is GlitterGalleryDetailEffect;yield return GalleryShot("detail-enter-start");
            while(detail.OpenAge<.1)yield return null;evidence.middle=detail.OpenAge<.28&&detail.effectOpacity.alpha>0&&detail.effectOpacity.alpha<1;yield return GalleryShot("detail-enter-middle");while(detail.OpenAge<.3)yield return null;evidence.entered=Mathf.Abs(detail.panel.localScale.x-1)<.00001f&&detail.shadeOpacity.alpha==1&&detail.effectOpacity.alpha==1;yield return GalleryShot("detail-entered");
            detail.transform.Find("Shade").GetComponent<Button>().onClick.Invoke();evidence.shadeBlocks=detail.Showing;detail.closeButton.GetComponent<Button>().onClick.Invoke();evidence.closeButton=!detail.Showing&&app.galleryPage.activeSelf;gallery.cards[index].button.onClick.Invoke();evidence.resetOnReopen=detail.Showing&&detail.effect.Elapsed==0&&detail.OpenAge==0;
            evidence.actionDuringEnter=detail.OpenAge<.28&&detail.ActionsVisible;detail.save.onClick.Invoke();detail.share.onClick.Invoke();detail.save.onClick.Invoke();evidence.sharedGate=detail.ActionBusy&&evidence.saves==1&&evidence.shares==0;
            while(detail.ActionBusy)yield return null;evidence.savedPath=gallery.LastSavedPath;var saved=GlitterGalleryPng.Decode(File.ReadAllBytes(evidence.savedPath),1024);var full=GlitterGalleryPng.Decode(File.ReadAllBytes(app.ArtworkCache.DescribeGallery(level).Completion),1024);evidence.savedFullPng=saved.SequenceEqual(full);evidence.feedbackLayout=detail.feedbackText.fontSize==24&&detail.feedback.rect.width==310&&detail.feedbackPanel.shadowSize==0&&detail.feedbackPanel.borderWidth==0;yield return GalleryShot("detail-saved-feedback");
            yield return new WaitForSecondsRealtime(.25f);detail.share.onClick.Invoke();while(detail.ActionBusy)yield return null;evidence.feedbackReplaced=detail.feedbackText.text=="Couldn't share. Try again."&&detail.FeedbackAge<.1&&detail.feedbackOpacity.alpha==1;yield return GalleryShot("detail-share-failure-feedback");
            while(detail.FeedbackAge>=0&&detail.FeedbackAge<1.95)yield return null;evidence.feedbackAcrossOldEnd=detail.feedback.gameObject.activeSelf&&detail.feedbackOpacity.alpha==1;
            while(detail.FeedbackAge>=0&&detail.FeedbackAge<2.06)yield return null;evidence.feedbackFade=detail.feedback.gameObject.activeSelf&&detail.feedbackOpacity.alpha>0&&detail.feedbackOpacity.alpha<1;yield return GalleryShot("detail-feedback-linear-fade");while(detail.FeedbackAge>=0)yield return null;evidence.feedbackEnded=!detail.feedback.gameObject.activeSelf;
            app.SystemBack();evidence.backClosesDetail=!detail.Showing&&app.galleryPage.activeSelf;yield return GalleryShot("detail-back-to-list");app.SystemBack();evidence.backReturnsHome=app.homePage.activeSelf&&!app.galleryPage.activeSelf;
            evidence.noAutoRender=app.ArtworkCache.RenderCount==renders;evidence.afterMain=app.Player.currentLevel;evidence.afterCoins=app.Player.coins;evidence.mainUnchanged=evidence.afterMain==evidence.beforeMain;evidence.coinsUnchanged=evidence.afterCoins==evidence.beforeCoins;evidence.stockUnchanged=stock.SequenceEqual(new[]{app.Player.hints,app.Player.bombs,app.Player.magic});finishing=true;
        }
    }
}
#endif
