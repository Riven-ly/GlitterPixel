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
        [Serializable] class GalleryPreviewPose
        {public string name,status,selectedSkin;public float offset;public int used,budget,decodes,uploads,evictions,loaded;public bool attached,busy,home,gallery;}
        [Serializable] class GalleryPreviewEvidence
        {
            public string scope="20.4 copied genuine 19 natural-completion profile + its frozen Artwork tree. broken alters only copied cover PNG; cancel leaves while a real loader operation is active. Memory cap uses only successive file timestamps in the copied cover until one 16MB LRU eviction. No player qualification/currency/bitmap assigned; no detail-upgrade/Android raster claim.",mode,savePath,error,targetStatus,selectedSkin;
            public bool selectedRects,visibleFirst,allLoaded,sourceFallback,unfinishedGray,readyFrozen,brokenFallback,noAutoRender,offscreenCleared,warmCache,revisionChanged,oldTextureReleased,fileIdentityChanged,budgetRespected,visibleKept,exitedDuringLoad,detached,discarded,noStaleUi,mainUnchanged,coinsUnchanged,stockUnchanged,coverBytesUnchanged;
            public int beforeMain,afterMain,beforeCoins,afterCoins,initialDecodes,initialUploads,evictions,memoryIterations,peakUsed;public int[] initialSelected;public List<GalleryPreviewPose> poses=new List<GalleryPreviewPose>();public string[] screenshots;
        }
        GalleryPreviewEvidence galleryPreviewEvidence;EventSystem galleryPreviewEvents;bool galleryPreviewEventsEnabled;
        public void BeginGalleryPreview(GlitterApp owner,string mode)
        {app=owner;galleryPreviewEvidence=new GalleryPreviewEvidence{mode=mode,savePath=GlitterPlayer.SavePath};itemId="20.4";Application.logMessageReceived+=GalleryPreviewLog;StartCoroutine(ObserveGalleryPreview());}
        void GalleryPreviewLog(string message,string stack,LogType type)
        {if(galleryPreviewEvidence!=null&&string.IsNullOrEmpty(galleryPreviewEvidence.error)&&(type==LogType.Error||type==LogType.Exception)&&stack.Contains("GlitterPixel")){galleryPreviewEvidence.error=message;StopAllCoroutines();Finish();}}
        void ReleaseGalleryPreviewObservation()
        {Application.logMessageReceived-=GalleryPreviewLog;if(galleryPreviewEvents!=null)galleryPreviewEvents.enabled=galleryPreviewEventsEnabled;if(app!=null&&app.galleryView!=null)app.galleryView.scroll.ObservationInputHeld=false;}
        GalleryPreviewPose GalleryPreviewNow(string name)
        {
            var loader=app.GalleryPreviews;return new GalleryPreviewPose{name=name,status=app.galleryView.cards[10].Entry.Status,selectedSkin=app.Player.skin,offset=app.galleryView.scroll.Offset,used=loader.UsedBytes,budget=loader.Budget,decodes=loader.DecodeCount,uploads=loader.UploadCount,evictions=loader.EvictionCount,loaded=app.galleryView.cards.Count(card=>card.artwork.texture!=null),attached=loader.Attached,busy=loader.Busy,home=app.homePage.activeSelf,gallery=app.galleryPage.activeSelf};
        }
        IEnumerator WaitGalleryPreviews()
        {
            float until=Time.realtimeSinceStartup+25;yield return null;yield return null;
            var loader=app.GalleryPreviews;
            while(loader.Busy||loader.Selected.Length==0||loader.Selected.Any(item=>app.galleryView.cards[item.Index].artwork.texture==null))
            {if(Time.realtimeSinceStartup>until){galleryPreviewEvidence.error="Current Gallery preview selection did not finish.";Finish();yield break;}yield return null;}
            galleryPreviewEvidence.peakUsed=Math.Max(galleryPreviewEvidence.peakUsed,loader.UsedBytes);
        }
        Rect GalleryClipRect(RectTransform rect)
        {var points=new Vector3[4];rect.GetWorldCorners(points);var a=app.DesignPoint(RectTransformUtility.WorldToScreenPoint(null,points[1]));var b=app.DesignPoint(RectTransformUtility.WorldToScreenPoint(null,points[3]));return new Rect(a,b-a);}
        IEnumerator ObserveGalleryPreview()
        {
            while(app.State==null)yield return null;var evidence=galleryPreviewEvidence;var view=app.galleryView;var loader=app.GalleryPreviews;
            evidence.beforeMain=app.Player.currentLevel;evidence.beforeCoins=app.Player.coins;evidence.selectedSkin=app.Player.skin;int[] stock={app.Player.hints,app.Player.bombs,app.Player.magic};int renders=app.ArtworkCache.RenderCount;
            galleryPreviewEvents=EventSystem.current;galleryPreviewEventsEnabled=galleryPreviewEvents.enabled;galleryPreviewEvents.enabled=false;view.scroll.ObservationInputHeld=true;app.ShowHome();app.OpenGallery();yield return null;yield return null;StartCoroutine(Capture());
            if(evidence.mode=="cancel")
            {
                while(!loader.Loading)yield return null;int discarded=loader.DiscardCount;evidence.exitedDuringLoad=loader.Loading;app.SystemBack();evidence.detached=!loader.Attached;
                while(loader.Busy)yield return null;evidence.discarded=loader.DiscardCount>discarded;evidence.noStaleUi=app.homePage.activeSelf&&!app.galleryPage.activeSelf&&view.cards.All(card=>card.artwork.texture==null);yield return GalleryShot("preview-load-canceled-home");
            }
            else
            {
                yield return WaitGalleryPreviews();if(finished)yield break;
                var selection=loader.Selected;evidence.initialSelected=selection.Select(item=>item.Index).ToArray();evidence.initialDecodes=loader.DecodeCount;evidence.initialUploads=loader.UploadCount;evidence.allLoaded=selection.All(item=>view.cards[item.Index].artwork.texture!=null);
                bool nearStarted=false;evidence.visibleFirst=true;foreach(var item in selection){if(!item.Visible)nearStarted=true;else if(nearStarted)evidence.visibleFirst=false;}
                Rect viewport=GalleryClipRect(view.viewport),near=Rect.MinMaxRect(viewport.xMin,viewport.yMin-338,viewport.xMax,viewport.yMax+338);var expectedVisible=new List<int>();var expectedNear=new List<int>();
                for(int i=0;i<view.cards.Length;i++){var rect=GalleryClipRect(view.cards[i].artworkClip);if(rect.Overlaps(viewport))expectedVisible.Add(i);else if(rect.Overlaps(near))expectedNear.Add(i);}expectedVisible.AddRange(expectedNear);evidence.selectedRects=evidence.initialSelected.SequenceEqual(expectedVisible);
                var target=view.cards[10];evidence.targetStatus=target.Entry.Status;var fallback=view.cards[9];var unfinished=view.cards[app.Player.currentLevel];
                evidence.sourceFallback=fallback.Entry.Completed&&fallback.Entry.Status=="stale"&&fallback.artwork.texture!=null&&fallback.artwork.texture.filterMode==FilterMode.Point&&fallback.artwork.material==GraphicDefaultMaterial();
                evidence.unfinishedGray=!unfinished.Entry.Completed&&unfinished.Entry.Status=="unfinished"&&unfinished.artwork.texture!=null&&unfinished.artwork.texture.filterMode==FilterMode.Point&&unfinished.artwork.material==view.grayMaterial;
                evidence.readyFrozen=target.Entry.Status=="ready"&&target.artwork.texture!=null&&target.artwork.texture.width==512&&target.artwork.texture.filterMode==FilterMode.Trilinear&&app.Player.skin==evidence.selectedSkin;
                evidence.brokenFallback=target.Entry.Status=="stale"&&target.artwork.texture!=null&&target.artwork.texture.filterMode==FilterMode.Point;
                yield return GalleryShot(evidence.mode=="broken"?"broken-cache-source-fallback":"frozen-yarn-and-source-previews");
                if(evidence.mode=="ready")
                {
                int[] previous=evidence.initialSelected;view.scroll.SetOffset(view.scroll.MaxOffset);yield return WaitGalleryPreviews();if(finished)yield break;evidence.offscreenCleared=previous.All(index=>view.cards[index].artwork.texture==null);yield return GalleryShot("loaded-coming-soon-bottom");
                int uploaded=loader.UploadCount;app.SystemBack();evidence.detached=!loader.Attached;app.OpenGallery();yield return WaitGalleryPreviews();if(finished)yield break;evidence.warmCache=loader.UploadCount==uploaded;yield return GalleryShot("warm-reentered-previews");
                    var old=(Texture2D)target.artwork.texture;string oldKey=loader.Selected.Single(item=>item.Index==10).Key;loader.Invalidate(target.Entry.Level.level_id);view.SchedulePreviews();yield return WaitGalleryPreviews();if(finished)yield break;
                    evidence.revisionChanged=loader.Selected.Single(item=>item.Index==10).Key!=oldKey;yield return null;yield return null;evidence.oldTextureReleased=old==null;
                    string cover=app.ArtworkCache.DescribeGallery(target.Entry.Level).Cover;var bytes=File.ReadAllBytes(cover);var time=File.GetLastWriteTimeUtc(cover);int evictions=loader.EvictionCount;string firstKey=loader.Selected.Single(item=>item.Index==10).Key;
                    while(loader.EvictionCount==evictions&&evidence.memoryIterations<12)
                    {
                        evidence.memoryIterations++;File.SetLastWriteTimeUtc(cover,time.AddSeconds(evidence.memoryIterations*2));view.SchedulePreviews();yield return WaitGalleryPreviews();if(finished)yield break;
                    }
                    evidence.fileIdentityChanged=loader.Selected.Single(item=>item.Index==10).Key!=firstKey;evidence.evictions=loader.EvictionCount-evictions;evidence.budgetRespected=evidence.evictions>0&&loader.Budget>=GlitterGalleryPreviewLoader.BaseBudget&&loader.UsedBytes<=loader.Budget;evidence.visibleKept=loader.Selected.Where(item=>item.Visible).All(item=>view.cards[item.Index].artwork.texture!=null);evidence.coverBytesUnchanged=bytes.SequenceEqual(File.ReadAllBytes(cover));yield return GalleryShot("bounded-cache-after-file-identities");
                }
            }
            evidence.noAutoRender=app.ArtworkCache.RenderCount==renders;evidence.afterMain=app.Player.currentLevel;evidence.afterCoins=app.Player.coins;evidence.mainUnchanged=evidence.afterMain==evidence.beforeMain;evidence.coinsUnchanged=evidence.afterCoins==evidence.beforeCoins;evidence.stockUnchanged=stock.SequenceEqual(new[]{app.Player.hints,app.Player.bombs,app.Player.magic});finishing=true;
        }
        static Material GraphicDefaultMaterial()=>UnityEngine.UI.Graphic.defaultGraphicMaterial;
    }
}
#endif
