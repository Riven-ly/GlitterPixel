using System;
using System.Threading.Tasks;

namespace GlitterPixel
{
    public sealed class GlitterProgressPayload
    {
        public string Directory,LevelId;public int Width,Height,SkinRevision;public byte[] Bits;public int[] Order;public bool Completed;
    }
    // Original one active worker plus only the latest waiting payload; no mutable gameplay objects on worker.
    public sealed class GlitterProgressSaveQueue
    {
        Task<GlitterProgressSnapshot> active;
        GlitterProgressPayload activePayload,waiting;
        public int LastSavedCount {get;private set;}=-1;
        public int SavedSkinRevision {get;private set;}
        public int StartedCount {get;private set;}
        public int ReplacedWaiting {get;private set;}
        public bool Busy=>active!=null||waiting!=null;
        public bool HasWaiting=>waiting!=null;
        public GlitterProgressSnapshot LastSaved {get;private set;}
        static GlitterProgressSnapshot Write(GlitterProgressPayload payload)=>GlitterProgressSlots.Save(payload.Directory,payload.Width,payload.Height,payload.Bits,payload.Order,payload.Completed);
        void Start(GlitterProgressPayload payload){activePayload=payload;StartedCount++;active=Task.Run(()=>Write(payload));}
        void Finish()
        {
            var snapshot=active.GetAwaiter().GetResult();if(snapshot!=null){LastSaved=snapshot;LastSavedCount=activePayload.Order.Length;SavedSkinRevision=activePayload.SkinRevision;}active=null;activePayload=null;
        }
        public void Enqueue(GlitterProgressPayload payload)
        {if(active!=null){if(waiting!=null)ReplacedWaiting++;waiting=payload;}else Start(payload);}
        public void Tick()
        {if(active==null||!active.IsCompleted)return;Finish();if(waiting==null)return;var latest=waiting;waiting=null;Start(latest);}
        public bool SaveNow(GlitterProgressPayload payload,bool force=false)
        {CancelWaitingAndWait();if(!force&&LastSavedCount==payload.Order.Length&&SavedSkinRevision==payload.SkinRevision)return true;var snapshot=Write(payload);if(snapshot==null)return false;LastSaved=snapshot;LastSavedCount=payload.Order.Length;SavedSkinRevision=payload.SkinRevision;return true;}
        public void CancelWaitingAndWait(){waiting=null;if(active!=null)Finish();}
        public void Begin(){CancelWaitingAndWait();LastSaved=null;LastSavedCount=-1;SavedSkinRevision=0;}
    }
}
