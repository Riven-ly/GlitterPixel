using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace GlitterPixel
{
    // The original Gallery controller owns one upgrade worker, including while detail is closed.
    public sealed class GlitterGalleryUpgrade
    {
        sealed class RequestItem {public int index,attempt=1;public bool force;public GlitterArtworkJob job;}
        readonly GlitterGalleryView gallery;
        readonly LinkedList<RequestItem> queue=new LinkedList<RequestItem>();
        RequestItem active;
        long retryAt;
        public int Attempts {get;private set;}
        public bool Busy=>active!=null||queue.Count>0;
        public bool Running=>active!=null;
        public long RetryAt=>retryAt;
        static long Now=>(long)(Time.realtimeSinceStartupAsDouble*1000);
        public GlitterGalleryUpgrade(GlitterGalleryView view)=>gallery=view;
        public void Request(int index)
        {
            string status=gallery.cards[index].Entry.Status;if(status!="stale"&&status!="legacy")return;gallery.detail.SetLoading(true);
            if(active!=null&&active.index==index)return;foreach(var request in queue)if(request.index==index)return;
            queue.AddLast(new RequestItem{index=index});
        }
        public void Tick()
        {
            if(active!=null){if(active.job.Completed)Finish();return;}
            if(queue.Count==0||Now<retryAt)return;retryAt=0;active=queue.First.Value;queue.RemoveFirst();var entry=gallery.cards[active.index].Entry;
            var record=gallery.app.Player.Level(entry.Level);var style=gallery.app.ArtworkCache.ResolveStyle(entry.Level,record);
            string existing=gallery.app.ArtworkCache.GalleryCompletionCandidate(entry.Level,style.Skin);bool reuse=!active.force&&File.Exists(existing);
            var recipe=reuse?null:GlitterArtworkRecipe.Completed(GlitterBoard.Load(entry.Level.artwork_id));Attempts++;active.job=gallery.app.ArtworkCache.EnsureGallery(entry.Level,recipe,style.Skin);
        }
        void Finish()
        {
            var request=active;active=null;var entry=gallery.cards[request.index].Entry;
            if(request.job.Success)
            {
                gallery.app.GalleryPreviews.Invalidate(entry.Level.level_id);gallery.SchedulePreviews();var cover=gallery.app.ArtworkCache.LoadGalleryPreview(entry.Level,512);
                if(cover!=null)
                {
                    entry.Status="ready";gallery.PreviewReady(request.index,cover,"ready");gallery.app.GalleryPreviews.ReleaseWhenUnused(cover);
                    if(gallery.detail.Showing&&gallery.detail.Index==request.index){gallery.detail.SetImage(gallery.app.ArtworkCache.LoadGalleryPreview(entry.Level,1024));gallery.detail.SetLoading(false);}return;
                }
            }
            if(gallery.detail.Showing&&gallery.detail.Index==request.index&&request.attempt<2)
            {queue.AddFirst(new RequestItem{index=request.index,attempt=request.attempt+1,force=true});retryAt=Now+400;return;}
            if(gallery.detail.Showing&&gallery.detail.Index==request.index)
            {gallery.detail.SetImage(null);gallery.detail.SetLoading(false,false);gallery.detail.ShowFeedback(false,"Couldn't load. Try again.");}
        }
        public void CancelQueued(){queue.Clear();retryAt=0;}
        public void Leave()
        {CancelQueued();if(active!=null){gallery.app.ArtworkCache.Wait(active.job);active=null;}}
    }
}
