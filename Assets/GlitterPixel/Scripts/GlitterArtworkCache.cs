using System;
using System.Collections.Generic;
using System.IO;
using System.Threading.Tasks;
using UnityEngine;

namespace GlitterPixel
{
    public sealed class GlitterArtworkJob
    {
        public string LevelId,CompletionPath,CoverPath,Error="";
        public bool Completed,Success,FromCache;
        internal GlitterArtworkCache.Mapping mapping;
        internal GlitterArtworkRecipe recipe;
        internal Task<GlitterArtworkCache.Rendered> worker;
        internal bool gallery;
        internal GlitterArtworkCache.Mapping existingMapping;
        internal string existingCompletion;
    }
    public readonly struct GlitterCompletedStyle
    {
        public readonly string Skin,Variant;public readonly bool Inferred;
        public GlitterCompletedStyle(string skin,string variant,bool inferred){Skin=skin;Variant=variant;Inferred=inferred;}
    }
    public sealed class GlitterArtworkCache
    {
        public sealed class GalleryFiles {public string Cover,Completion,Mapping;public bool Ready;}
        [Serializable] internal sealed class Mapping
        {public int schema_version,image_version,cover_version,render_version,artwork_revision;public string level_id,artwork_id,fingerprint,skin_id;}
        internal sealed class Rendered {public byte[] completion,cover;public string error="";public bool reused;}
        readonly GlitterArtworkRenderer renderer=new GlitterArtworkRenderer();
        readonly Queue<GlitterArtworkJob> pending=new Queue<GlitterArtworkJob>();
        readonly Dictionary<string,GlitterArtworkJob> jobs=new Dictionary<string,GlitterArtworkJob>();
        GlitterArtworkJob active;
        public string Root {get;}
        public int RenderCount {get;private set;}
        public bool IsBusy=>active!=null||pending.Count>0;
        public GlitterArtworkCache(string profileDirectory)=>Root=Path.Combine(profileDirectory,"Artwork");
        public static int RenderVersion(string skin)=>skin=="yarn"?2:skin=="shimmer"?3:1;
        public static string DefaultVariant(string skin)=>skin=="yarn"?"thread":"single";
        string DirectoryFor(string level)=>Path.Combine(Root,level);
        string MappingPath(string level)=>Path.Combine(DirectoryFor(level),"mapping.json");
        string ImagePath(Mapping m)=>Path.Combine(DirectoryFor(m.level_id),m.skin_id+"_v"+m.render_version,"screenshot.png");
        string CoverPath(string level)=>Path.Combine(DirectoryFor(level),"pixel_art_progress.png");
        public void ClearProgressCover(string level)
        {
            foreach(string name in new[]{"pixel_art_progress.png","pixel_art_progress.png.tmp","pixel_art_progress.png.bak","pixel_art_progress.tmp.png","pixel_art_progress.png.cover.json","pixel_art_progress.png.cover.json.tmp","pixel_art_progress.png.generation"})
            {string path=Path.Combine(DirectoryFor(level),name);if(File.Exists(path))File.Delete(path);}
        }
        Mapping ReadMapping(GlitterLevel level, bool matchArtworkRevision = true)
        {
            string path=MappingPath(level.level_id);if(!File.Exists(path))return null;Mapping m;
            try{m=JsonUtility.FromJson<Mapping>(File.ReadAllText(path));}catch(ArgumentException){return null;}
            return m!=null&&(m.schema_version==2||m.schema_version==3)&&m.level_id==level.level_id&&m.artwork_id==level.artwork_id&&m.fingerprint==level.CacheFingerprint&&(!matchArtworkRevision||m.artwork_revision==level.artwork_revision)&&(m.image_version==3||m.image_version==4)&&(m.skin_id=="gem"||m.skin_id=="yarn"||m.skin_id=="shimmer")?m:null;
        }
        public GalleryFiles DescribeGallery(GlitterLevel level)
        {
            var mapping=ReadMapping(level);string completion=mapping!=null?ImagePath(mapping):"",cover=CoverPath(level.level_id);
            return new GalleryFiles{Cover=cover,Completion=completion,Mapping=MappingPath(level.level_id),Ready=mapping!=null&&mapping.cover_version==1&&File.Exists(completion)&&File.Exists(cover)};
        }
        static bool ValidPng(string path,int size)
        {
            if(!File.Exists(path))return false;var bytes=File.ReadAllBytes(path);byte[] signature={137,80,78,71,13,10,26,10};if(bytes.Length<24)return false;for(int i=0;i<8;i++)if(bytes[i]!=signature[i])return false;
            var image=new Texture2D(2,2,TextureFormat.RGBA32,false);bool valid=ImageConversion.LoadImage(image,bytes,true)&&image.width==size&&image.height==size;if(Application.isPlaying)UnityEngine.Object.Destroy(image);else UnityEngine.Object.DestroyImmediate(image);return valid;
        }
        public GlitterCompletedStyle ResolveStyle(GlitterLevel level,GlitterLevelSave record)
        {
            var mapping=ReadMapping(level, matchArtworkRevision:false);string mapped=mapping!=null?mapping.skin_id:"",skin=mapped.Length>0?mapped:!string.IsNullOrEmpty(record.completionSkin)?record.completionSkin:"gem";
            string variant=record.completionSkin==skin&&!string.IsNullOrEmpty(record.completionVariant)?record.completionVariant:DefaultVariant(skin);return new GlitterCompletedStyle(skin,variant,mapped.Length==0&&string.IsNullOrEmpty(record.completionSkin));
        }
        public GlitterArtworkJob Ensure(GlitterLevel level,GlitterBoard board,string skin)
        {
            string key=level.level_id+"|"+level.CacheFingerprint+"|"+level.artwork_revision+"|"+skin;var cached=ReadMapping(level);
            if(cached!=null&&cached.skin_id==skin&&cached.render_version==RenderVersion(skin)&&cached.cover_version==1&&ValidPng(ImagePath(cached),1024)&&ValidPng(CoverPath(cached.level_id),512))return new GlitterArtworkJob{LevelId=level.level_id,CompletionPath=ImagePath(cached),CoverPath=CoverPath(cached.level_id),Completed=true,Success=true,FromCache=true};
            if(jobs.TryGetValue(key,out var current)&&!current.Completed)return current;
            var mapping=new Mapping{schema_version=3,image_version=4,cover_version=1,level_id=level.level_id,artwork_id=level.artwork_id,fingerprint=level.CacheFingerprint,skin_id=skin,render_version=RenderVersion(skin),artwork_revision=level.artwork_revision};
            var job=new GlitterArtworkJob{LevelId=level.level_id,mapping=mapping,recipe=GlitterArtworkRecipe.Completed(board),CompletionPath=ImagePath(mapping),CoverPath=CoverPath(level.level_id)};jobs[key]=job;pending.Enqueue(job);StartNext();return job;
        }
        public string GalleryCompletionCandidate(GlitterLevel level,string skin)
        {
            var existing = ReadMapping(level);
            return existing != null && existing.skin_id == skin ? ImagePath(existing) : string.Empty;
        }
        public GlitterArtworkJob EnsureGallery(GlitterLevel level,GlitterArtworkRecipe recipe,string skin)
        {
            var existing=ReadMapping(level);var mapping=new Mapping{schema_version=3,image_version=4,cover_version=1,level_id=level.level_id,artwork_id=level.artwork_id,fingerprint=level.CacheFingerprint,skin_id=skin,render_version=RenderVersion(skin),artwork_revision=level.artwork_revision};
            string existingCompletion = existing != null && existing.skin_id == skin ? ImagePath(existing) : string.Empty;
            var job=new GlitterArtworkJob{LevelId=level.level_id,mapping=mapping,recipe=recipe,gallery=true,existingMapping=existing,existingCompletion=existingCompletion,CompletionPath=ImagePath(mapping),CoverPath=CoverPath(level.level_id)};pending.Enqueue(job);StartNext();return job;
        }
        Rendered RenderGallery(GlitterArtworkJob job)
        {
            if(job.existingMapping!=null&&File.Exists(job.existingCompletion))
            {
                try
                {
                    var image=GlitterGalleryPng.Decode(File.ReadAllBytes(job.existingCompletion),1024);var cover=GlitterArtworkResampler.Resize(image,1024,1024,512,512);
                    return new Rendered{cover=GlitterArtworkRenderer.EncodePng(cover,512,512),reused=true};
                }
                catch(IOException e){if(job.recipe==null)return new Rendered{error=e.Message};}
                catch(InvalidDataException e){if(job.recipe==null)return new Rendered{error=e.Message};}
                catch(UnauthorizedAccessException e){if(job.recipe==null)return new Rendered{error=e.Message};}
            }
            if(job.recipe==null)return new Rendered{error="The existing completed artwork could not be reused."};
            return RenderRecipe(job);
        }
        Rendered RenderRecipe(GlitterArtworkJob job)
        {
            var image=renderer.Render(job.recipe,job.mapping.skin_id);var cover=GlitterArtworkResampler.Resize(image,1024,1024,512,512);
            return new Rendered{completion=GlitterArtworkRenderer.EncodePng(image,1024,1024),cover=GlitterArtworkRenderer.EncodePng(cover,512,512)};
        }
        public string GalleryStatus(GlitterLevel level)
        {
            var files=DescribeGallery(level);if(!files.Ready)return "stale";
            try{GlitterGalleryPng.Decode(File.ReadAllBytes(files.Completion),1024);GlitterGalleryPng.Decode(File.ReadAllBytes(files.Cover),512);return "ready";}
            catch(IOException){return "stale";}catch(InvalidDataException){return "stale";}catch(UnauthorizedAccessException){return "stale";}
        }
        public Texture2D LoadGalleryPreview(GlitterLevel level,int edge)
        {
            var files=DescribeGallery(level);if(!files.Ready)return null;
            try
            {string path=edge>512?files.Completion:files.Cover;int side=edge>512?1024:512;var raw=GlitterGalleryPng.Decode(File.ReadAllBytes(path),side);return GlitterGalleryPreviewImage.Prepare(raw,side,side,edge).CreateTexture("Gallery detail "+level.level_id);}
            catch(IOException){return null;}catch(InvalidDataException){return null;}catch(UnauthorizedAccessException){return null;}
        }
        void StartNext()
        {
            if(active!=null||pending.Count==0)return;active=pending.Dequeue();var job=active;if(!job.gallery)RenderCount++;job.worker=Task.Run(()=>job.gallery?RenderGallery(job):RenderRecipe(job));
        }
        static void CommitFile(string path,byte[] bytes,int imageSize=0)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(path));string temporary=path+".tmp",backup=path+".bak";File.WriteAllBytes(temporary,bytes);if(imageSize>0&&!ValidPng(temporary,imageSize))throw new IOException("Artwork temporary PNG validation failed: "+path);
            bool previous=File.Exists(path);if(previous)File.Replace(temporary,path,backup);else File.Move(temporary,path);
            if(imageSize>0&&!ValidPng(path,imageSize)){if(previous)File.Copy(backup,path,true);else File.Delete(path);throw new IOException("Artwork committed PNG validation failed: "+path);}if(File.Exists(backup))File.Delete(backup);
        }
        void CompleteActive()
        {
            var job=active;if(job.worker.IsFaulted){job.Error=job.worker.Exception.GetBaseException().Message;Debug.LogException(job.worker.Exception.GetBaseException());}
            else
            {
                try
                {
                    var result=job.worker.Result;
                    if(result.error.Length>0)job.Error=result.error;
                    else
                    {
                        if(result.reused){job.mapping=job.existingMapping;job.mapping.cover_version=1;job.CompletionPath=job.existingCompletion;}
                        else{if(job.gallery)RenderCount++;CommitFile(job.CompletionPath,result.completion,1024);}
                        CommitFile(job.CoverPath,result.cover,512);CommitFile(MappingPath(job.LevelId),System.Text.Encoding.UTF8.GetBytes(JsonUtility.ToJson(job.mapping,true)));job.Success=true;
                    }
                }
                catch(IOException e){job.Error=e.Message;}
                catch(UnauthorizedAccessException e){job.Error=e.Message;}
            }
            job.recipe=null;job.worker=null;job.Completed=true;active=null;
        }
        public void Tick(){if(active!=null&&active.worker.IsCompleted)CompleteActive();StartNext();}
        public void Wait(GlitterArtworkJob job)
        {while(!job.Completed){StartNext();try{active.worker.Wait();}catch(AggregateException){}CompleteActive();}}
        public void Finish(){if(active==null)return;try{active.worker.Wait();}catch(AggregateException){}CompleteActive();pending.Clear();}
    }
}
