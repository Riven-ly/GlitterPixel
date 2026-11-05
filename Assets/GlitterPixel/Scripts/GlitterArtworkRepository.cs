using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine;

namespace GlitterPixel
{
    /// <summary>Focused artwork use cases. Holds domain data, request tokens and caches, never a view or panel.</summary>
    public sealed class GlitterArtworkRepository : IDisposable
    {
        readonly GlitterPlayer player;
        readonly GlitterLevel[] levels;
        readonly GlitterProgressStore progress;
        readonly GlitterArtworkCache artwork;
        readonly string profileDirectory;
        GlitterArtworkDetailSnapshot detail;
        int detailToken;
        bool galleryActive,disposed;
        public GlitterGalleryPreviewLoader GalleryPreviews {get;}
        public GlitterGalleryUpgrade Upgrades {get;}
        public int GalleryToken {get;private set;}
        public GlitterArtworkDetailSnapshot Detail=>detail;
        public string LastSavedPath {get;private set;}="";
        public string LastActionError {get;private set;}="";
        public event Action<int,Texture2D,string> GalleryPreviewReady;
        public event Action<int> GalleryPreviewEvicted;
        public event Action GalleryPreviewsInvalidated;
        public event Action<GlitterArtworkDetailSnapshot> DetailChanged;

        public GlitterArtworkRepository(GlitterPlayer player,GlitterLevel[] levels,GlitterProgressStore progress,
            GlitterArtworkCache artwork,string profileDirectory)
        {
            this.player=player??throw new ArgumentNullException(nameof(player));
            this.levels=levels??throw new ArgumentNullException(nameof(levels));
            this.progress=progress??throw new ArgumentNullException(nameof(progress));
            this.artwork=artwork??throw new ArgumentNullException(nameof(artwork));
            if(string.IsNullOrEmpty(profileDirectory))throw new ArgumentException("An explicit profile directory is required.",nameof(profileDirectory));
            this.profileDirectory=profileDirectory;
            GalleryPreviews=new GlitterGalleryPreviewLoader(artwork);
            Upgrades=new GlitterGalleryUpgrade(artwork,player,levels);
            GalleryPreviews.PreviewReady+=OnPreviewReady;
            GalleryPreviews.PreviewEvicted+=OnPreviewEvicted;
            GalleryPreviews.SelectionInvalidated+=OnSelectionInvalidated;
            Upgrades.Finished+=OnUpgradeFinished;
        }
        bool Completed(int index)
        {
            int current=Mathf.Clamp(player.currentLevel,0,Mathf.Max(0,levels.Length-1));
            return index<current||player.IsLevelCompleted(levels[index].level_id)||progress.IsMarkedCompleted(levels[index].level_id);
        }
        public GlitterGallerySnapshot BuildGallerySnapshot()
        {
            ThrowIfDisposed();
            if(!galleryActive){galleryActive=true;GalleryToken=GalleryPreviews.Attach();}
            int current=Mathf.Clamp(player.currentLevel,0,Mathf.Max(0,levels.Length-1));
            var entries=new GlitterGalleryEntry[levels.Length];
            for(int i=0;i<levels.Length;i++)entries[i]=new GlitterGalleryEntry(i,levels[i],current,Completed(i));
            return new GlitterGallerySnapshot{Entries=entries};
        }
        public void SelectPreviews(IReadOnlyList<GlitterGalleryPreviewLoader.Item> items)
        {if(!disposed&&galleryActive)GalleryPreviews.Select(GalleryToken,items);}
        void OnPreviewReady(int token,int index,Texture2D texture,string status)
        {if(galleryActive&&token==GalleryToken)GalleryPreviewReady?.Invoke(index,texture,status);}
        void OnPreviewEvicted(int token,int index)
        {if(galleryActive&&token==GalleryToken)GalleryPreviewEvicted?.Invoke(index);}
        void OnSelectionInvalidated(int token)
        {if(galleryActive&&token==GalleryToken)GalleryPreviewsInvalidated?.Invoke();}

        public GlitterArtworkDetailSnapshot OpenDetail(int index)
        {
            ThrowIfDisposed();if(index<0||index>=levels.Length)throw new ArgumentOutOfRangeException(nameof(index));
            if(!Completed(index))throw new InvalidOperationException("Only completed artwork can be opened.");
            CloseDetail();detailToken++;Upgrades.FocusedIndex=index;
            string status=artwork.GalleryStatus(levels[index]);
            var image=status=="ready"?artwork.LoadGalleryPreview(levels[index],1024):null;
            bool needsUpgrade=image==null;
            detail=new GlitterArtworkDetailSnapshot{Index=index,Image=image,Loading=needsUpgrade,ActionsAvailable=!needsUpgrade};
            if(needsUpgrade)Upgrades.Request(index,"stale");
            return detail;
        }
        public void RetryDetail()
        {
            if(disposed||detail==null||detail.ActionBusy)return;
            detail=new GlitterArtworkDetailSnapshot{Index=detail.Index,Image=detail.Image,Loading=true};
            DetailChanged?.Invoke(detail);Upgrades.FocusedIndex=detail.Index;Upgrades.Request(detail.Index,"stale");
        }
        public void CloseDetail()
        {detailToken++;DestroyImage(detail?.Image);detail=null;Upgrades.FocusedIndex=-1;Upgrades.CancelQueued();}

        void OnUpgradeFinished(int index,bool success)
        {
            if(success)
            {
                GalleryPreviews.Invalidate(levels[index].level_id);
                if(galleryActive)GalleryPreviewsInvalidated?.Invoke();
            }
            if(detail==null||detail.Index!=index)return;
            var image=success?artwork.LoadGalleryPreview(levels[index],1024):null;
            bool ready=image!=null;
            if(detail.Image!=image)DestroyImage(detail.Image);
            detail=new GlitterArtworkDetailSnapshot{Index=index,Image=image,ActionsAvailable=ready,
                Feedback=ready?null:"Couldn't load. Try again.",FeedbackSuccess=false};
            DetailChanged?.Invoke(detail);
        }
        public async Task<GlitterArtworkExportResult> ExportDetailAsync(bool saving)
        {
            ThrowIfDisposed();
            if(detail==null||detail.Loading||!detail.ActionsAvailable||detail.ActionBusy)
                return new GlitterArtworkExportResult{Error="Completed artwork is unavailable."};
            int token=detailToken,index=detail.Index;
            detail=new GlitterArtworkDetailSnapshot{Index=index,Image=detail.Image,ActionsAvailable=true,ActionBusy=true};
            DetailChanged?.Invoke(detail);
            GlitterArtworkExportResult result;
            try{result=await GlitterGalleryActions.ExportAsync(artwork.DescribeGallery(levels[index]).Completion,levels[index].level_id,saving,profileDirectory);}
            catch(Exception error){result=new GlitterArtworkExportResult{Error=error.GetBaseException().Message};}
            LastActionError=result.Error??"";if(saving&&result.Success)LastSavedPath=result.Path;
            // The platform operation may complete after navigation. Only its own active request can publish UI state.
            if(!disposed&&token==detailToken&&detail!=null&&detail.Index==index)
            {
                bool album=!Application.isEditor&&Application.platform==RuntimePlatform.Android;
                detail=new GlitterArtworkDetailSnapshot{Index=index,Image=detail.Image,ActionsAvailable=true,
                    FeedbackSuccess=result.Success,Feedback=result.Success?
                    (saving?(album?"Saved to album":"Saved to Artwork"):"Choose an app to share with."):
                    (saving?"Couldn't save. Try again.":"Couldn't share. Try again.")};
                DetailChanged?.Invoke(detail);
            }
            return result;
        }
        // The owning game session ticks the shared ArtworkCache. This repository only advances its own requests.
        public void Tick(){if(disposed)return;Upgrades.Tick();GalleryPreviews.Tick();}
        public void LeaveGallery()
        {
            CloseDetail();if(galleryActive){galleryActive=false;GalleryPreviews.Detach(GalleryToken);}Upgrades.Leave();
        }
        void ThrowIfDisposed(){if(disposed)throw new ObjectDisposedException(nameof(GlitterArtworkRepository));}
        static void DestroyImage(Texture2D image)
        {if(image){if(Application.isPlaying)UnityEngine.Object.Destroy(image);else UnityEngine.Object.DestroyImmediate(image);}}
        public void Dispose()
        {
            if(disposed)return;LeaveGallery();disposed=true;
            GalleryPreviews.PreviewReady-=OnPreviewReady;GalleryPreviews.PreviewEvicted-=OnPreviewEvicted;GalleryPreviews.SelectionInvalidated-=OnSelectionInvalidated;
            Upgrades.Finished-=OnUpgradeFinished;GalleryPreviews.Dispose();
        }
    }
}
