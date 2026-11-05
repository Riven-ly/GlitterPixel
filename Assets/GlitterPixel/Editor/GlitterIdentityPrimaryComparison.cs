using System;
using System.IO;
using Newtonsoft.Json.Linq;
using UnityEditor;
using UnityEngine;

namespace GlitterPixel.Editor
{
    public static class GlitterIdentityPrimaryComparison
    {
        [Serializable] class Report {public string scope="21.3 source has_raw_board/_load_binary_board only use the primary cache identity. Corrupt primary plus an unsourced spare must not restore progress; unknown old fingerprint preserves statistics. Isolated file-contract input only, not App or actual-player qualification.",directory,error;public bool resetProgress,keptStats,noResetMarker,newIdentity,allPassed;}
        [MenuItem("Glitter Pixel/Compare 21 primary board identity")]
        public static void Run()
        {
            if(EditorApplication.isPlaying)throw new InvalidOperationException("Stop Play mode before the isolated identity comparison.");string directory=Path.GetFullPath("work/glitter-pixel/verification/21-identity-primary-"+DateTime.UtcNow.ToString("yyyyMMdd-HHmmssfff"));Directory.CreateDirectory(directory);var report=new Report{directory=directory};
            try
            {
                var level=GlitterLevel.Load(1)[3];var board=GlitterBoard.Load(level.artwork_id);var input=JsonUtility.FromJson<GlitterPlayer>(File.ReadAllText(GlitterPlayer.SavePath));var seed=new GlitterPlayer();var record=seed.Level(level);record.order=input.Level(level).order;record.elapsed=17;string path=Path.Combine(directory,"player.json");File.WriteAllText(path,JsonUtility.ToJson(seed));var player=GlitterPlayer.Load(GlitterConfig.Load(),path);record=player.Level(level);var store=new GlitterProgressStore(directory,player,new GlitterArtworkCache(directory));store.Load(level,board,record);
                string folder=store.DirectoryFor(level.level_id),identity=Path.Combine(folder,"board_identity.json");File.Copy(identity,identity+".bak");File.WriteAllText(identity,"{");var loaded=store.Load(level,board,record);report.resetProgress=loaded.Order.Length==0&&GlitterProgressSlots.Best(folder)==null;report.keptStats=record.elapsed==17;report.noResetMarker=!File.Exists(Path.Combine(folder,"mapping_stats_reset_pending.json"));report.newIdentity=(string)JObject.Parse(File.ReadAllText(identity))["fingerprint"]==level.CacheFingerprint;report.allPassed=report.resetProgress&&report.keptStats&&report.noResetMarker&&report.newIdentity;
            }
            catch(Exception error){report.error=error.ToString();}
            File.WriteAllText("work/glitter-pixel/verification/21-identity-primary-comparison.json",JsonUtility.ToJson(report,true));Debug.Log("[GlitterPixel21.3] Primary-only board identity comparison saved.");
        }
    }
}
