using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using UnityEngine;

namespace GlitterPixel
{
    // Single-worker preview cache. Session tokens and value events keep it independent of any view.
    public sealed class GlitterGalleryPreviewLoader
    {
        public sealed class Item
        {
            public int Index;public GlitterLevel Level;public string Source,Key;public bool Completed,Visible;
            internal GlitterArtworkCache.GalleryFiles files;
        }
        sealed class Value {public string Key,Id,Status;public Texture2D Texture;public int Bytes;public long Last;public bool Source;}
        sealed class Work {public Item item;public Task<GlitterGalleryPreviewImage> worker;public ResourceRequest source;public string status="unfinished";}
        readonly GlitterArtworkCache artwork;
        readonly Dictionary<string,Value> cache=new Dictionary<string,Value>();
        readonly Dictionary<string,Item> wanted=new Dictionary<string,Item>();
        readonly Dictionary<string,int> revision=new Dictionary<string,int>();
        readonly Dictionary<int,Value> delivered=new Dictionary<int,Value>();
        readonly Queue<Item> queue=new Queue<Item>();
        readonly List<Value> retired=new List<Value>();
        int session,selectionVersion;
        bool attached;
        Work active;
        long clock;
        public const int BaseBudget=16*1024*1024;
        public int UsedBytes {get;private set;}
        public int DecodeCount {get;private set;}
        public int UploadCount {get;private set;}
        public int EvictionCount {get;private set;}
        public int DiscardCount {get;private set;}
        public bool Attached=>attached;
        public int Session=>session;
        public event Action<int,int,Texture2D,string> PreviewReady;
        public event Action<int,int> PreviewEvicted;
        public event Action<int> SelectionInvalidated;
        public bool Busy=>active!=null||queue.Count>0;
        public bool Loading=>active!=null;
        public Item[] Selected=>wanted.Values.Select(Snapshot).ToArray();
        public int Budget=>Math.Max(BaseBudget,wanted.Values.Where(item=>item.Visible).Sum(item=>item.Completed?512*512*4*4/3:256*256*4));
        public GlitterGalleryPreviewLoader(GlitterArtworkCache artworkCache)=>artwork=artworkCache;
        public int Attach(){session++;attached=true;wanted.Clear();queue.Clear();delivered.Clear();return session;}
        public void Detach(int token){if(!attached||token!=session)return;attached=false;session++;wanted.Clear();queue.Clear();delivered.Clear();}
        static Item Snapshot(Item item)=>new Item{Index=item.Index,Level=item.Level,Source=item.Source,Key=item.Key,Completed=item.Completed,Visible=item.Visible,files=item.files};
        static string Identity(string path)
        {
            if(string.IsNullOrEmpty(path)||!File.Exists(path))return "0:-1";
            var file=new FileInfo(path);return new DateTimeOffset(file.LastWriteTimeUtc).ToUnixTimeSeconds()+":"+file.Length;
        }
        string Key(Item item)
        {
            if(!item.Completed)return "source:"+item.Source;
            item.files=artwork.DescribeGallery(item.Level);revision.TryGetValue(item.Level.level_id,out int version);
            // C# cache merges the original cover marker into mapping.json (cover_version).
            return item.Level.level_id+"|"+item.Source+"|"+version+"|"+Identity(item.files.Cover)+"|"+Identity(item.files.Completion)+"|"+Identity(item.files.Mapping);
        }
        public void Select(int token,IEnumerable<Item> items)
        {
            if(!attached||token!=session)return;int selection=++selectionVersion;wanted.Clear();queue.Clear();
            foreach(var request in items){var item=Snapshot(request);item.Key=Key(item);wanted[item.Key]=item;}
            foreach(var pair in delivered.ToArray())
            {
                if(!delivered.TryGetValue(pair.Key,out var current)||!ReferenceEquals(current,pair.Value))continue;
                if(wanted.TryGetValue(pair.Value.Key,out var item)&&item.Index==pair.Key)continue;
                delivered.Remove(pair.Key);PreviewEvicted?.Invoke(session,pair.Key);
                if(selection!=selectionVersion||!attached||token!=session)return;
            }
            foreach(var item in wanted.Values.ToArray())
            {
                if(cache.TryGetValue(item.Key,out var value)){value.Last=++clock;Deliver(item,value);}
                else if(active==null||active.item.Key!=item.Key)queue.Enqueue(item);
                if(selection!=selectionVersion||!attached||token!=session)return;
            }
            Trim(0);
        }
        bool Trim(int incoming)
        {
            while(UsedBytes+incoming>Budget)
            {
                string victim=null;long oldest=long.MaxValue;
                foreach(var pair in cache)
                {if(wanted.TryGetValue(pair.Key,out var selected)&&selected.Visible)continue;if(pair.Value.Last<oldest){oldest=pair.Value.Last;victim=pair.Key;}}
                if(victim==null)return false;var value=cache[victim];cache.Remove(victim);UsedBytes-=value.Bytes;EvictionCount++;EvictDelivery(value);retired.Add(value);
            }
            return true;
        }
        void Deliver(Item item,Value value)
        {if(attached&&wanted.TryGetValue(item.Key,out var selected)&&selected.Index==item.Index){delivered[item.Index]=value;PreviewReady?.Invoke(session,item.Index,value.Texture,value.Status);}}
        void EvictDelivery(Value value)
        {
            if(!attached)return;
            foreach(var pair in delivered.Where(pair=>ReferenceEquals(pair.Value,value)).ToArray())
            {
                if(!delivered.TryGetValue(pair.Key,out var current)||!ReferenceEquals(current,value))continue;
                delivered.Remove(pair.Key);PreviewEvicted?.Invoke(session,pair.Key);
            }
        }
        static GlitterGalleryPreviewImage Read(Item item)
        {
            if(!item.files.Ready)return null;
            try
            {
                GlitterGalleryPng.Decode(File.ReadAllBytes(item.files.Completion),1024);
                var pixels=GlitterGalleryPng.Decode(File.ReadAllBytes(item.files.Cover),512);
                return GlitterGalleryPreviewImage.Prepare(pixels,512,512,512);
            }
            catch(IOException){return null;}
            catch(InvalidDataException){return null;}
            catch(UnauthorizedAccessException){return null;}
        }
        void StartSource()=>active.source=Resources.LoadAsync<Texture2D>(GlitterAssets.Root+active.item.Source);
        void Publish(GlitterGalleryPreviewImage image,Texture2D source=null)
        {
            var work=active;active=null;var item=work.item;
            if(!attached||!wanted.TryGetValue(item.Key,out var selected)||Key(selected)!=item.Key)
            {DiscardCount++;if(source!=null)retired.Add(new Value{Texture=source,Source=true});if(attached)SelectionInvalidated?.Invoke(session);return;}
            if(image==null&&source==null)return;int bytes=image!=null?image.UnityData.Length:source.width*source.height*4;
            if(!Trim(bytes)){if(source!=null)retired.Add(new Value{Texture=source,Source=true});return;}
            // Eviction callbacks can synchronously select another set of recycled cards.
            if(!attached||!wanted.TryGetValue(item.Key,out selected)||Key(selected)!=item.Key)
            {DiscardCount++;if(source!=null)retired.Add(new Value{Texture=source,Source=true});return;}
            Texture2D texture=source;
            if(image!=null)texture=image.CreateTexture("Gallery "+item.Level.level_id);
            UploadCount++;var value=new Value{Key=item.Key,Id=selected.Level.level_id,Texture=texture,Bytes=bytes,Last=++clock,Status=work.status,Source=source!=null};cache[item.Key]=value;UsedBytes+=bytes;Deliver(selected,value);
        }
        public void Tick()
        {
            ReleaseRetired();
            if(active!=null)
            {
                if(active.worker!=null)
                {
                    if(!active.worker.IsCompleted)return;DecodeCount++;var worker=active.worker;active.worker=null;active.status="stale";
                    if(worker.IsFaulted)Debug.LogException(worker.Exception.GetBaseException());
                    else if(worker.Result!=null){active.status="ready";Publish(worker.Result);return;}
                    if(!wanted.ContainsKey(active.item.Key)){active=null;DiscardCount++;}else StartSource();return;
                }
                if(!active.source.isDone)return;Publish(null,active.source.asset as Texture2D);return;
            }
            while(queue.Count>0)
            {
                var queued=queue.Dequeue();if(!wanted.TryGetValue(queued.Key,out var item))continue;
                // A synchronous callback may have queued an item that Publish has since cached.
                if(cache.TryGetValue(item.Key,out var value)){value.Last=++clock;Deliver(item,value);return;}
                active=new Work{item=item};
                if(!item.Completed)StartSource();else active.worker=Task.Run(()=>Read(item));return;
            }
        }
        public void Invalidate(string levelId)
        {
            revision.TryGetValue(levelId,out int old);revision[levelId]=old+1;
            foreach(var key in cache.Where(pair=>pair.Value.Id==levelId).Select(pair=>pair.Key).ToArray())
            {if(!cache.TryGetValue(key,out var value))continue;cache.Remove(key);UsedBytes-=value.Bytes;EvictDelivery(value);retired.Add(value);}
        }
        public void ReleaseWhenUnused(Texture2D texture)=>retired.Add(new Value{Texture=texture});
        void ReleaseRetired()
        {
            for(int i=retired.Count-1;i>=0;i--)
            {
                var value=retired[i];if(cache.Values.Any(other=>other.Texture==value.Texture)||delivered.Values.Any(other=>other.Texture==value.Texture))continue;
                if(value.Texture!=null){if(value.Source)Resources.UnloadAsset(value.Texture);else if(Application.isPlaying)UnityEngine.Object.Destroy(value.Texture);else UnityEngine.Object.DestroyImmediate(value.Texture);}retired.RemoveAt(i);
            }
        }
        public void Dispose()
        {
            if(active!=null&&active.worker!=null)active.worker.Wait();
            if(active!=null&&active.source!=null)
            {var request=active.source;if(request.isDone){if(request.asset!=null)retired.Add(new Value{Texture=request.asset as Texture2D,Source=true});}else request.completed+=_=>{if(request.asset!=null)Resources.UnloadAsset(request.asset);};}
            active=null;queue.Clear();wanted.Clear();delivered.Clear();attached=false;session++;retired.AddRange(cache.Values);cache.Clear();UsedBytes=0;ReleaseRetired();
        }
    }
}
