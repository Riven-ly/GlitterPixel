using System;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace GlitterPixel.Editor
{
    [InitializeOnLoad]
    public static class GlitterProfileBootstrapObservationMenu
    {
        static GlitterProfileBootstrapObservationMenu(){EditorApplication.playModeStateChanged+=OnPlayMode;}
        [MenuItem("Glitter Pixel/Observe 21 profile bootstrap")]
        public static void Run()
        {
            if(EditorApplication.isPlaying)throw new InvalidOperationException("Stop Play mode before the current bootstrap observation.");
            string source=GlitterPlayer.SavePath,directory=Path.GetFullPath("work/glitter-pixel/verification/21-bootstrap-profile-"+DateTime.UtcNow.ToString("yyyyMMdd-HHmmssfff"));Directory.CreateDirectory(directory);string path=Path.Combine(directory,"player.json");File.Copy(source,path+".bak");File.WriteAllText(path,"{\"version\":");SessionState.SetString("GlitterPixel17PreviewSave",path);SessionState.SetBool("GlitterPixel21ObserveBootstrap",true);EditorApplication.isPlaying=true;
        }
        static void OnPlayMode(PlayModeStateChange state)
        {
            if(state!=PlayModeStateChange.EnteredPlayMode||!SessionState.GetBool("GlitterPixel21ObserveBootstrap",false))return;SessionState.EraseBool("GlitterPixel21ObserveBootstrap");EditorApplication.delayCall+=()=>{var app=UnityEngine.Object.FindObjectOfType<GlitterApp>();app.gameObject.AddComponent<GlitterFillObservation>().BeginProfileBootstrap(app);};
        }
    }
}
