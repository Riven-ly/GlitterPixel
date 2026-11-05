using System;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace GlitterPixel.Editor
{
    [InitializeOnLoad]
    public static class GlitterGalleryDetailObservationMenu
    {
        [Serializable] class Profile {public string savePath;}
        static GlitterGalleryDetailObservationMenu(){EditorApplication.playModeStateChanged+=OnPlayMode;}
        [MenuItem("Glitter Pixel/Observe 20 Gallery detail cached")]
        public static void Cached()=>Observe("cached");
        [MenuItem("Glitter Pixel/Observe 20 Gallery detail cover")]
        public static void Cover()=>Observe("cover");
        [MenuItem("Glitter Pixel/Observe 20 Gallery detail full")]
        public static void Full()=>Observe("full");
        [MenuItem("Glitter Pixel/Observe 20 Gallery detail io")]
        public static void Io()=>Observe("io");
        [MenuItem("Glitter Pixel/Observe 20 Gallery detail actions lifecycle")]
        public static void Actions()=>Observe("actions");
        [MenuItem("Glitter Pixel/Observe 20 Gallery integration")]
        public static void Integration()
        {
            if(!EditorApplication.isPlaying)throw new InvalidOperationException("The current copied-profile Play session must be active for the 20.6 continuation.");
            string root=Path.GetFullPath("work/glitter-pixel/verification")+Path.DirectorySeparatorChar;if(!Path.GetFullPath(GlitterPlayer.SavePath).StartsWith(root,StringComparison.OrdinalIgnoreCase))throw new InvalidOperationException("20.6 must use the existing verification profile, not the user's save.");var app=UnityEngine.Object.FindObjectOfType<GlitterApp>();app.gameObject.AddComponent<GlitterFillObservation>().BeginGalleryLifecycle(app,"integrated");
        }
        static void Observe(string mode)
        {
            if(EditorApplication.isPlaying)throw new InvalidOperationException("Stop Play mode before observing details.");
            string original=JsonUtility.FromJson<Profile>(File.ReadAllText("work/glitter-pixel/verification/19-artwork-natural.json")).savePath;
            string directory=Path.GetFullPath("work/glitter-pixel/verification/20-detail-profile-"+mode+"-"+DateTime.UtcNow.ToString("yyyyMMdd-HHmmssfff"));Directory.CreateDirectory(directory);string path=Path.Combine(directory,"player.json");File.Copy(original,path);
            string source=Path.Combine(Path.GetDirectoryName(original),"Artwork");foreach(string file in Directory.EnumerateFiles(source,"*",SearchOption.AllDirectories)){string target=Path.Combine(directory,"Artwork",Path.GetRelativePath(source,file));Directory.CreateDirectory(Path.GetDirectoryName(target));File.Copy(file,target);}
            if(mode=="cover"||mode=="full"||mode=="io")
            {string target=Path.Combine(directory,mode=="full"?"Artwork/level_011/yarn_v2/screenshot.png":"Artwork/level_011/pixel_art_progress.png");var bytes=File.ReadAllBytes(target);bytes[bytes.Length/2]^=1;File.WriteAllBytes(target,bytes);if(mode=="io")Directory.CreateDirectory(target+".tmp");}
            SessionState.SetString("GlitterPixel17PreviewSave",path);SessionState.SetString("GlitterPixel20ObserveDetail",mode);EditorApplication.isPlaying=true;
        }
        static void OnPlayMode(PlayModeStateChange state)
        {
            if(state!=PlayModeStateChange.EnteredPlayMode||SessionState.GetString("GlitterPixel20ObserveDetail","").Length==0)return;string mode=SessionState.GetString("GlitterPixel20ObserveDetail","");SessionState.EraseString("GlitterPixel20ObserveDetail");EditorApplication.delayCall+=()=>{var app=UnityEngine.Object.FindObjectOfType<GlitterApp>();var observer=app.gameObject.AddComponent<GlitterFillObservation>();if(mode=="cached")observer.BeginGalleryDetail(app,mode);else if(mode=="actions")observer.BeginGalleryLifecycle(app,mode);else observer.BeginGalleryUpgrade(app,mode);};
        }
    }
}
