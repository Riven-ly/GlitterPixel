using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace GlitterPixel
{
    /// <summary>One artwork upgrade worker; disk work survives closing a detail presentation.</summary>
    public sealed class GlitterGalleryUpgrade
    {
        sealed class RequestItem {public int index,attempt=1;public bool force;public GlitterArtworkJob job;}
        readonly GlitterArtworkCache artwork;
        readonly GlitterPlayer player;
        readonly GlitterLevel[] levels;
        readonly LinkedList<RequestItem> queue=new LinkedList<RequestItem>();
        RequestItem active;
        long retryAt;
        public int FocusedIndex {get;set;}=-1;
        public int Attempts {get;private set;}
        public bool Busy=>active!=null||queue.Count>0;
        public bool Running=>active!=null;
        public long RetryAt=>retryAt;
        public event Action<int> Started;
        public event Action<int,bool> Finished;
        static long Now=>(long)(Time.realtimeSinceStartupAsDouble*1000);

        public GlitterGalleryUpgrade(GlitterArtworkCache artwork,GlitterPlayer player,GlitterLevel[] levels)
        {this.artwork=artwork??throw new ArgumentNullException(nameof(artwork));this.player=player??throw new ArgumentNullException(nameof(player));this.levels=levels??throw new ArgumentNullException(nameof(levels));}

        public void Request(int index,string status)
        {
            if(index<0||index>=levels.Length)throw new ArgumentOutOfRangeException(nameof(index));
            if(status!="stale"&&status!="legacy")return;
            if(active!=null&&active.index==index)return;foreach(var request in queue)if(request.index==index)return;
            queue.AddLast(new RequestItem{index=index});Started?.Invoke(index);
        }
        public void Tick()
        {
            if(active!=null){if(active.job.Completed)Finish();return;}
            if(queue.Count==0||Now<retryAt)return;retryAt=0;active=queue.First.Value;queue.RemoveFirst();var level=levels[active.index];
            var style=artwork.ResolveStyle(level,player.Level(level));string existing=artwork.GalleryCompletionCandidate(level,style.Skin);
            bool reuse=!active.force&&File.Exists(existing);var recipe=reuse?null:GlitterArtworkRecipe.Completed(GlitterBoard.Load(level.artwork_id));
            Attempts++;active.job=artwork.EnsureGallery(level,recipe,style.Skin);
        }
        void Finish()
        {
            var request=active;active=null;bool success=request.job.Success&&artwork.GalleryStatus(levels[request.index])=="ready";
            if(success){Finished?.Invoke(request.index,true);return;}
            if(FocusedIndex==request.index&&request.attempt<2)
            {queue.AddFirst(new RequestItem{index=request.index,attempt=request.attempt+1,force=true});retryAt=Now+400;return;}
            Finished?.Invoke(request.index,false);
        }
        public void CancelQueued(){queue.Clear();retryAt=0;}
        public void Leave()
        {
            FocusedIndex=-1;CancelQueued();
            // Preserve the existing guarantee that leaving the gallery commits in-flight cache work.
            if(active!=null){artwork.Wait(active.job);active=null;}
        }
    }
}
