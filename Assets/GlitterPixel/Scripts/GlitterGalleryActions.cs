using System;
using System.Collections;
using System.IO;
using System.Threading.Tasks;

namespace GlitterPixel
{
    public sealed partial class GlitterGalleryView
    {
        public string LastSavedPath {get;private set;}="";
        public string LastActionError {get;private set;}="";
#if UNITY_EDITOR
        public event Action<bool> DetailActionStarted;
#endif
        public void BeginDetailAction(bool saving)
        {
            if(!detail.BeginAction())return;app.Click();var level=cards[detail.Index].Entry.Level;string directory=Path.GetDirectoryName(GlitterPlayer.SavePath);int token=session;
#if UNITY_EDITOR
            DetailActionStarted?.Invoke(saving);
#endif
            var task=ExportDetail(app.ArtworkCache.DescribeGallery(level).Completion,level.level_id,saving,directory);StartCoroutine(AwaitDetailAction(task,saving,token));
        }
        static GlitterArtworkExportResult SnapshotExport(string source,string directory)
        {
            try
            {
                if(!File.Exists(source))return new GlitterArtworkExportResult{Error="Completed artwork is unavailable."};var bytes=File.ReadAllBytes(source);GlitterGalleryPng.Decode(bytes,1024);
                string folder=Path.Combine(directory,"Artwork","Exports");Directory.CreateDirectory(folder);string path=Path.Combine(folder,Guid.NewGuid().ToString("N")+".png");File.WriteAllBytes(path,bytes);return new GlitterArtworkExportResult{Success=true,Path=path};
            }
            catch(IOException e){return new GlitterArtworkExportResult{Error=e.Message};}
            catch(InvalidDataException e){return new GlitterArtworkExportResult{Error=e.Message};}
            catch(UnauthorizedAccessException e){return new GlitterArtworkExportResult{Error=e.Message};}
        }
        static async Task<GlitterArtworkExportResult> ExportDetail(string source,string id,bool saving,string directory)
        {
            var snapshot=await Task.Run(()=>SnapshotExport(source,directory));if(!snapshot.Success)return snapshot;
            try
            {
                string name=saving?"glitter_pixel_"+id+"_"+DateTimeOffset.UtcNow.ToUnixTimeSeconds()+".png":"glitter_pixel_"+id+".png";
                return saving?await GlitterPlatformArtwork.Save(snapshot.Path,name,directory):await GlitterPlatformArtwork.Share(snapshot.Path,name);
            }
            finally{File.Delete(snapshot.Path);}
        }
        IEnumerator AwaitDetailAction(Task<GlitterArtworkExportResult> task,bool saving,int token)
        {
            while(!task.IsCompleted)yield return null;if(token!=session||!Ready)yield break;bool success=!task.IsFaulted&&task.Result.Success;LastActionError=task.IsFaulted?task.Exception.GetBaseException().Message:task.Result.Error;
            if(saving&&success)LastSavedPath=task.Result.Path;bool album=!UnityEngine.Application.isEditor&&UnityEngine.Application.platform==UnityEngine.RuntimePlatform.Android;
            detail.EndAction(success,success?(saving?(album?"Saved to album":"Saved to Artwork"):"Choose an app to share with."):saving?"Couldn't save. Try again.":"Couldn't share. Try again.");
        }
    }
}
