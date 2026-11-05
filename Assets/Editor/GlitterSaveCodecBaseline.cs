using System;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace GlitterPixel.Editor
{
    public static class GlitterSaveCodecBaseline
    {
        [Serializable] class Row
        {
            public string input,method,skin,gemVariant;public int version,current,coins,hints,bombs,magic,levels,tools;public bool sound,vibration,highlight,autoSwitch,navigationSuppressed,onePassPresent,receiptPresent;public int nestedOrder,nestedReceiptVersion;
        }
        [Serializable] class Report {public string scope="21.1/21.2 actual Unity JSON missing-field/explicit-value behavior only; no SavePath or real player data loaded/written",unity;public Row[] rows;}
        static Row Snapshot(string input,string method,GlitterPlayer player)
        {
            var row=new Row{input=input,method=method,skin=player.skin,gemVariant=player.gemVariant,version=player.version,current=player.currentLevel,coins=player.coins,hints=player.hints,bombs=player.bombs,magic=player.magic,sound=player.sound,vibration=player.vibration,highlight=player.highlight,autoSwitch=player.autoSwitch,navigationSuppressed=player.navigationSuppressedOnUpgrade,levels=player.levels==null?-1:player.levels.Count,tools=player.toolTutorials==null?-1:player.toolTutorials.Count};
            if(player.levels!=null&&player.levels.Count>0){var level=player.levels[0];row.onePassPresent=level.onePass!=null;row.receiptPresent=level.CompletionReceipt!=null;row.nestedOrder=level.order==null?-1:level.order.Length;row.nestedReceiptVersion=level.completionCoins==null?-1:level.completionCoins.version;}return row;
        }
        [MenuItem("Glitter Pixel/Inspect 21 JSON compatibility baseline")]
        public static void Run()
        {
            if(EditorApplication.isPlaying)throw new InvalidOperationException("Stop Play mode before inspecting the save codec.");
            const string missing="{\"version\":0,\"currentLevel\":3,\"coins\":105,\"levels\":[]}";
            const string zeros="{\"version\":1,\"coins\":0,\"hints\":0,\"bombs\":0,\"magic\":0,\"sound\":false,\"vibration\":false,\"highlight\":false,\"autoSwitch\":false,\"skin\":\"shimmer\"}";
            const string nested="{\"version\":1,\"levels\":[{\"id\":\"level_001\",\"artwork\":\"artwork_169\"}]}";
            var overwrite=new GlitterPlayer{skin="gem",navigationSuppressedOnUpgrade=true};JsonUtility.FromJsonOverwrite(missing,overwrite);
            var report=new Report{unity=Application.unityVersion,rows=new[]{Snapshot("new","constructor",new GlitterPlayer()),Snapshot(missing,"FromJson",JsonUtility.FromJson<GlitterPlayer>(missing)),Snapshot(missing,"FromJsonOverwrite onto original legacy defaults",overwrite),Snapshot(zeros,"FromJson",JsonUtility.FromJson<GlitterPlayer>(zeros)),Snapshot(nested,"FromJson",JsonUtility.FromJson<GlitterPlayer>(nested))}};
            File.WriteAllText("work/glitter-pixel/verification/21-json-codec-baseline.json",JsonUtility.ToJson(report,true));Debug.Log("[GlitterPixel21.1] Actual JSON codec baseline saved; no profile opened.");
        }
    }
}
