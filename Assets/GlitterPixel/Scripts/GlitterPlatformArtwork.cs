using System;
using System.IO;
using System.Threading.Tasks;
using UnityEngine;

namespace GlitterPixel
{
    public sealed class GlitterArtworkExportResult {public bool Success;public string Path="",Error="";}
    public static class GlitterPlatformArtwork
    {
        static bool savePending;
#if UNITY_ANDROID && !UNITY_EDITOR
        const string Bridge="com.localreconstruction.glitterpixel.GlitterArtworkBridge";
        [UnityEngine.Scripting.Preserve] sealed class ResultCallback : AndroidJavaProxy
        {
            readonly TaskCompletionSource<GlitterArtworkExportResult> completion;
            public ResultCallback(TaskCompletionSource<GlitterArtworkExportResult> value):base(Bridge+"$ResultCallback")=>completion=value;
            [UnityEngine.Scripting.Preserve] public void completed(bool success,string message)=>completion.TrySetResult(new GlitterArtworkExportResult{Success=success,Error=message});
        }
        static Task<bool> RequestStorage()
        {
            const string permission="android.permission.WRITE_EXTERNAL_STORAGE";if(UnityEngine.Android.Permission.HasUserAuthorizedPermission(permission))return Task.FromResult(true);var result=new TaskCompletionSource<bool>();var callbacks=new UnityEngine.Android.PermissionCallbacks();callbacks.PermissionGranted+=_=>result.TrySetResult(true);callbacks.PermissionDenied+=_=>result.TrySetResult(false);callbacks.PermissionDeniedAndDontAskAgain+=_=>result.TrySetResult(false);UnityEngine.Android.Permission.RequestUserPermission(permission,callbacks);return result.Task;
        }
#endif
        public static async Task<GlitterArtworkExportResult> Save(string source,string displayName,string profileDirectory)
        {
            if(savePending)return new GlitterArtworkExportResult();savePending=true;
            try
            {
                await Task.CompletedTask;
#if UNITY_ANDROID && !UNITY_EDITOR
                using(var version=new AndroidJavaClass("android.os.Build$VERSION"))if(version.GetStatic<int>("SDK_INT")<29&&!await RequestStorage())return new GlitterArtworkExportResult();
                using(var unity=new AndroidJavaClass("com.unity3d.player.UnityPlayer"))using(var activity=unity.GetStatic<AndroidJavaObject>("currentActivity"))using(var bridge=new AndroidJavaClass(Bridge))
                {string path=bridge.CallStatic<string>("save",activity,source,displayName);return new GlitterArtworkExportResult{Success=!string.IsNullOrEmpty(path),Path=path};}
#else
                string directory=System.IO.Path.Combine(profileDirectory,"SavedArtwork");Directory.CreateDirectory(directory);string path=System.IO.Path.Combine(directory,displayName);File.Copy(source,path,true);return new GlitterArtworkExportResult{Success=true,Path=path};
#endif
            }
            catch(IOException e){return new GlitterArtworkExportResult{Error=e.Message};}
            catch(UnauthorizedAccessException e){return new GlitterArtworkExportResult{Error=e.Message};}
#if UNITY_ANDROID && !UNITY_EDITOR
            catch(AndroidJavaException e){return new GlitterArtworkExportResult{Error=e.Message};}
#endif
            finally{savePending=false;}
        }
        public static async Task<GlitterArtworkExportResult> Share(string source,string displayName)
        {
            await Task.CompletedTask;
#if UNITY_ANDROID && !UNITY_EDITOR
            try
            {
                var completion=new TaskCompletionSource<GlitterArtworkExportResult>();var callback=new ResultCallback(completion);
                using(var unity=new AndroidJavaClass("com.unity3d.player.UnityPlayer"))using(var activity=unity.GetStatic<AndroidJavaObject>("currentActivity"))using(var bridge=new AndroidJavaClass(Bridge))bridge.CallStatic("share",activity,source,displayName,"Share Glitter Pixel Artwork",callback);
                var result=await completion.Task;GC.KeepAlive(callback);return result;
            }
            catch(AndroidJavaException e){return new GlitterArtworkExportResult{Error=e.Message};}
#else
            return new GlitterArtworkExportResult{Error="System image sharing is unavailable on this platform."};
#endif
        }
    }
}
