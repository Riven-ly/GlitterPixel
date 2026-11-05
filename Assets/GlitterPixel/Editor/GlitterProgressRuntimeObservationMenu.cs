using System;
using System.IO;
using System.Linq;
using Newtonsoft.Json.Linq;
using UnityEditor;
using UnityEngine;

namespace GlitterPixel.Editor
{
    [InitializeOnLoad]
    public static class GlitterProgressRuntimeObservationMenu
    {
        [Serializable] class ReportPath {public string savePath;}
        static GlitterProgressRuntimeObservationMenu(){EditorApplication.playModeStateChanged+=OnPlayMode;}
        [MenuItem("Glitter Pixel/Observe 21 progress normal")]
        public static void Normal()=>Run("normal");
        [MenuItem("Glitter Pixel/Observe 21 progress fallback")]
        public static void Fallback()=>Run("fallback");
        [MenuItem("Glitter Pixel/Observe 21 progress identity")]
        public static void Identity()=>Run("identity");
        static void CopyTree(string source,string target)
        {if(!Directory.Exists(source))return;foreach(string file in Directory.EnumerateFiles(source,"*",SearchOption.AllDirectories)){string destination=Path.Combine(target,Path.GetRelativePath(source,file));Directory.CreateDirectory(Path.GetDirectoryName(destination));File.Copy(file,destination);}}
        static void Run(string mode)
        {
            if(EditorApplication.isPlaying)throw new InvalidOperationException("Stop Play mode before the progress runtime observation.");
            string source=mode=="normal"?GlitterPlayer.SavePath:JsonUtility.FromJson<ReportPath>(File.ReadAllText("work/glitter-pixel/verification/21-progress-runtime-"+(mode=="fallback"?"normal":"fallback")+".json")).savePath;
            string directory=Path.GetFullPath("work/glitter-pixel/verification/21-progress-profile-"+mode+"-"+DateTime.UtcNow.ToString("yyyyMMdd-HHmmssfff"));Directory.CreateDirectory(directory);string path=Path.Combine(directory,"player.json");File.Copy(source,path);CopyTree(Path.Combine(Path.GetDirectoryName(source),"Progress"),Path.Combine(directory,"Progress"));CopyTree(Path.Combine(Path.GetDirectoryName(source),"Artwork"),Path.Combine(directory,"Artwork"));
            var input=new GlitterFillObservation.ProgressRuntimeInput();var player=JsonUtility.FromJson<GlitterPlayer>(File.ReadAllText(path));var level=GlitterLevel.Load(1)[player.currentLevel];string folder=Path.Combine(directory,"Progress",level.level_id);
            if(mode=="fallback")
            {
                var latest=GlitterProgressSlots.Best(folder);string other=Path.Combine(folder,Path.GetFileName(latest.Path)==GlitterProgressSlots.SlotA?GlitterProgressSlots.SlotB:GlitterProgressSlots.SlotA);var previous=GlitterProgressSlots.Read(other);
                if(previous==null||latest.Order.Length<=previous.Order.Length)throw new InvalidOperationException("The previous normal run must contain two distinct durable progress snapshots.");input.order=previous.Order;input.generation=previous.Generation;var bytes=File.ReadAllBytes(latest.Path);File.WriteAllBytes(latest.Path,bytes.Take(bytes.Length-3).ToArray());
            }
            else if(mode=="identity")
            {var record=player.Level(level);input.elapsed=record.elapsed;input.replay=record.replayCount;string identity=Path.Combine(folder,"board_identity.json");var data=JObject.Parse(File.ReadAllText(identity));data["fingerprint"]=new string('0',64);File.WriteAllText(identity,data.ToString());}
            SessionState.SetString("GlitterPixel17PreviewSave",path);SessionState.SetString("GlitterPixel21ProgressMode",mode);SessionState.SetString("GlitterPixel21ProgressInput",JsonUtility.ToJson(input));EditorApplication.isPlaying=true;
        }
        static void OnPlayMode(PlayModeStateChange state)
        {
            if(state!=PlayModeStateChange.EnteredPlayMode||SessionState.GetString("GlitterPixel21ProgressMode","").Length==0)return;string mode=SessionState.GetString("GlitterPixel21ProgressMode",""),input=SessionState.GetString("GlitterPixel21ProgressInput","");SessionState.EraseString("GlitterPixel21ProgressMode");SessionState.EraseString("GlitterPixel21ProgressInput");EditorApplication.delayCall+=()=>{var app=UnityEngine.Object.FindObjectOfType<GlitterApp>();app.gameObject.AddComponent<GlitterFillObservation>().BeginProgressRuntime(app,mode,input);};
        }
    }
}
