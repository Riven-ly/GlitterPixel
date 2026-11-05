using System;
using System.Collections;
using System.IO;

namespace GlitterPixel
{
    public sealed partial class GlitterApp
    {
        public string LastSavedArtworkPath {get;private set;}="";
        public string LastArtworkActionError {get;private set;}="";
#if UNITY_EDITOR
        public event Action<bool> ArtworkActionBegan;
#endif
        void BeginArtworkAction(bool saving)
        {
            if(!completionView.BeginAction(saving))return;
#if UNITY_EDITOR
            ArtworkActionBegan?.Invoke(saving);
#endif
            Click();StartCoroutine(ExportArtwork(generation,saving));
        }
        public void SaveArtwork()=>BeginArtworkAction(true);
        public void ShareArtwork()=>BeginArtworkAction(false);
        IEnumerator ExportArtwork(int token,bool saving)
        {
            var job=CurrentArtworkJob;while(!job.Completed)yield return null;if(token!=generation||!completionView.Showing)yield break;
            bool success=job.Success;LastArtworkActionError=job.Error;
            if(success)
            {
                string name=(saving?"image_":"glitter_pixel_")+DateTimeOffset.UtcNow.ToUnixTimeMilliseconds()+".png";var task=saving?GlitterPlatformArtwork.Save(job.CompletionPath,name,Path.GetDirectoryName(GlitterPlayer.SavePath)):GlitterPlatformArtwork.Share(job.CompletionPath,name);while(!task.IsCompleted)yield return null;
                if(task.IsFaulted){success=false;LastArtworkActionError=task.Exception.GetBaseException().Message;}else{success=task.Result.Success;LastArtworkActionError=task.Result.Error;if(saving&&success)LastSavedArtworkPath=task.Result.Path;}
            }
            if(token!=generation||!completionView.Showing)yield break;bool systemAlbum=!UnityEngine.Application.isEditor&&UnityEngine.Application.platform==UnityEngine.RuntimePlatform.Android;string caption=saving?(systemAlbum?"Saved to album":"Saved to Artwork"):"Choose an app to share with.";completionView.EndAction(saving,success,caption);
        }
    }
}
