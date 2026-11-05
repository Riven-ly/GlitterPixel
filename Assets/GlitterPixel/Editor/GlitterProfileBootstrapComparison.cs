using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Newtonsoft.Json.Linq;
using UnityEditor;
using UnityEngine;

namespace GlitterPixel.Editor
{
    public static class GlitterProfileBootstrapComparison
    {
        [Serializable] class DefaultRow {public bool hadProfile;public string skin;}
        [Serializable] class EntryRow {public string label,skin,variant,pending,entry,storedSkin,storedGem;public int writes;public bool accepted;}
        [Serializable] class Native {public EntryRow[] rows;public DefaultRow[] defaults;}
        [Serializable] class Case {public string name,detail;public bool passed;}
        [Serializable] class Report
        {public string scope="21.2 actual own-profile file I/O plus source launch-rule comparison. Standalone records/explicit configuration inputs; no runtime player qualification assigned, no actual profile overwritten. Native source I/O fixture is successful memory settings, not SQLite recovery.",directory,error;public bool allPassed;public Case[] fileCases,entryCases;}
        static EntryRow Snapshot(string label,GlitterPlayer player,GlitterLaunchEntries entries,int writes,string storedSkin,string storedGem,bool accepted=true)
        {return new EntryRow{label=label,skin=player.skin,variant=entries.CurrentVariant,pending=entries.PendingEntryId,entry=entries.CurrentEntryId,writes=writes,storedSkin=storedSkin,storedGem=storedGem,accepted=accepted};}
        static Case Result(string name,bool passed,string detail="")=>new Case{name=name,passed=passed,detail=detail};
        static bool SameData(GlitterPlayer a,GlitterPlayer b)
        {var left=JObject.Parse(JsonUtility.ToJson(a));var right=JObject.Parse(JsonUtility.ToJson(b));left.Remove("version");right.Remove("version");return JToken.DeepEquals(left,right);}
        [MenuItem("Glitter Pixel/Compare 21 profile bootstrap")]
        public static void Run()
        {
            if(EditorApplication.isPlaying)throw new InvalidOperationException("Stop Play mode before the isolated profile comparison.");
            string directory=Path.GetFullPath("work/glitter-pixel/verification/21-profile-io-"+DateTime.UtcNow.ToString("yyyyMMdd-HHmmssfff"));Directory.CreateDirectory(directory);
            var report=new Report{directory=directory};var files=new List<Case>();var rows=new List<EntryRow>();
            try
            {
                var source=JsonUtility.FromJson<Native>(File.ReadAllText("work/glitter-pixel/verification/21-bootstrap-native.json"));
                var config=new GlitterConfig{InitialCoins=231,TipBoosteramount=5,BombBoosteramount=7,MagicWandBoosteramount=9};
                Func<string,string> path=name=>{string folder=Path.Combine(directory,name);Directory.CreateDirectory(folder);return Path.Combine(folder,"player.json");};
                string freshPath=path("fresh");var fresh=GlitterPlayer.Load(config,freshPath);fresh.Save();var freshAgain=GlitterPlayer.Load(config,freshPath);
                files.Add(Result("fresh-configured-defaults",fresh.skin==source.defaults.Single(row=>!row.hadProfile).skin&&fresh.coins==231&&fresh.hints==5&&fresh.bombs==7&&fresh.magic==9&&!fresh.navigationSuppressedOnUpgrade&&freshAgain.version==2&&SameData(fresh,freshAgain)));
                string legacyPath=path("legacy-no-skin");File.WriteAllText(legacyPath,"{\"version\":0,\"currentLevel\":3,\"coins\":105,\"hints\":0,\"bombs\":0,\"magic\":0,\"sound\":false,\"highlight\":false,\"autoSwitch\":false,\"gemVariant\":\"multiline\",\"levels\":[]}");
                var legacy=GlitterPlayer.Load(config,legacyPath);legacy.Save();var legacyAgain=GlitterPlayer.Load(config,legacyPath);
                files.Add(Result("old-missing-skin-upgrade",legacy.skin==source.defaults.Single(row=>row.hadProfile).skin&&legacy.navigationSuppressedOnUpgrade&&legacy.gemVariant=="multiline"&&legacy.coins==105&&legacy.currentLevel==3&&legacy.hints==0&&legacy.bombs==0&&legacy.magic==0&&!legacy.sound&&!legacy.highlight&&!legacy.autoSwitch&&legacy.LoadedSchemaVersion==0&&SameData(legacy,legacyAgain)));
                string explicitPath=path("explicit-values");File.WriteAllText(explicitPath,"{\"version\":1,\"skin\":\"shimmer\",\"gemVariant\":\"multiline\",\"coins\":0,\"hints\":0,\"bombs\":0,\"magic\":0,\"sound\":false,\"vibration\":false,\"highlight\":false,\"autoSwitch\":false,\"levels\":null,\"toolTutorials\":null}");
                var explicitValues=GlitterPlayer.Load(config,explicitPath);explicitValues.Save();var explicitAgain=GlitterPlayer.Load(config,explicitPath);
                files.Add(Result("stored-zero-false-and-selection",explicitValues.skin=="shimmer"&&explicitValues.gemVariant=="multiline"&&explicitValues.coins==0&&explicitValues.hints==0&&explicitValues.bombs==0&&explicitValues.magic==0&&!explicitValues.sound&&!explicitValues.vibration&&!explicitValues.highlight&&!explicitValues.autoSwitch&&!explicitValues.navigationSuppressedOnUpgrade&&explicitValues.levels.Count==0&&explicitValues.toolTutorials.Count==0&&SameData(explicitValues,explicitAgain)));
                string currentText=File.ReadAllText(GlitterPlayer.SavePath);var baseline=JsonUtility.FromJson<GlitterPlayer>(currentText);string currentPath=path("current-copy");File.WriteAllText(currentPath,currentText);var alternate=JObject.Parse(currentText);alternate["coins"]=baseline.coins+1;File.WriteAllText(currentPath+".bak",alternate.ToString());
                var current=GlitterPlayer.Load(config,currentPath);current.Save();files.Add(Result("actual-v1-copy-and-primary-preference",!current.LoadedFromBackup&&current.LoadedSchemaVersion==baseline.version&&SameData(current,baseline)&&SameData(current,GlitterPlayer.Load(config,currentPath))));
                string brokenPath=path("broken-primary");File.WriteAllText(brokenPath,"{\"version\":");File.WriteAllText(brokenPath+".bak",currentText);var backupBytes=File.ReadAllBytes(brokenPath+".bak");var recovered=GlitterPlayer.Load(config,brokenPath);bool fromBackup=recovered.LoadedFromBackup;recovered.Save();
                files.Add(Result("recover-and-retain-valid-backup",fromBackup&&backupBytes.SequenceEqual(File.ReadAllBytes(brokenPath+".bak"))&&SameData(recovered,baseline)&&SameData(recovered,GlitterPlayer.Load(config,brokenPath))));
                string missingPath=path("missing-primary");File.WriteAllText(missingPath+".bak",currentText);var missing=GlitterPlayer.Load(config,missingPath);bool missingFromBackup=missing.LoadedFromBackup;missing.Save();files.Add(Result("missing-primary-backup",missingFromBackup&&File.Exists(missingPath)&&SameData(missing,baseline)&&File.ReadAllText(missingPath+".bak")==currentText));
                string emptyPath=path("empty-object-primary");File.WriteAllText(emptyPath,"{}");File.WriteAllText(emptyPath+".bak",currentText);files.Add(Result("empty-profile-uses-backup",GlitterPlayer.Load(config,emptyPath).LoadedFromBackup));
                string bothPath=path("both-broken");File.WriteAllText(bothPath,"{");File.WriteAllText(bothPath+".bak","");bool refused=false;try{GlitterPlayer.Load(config,bothPath);}catch(InvalidDataException){refused=true;}
                files.Add(Result("both-bad-does-not-reset",refused&&File.ReadAllText(bothPath)=="{"&&File.ReadAllText(bothPath+".bak")==""));
                GlitterPlayer player=null;GlitterLaunchEntries entries=null;int writes=0;string storedSkin="yarn",storedGem="single";Action save=()=>{writes++;storedSkin=player.skin;storedGem=player.gemVariant;};
                Action reset=()=>{player=new GlitterPlayer();writes=0;storedSkin="yarn";storedGem="single";entries=new GlitterLaunchEntries(player,save);};
                foreach(string entry in new[]{"gem","gem_multiline","yarn","shimmer","invalid"}){reset();bool accepted=entries.Apply(entry);rows.Add(Snapshot(entry,player,entries,writes,storedSkin,storedGem,accepted));}
                reset();var owner=new object();entries.Acquire(owner);bool ok=entries.Apply("gem_multiline");rows.Add(Snapshot("defer_gem",player,entries,writes,storedSkin,storedGem,ok));ok=entries.Apply("shimmer");rows.Add(Snapshot("defer_replace",player,entries,writes,storedSkin,storedGem,ok));entries.Release(owner);entries.Acquire(owner);rows.Add(Snapshot("apply_on_acquire",player,entries,writes,storedSkin,storedGem));
                entries.Apply("yarn");player.skin="gem";player.gemVariant="multiline";save();entries.ActiveSelectionAccepted();rows.Add(Snapshot("manual_clears_pending",player,entries,writes,storedSkin,storedGem));entries.Release(owner);entries.Acquire(owner);rows.Add(Snapshot("no_pending_after_manual",player,entries,writes,storedSkin,storedGem));entries.Release(owner);ok=entries.Apply("yarn");rows.Add(Snapshot("yarn_keeps_gem_variant",player,entries,writes,storedSkin,storedGem,ok));
                report.entryCases=rows.Select(actual=>{var expected=source.rows.Single(row=>row.label==actual.label);return Result(actual.label,JsonUtility.ToJson(actual)==JsonUtility.ToJson(expected),JsonUtility.ToJson(actual));}).ToArray();
            }
            catch(Exception error){report.error=error.ToString();}
            report.fileCases=files.ToArray();report.allPassed=string.IsNullOrEmpty(report.error)&&report.fileCases.All(item=>item.passed)&&report.entryCases!=null&&report.entryCases.All(item=>item.passed);
            File.WriteAllText("work/glitter-pixel/verification/21-profile-bootstrap-comparison.json",JsonUtility.ToJson(report,true));Debug.Log("[GlitterPixel21.2] Own-profile I/O and original entry-rule comparison saved.");
        }
    }
}
