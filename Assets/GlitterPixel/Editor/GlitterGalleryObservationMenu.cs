using System;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace GlitterPixel.Editor
{
    [InitializeOnLoad]
    public static class GlitterGalleryObservationMenu
    {
        static GlitterGalleryObservationMenu(){EditorApplication.playModeStateChanged+=OnPlayMode;}
        [MenuItem("Glitter Pixel/Observe 20 Gallery list")]
        public static void Observe()
        {
            if(EditorApplication.isPlaying)throw new InvalidOperationException("Stop Play mode before observing Gallery.");
            string directory=Path.GetFullPath("work/glitter-pixel/verification/20-gallery-profile-"+DateTime.UtcNow.ToString("yyyyMMdd-HHmmssfff"));Directory.CreateDirectory(directory);string path=Path.Combine(directory,"player.json");File.Copy(GlitterPlayer.SavePath,path);
            SessionState.SetString("GlitterPixel17PreviewSave",path);SessionState.SetBool("GlitterPixel20ObserveGallery",true);EditorApplication.isPlaying=true;
        }
        [Serializable] class Profile {public string savePath;}
        [MenuItem("Glitter Pixel/Observe 20 Gallery previews ready")]
        public static void Ready()=>ObservePreviews("ready");
        [MenuItem("Glitter Pixel/Observe 20 Gallery previews broken")]
        public static void Broken()=>ObservePreviews("broken");
        [MenuItem("Glitter Pixel/Observe 20 Gallery previews cancel")]
        public static void Cancel()=>ObservePreviews("cancel");
        static void ObservePreviews(string mode)
        {
            if(EditorApplication.isPlaying)throw new InvalidOperationException("Stop Play mode before observing previews.");
            string original=JsonUtility.FromJson<Profile>(File.ReadAllText("work/glitter-pixel/verification/19-artwork-natural.json")).savePath;
            string directory=Path.GetFullPath("work/glitter-pixel/verification/20-preview-profile-"+mode+"-"+DateTime.UtcNow.ToString("yyyyMMdd-HHmmssfff"));Directory.CreateDirectory(directory);string path=Path.Combine(directory,"player.json");File.Copy(original,path);
            string source=Path.Combine(Path.GetDirectoryName(original),"Artwork");foreach(string file in Directory.EnumerateFiles(source,"*",SearchOption.AllDirectories)){string relative=Path.GetRelativePath(source,file),target=Path.Combine(directory,"Artwork",relative);Directory.CreateDirectory(Path.GetDirectoryName(target));File.Copy(file,target);}
            if(mode=="broken"){string cover=Path.Combine(directory,"Artwork/level_011/pixel_art_progress.png");var bytes=File.ReadAllBytes(cover);bytes[bytes.Length/2]^=1;File.WriteAllBytes(cover,bytes);}
            SessionState.SetString("GlitterPixel17PreviewSave",path);SessionState.SetString("GlitterPixel20ObservePreviews",mode);EditorApplication.isPlaying=true;
        }
        static void OnPlayMode(PlayModeStateChange state)
        {
            if(state==PlayModeStateChange.EnteredPlayMode&&SessionState.GetString("GlitterPixel20ObservePreviews","").Length>0)
            {string mode=SessionState.GetString("GlitterPixel20ObservePreviews","");SessionState.EraseString("GlitterPixel20ObservePreviews");EditorApplication.delayCall+=()=>{var app=UnityEngine.Object.FindObjectOfType<GlitterApp>();app.gameObject.AddComponent<GlitterFillObservation>().BeginGalleryPreview(app,mode);};return;}
            if(state!=PlayModeStateChange.EnteredPlayMode||!SessionState.GetBool("GlitterPixel20ObserveGallery",false))return;
            SessionState.EraseBool("GlitterPixel20ObserveGallery");EditorApplication.delayCall+=()=>{var app=UnityEngine.Object.FindObjectOfType<GlitterApp>();app.gameObject.AddComponent<GlitterFillObservation>().BeginGallery(app);};
        }
    }
}
