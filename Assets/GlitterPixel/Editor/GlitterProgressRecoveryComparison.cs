using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using Newtonsoft.Json.Linq;
using UnityEditor;
using UnityEngine;

namespace GlitterPixel.Editor
{
    public static class GlitterProgressRecoveryComparison
    {
        [Serializable] class Summary {public long generation;public bool completed;public int[] order;}
        [Serializable] class ResetRow {public string name;public bool clearedProgress,keptCompletion,legacyStatsAfterFirst,firstFinalize,markerAfterFirst,markerAfter,secondFinalize;public int resetCalls;}
        [Serializable] class LegacyRow {public string name;public Summary loaded;}
        [Serializable] class QueueRow {public string name;public int waitingCount,lastCount,skinRevision;public bool forcedOk,waitingEmpty;public Summary best;}
        [Serializable] class Native {public string directory;public ResetRow[] resetRows;public LegacyRow[] legacyRows;public QueueRow[] queueRows;}
        [Serializable] class Case {public string name,detail;public bool passed;}
        [Serializable] class Report {public string scope="21.3 isolated actual C# store/identity/reset/legacy/queue I/O compared with original native interface fixtures. Explicit stored completed/statistics are file-contract inputs only; no App qualification or real player state assigned.",directory,error;public bool allPassed;public Case[] cases;}
        static Case Result(string name,bool passed,string detail="")=>new Case{name=name,passed=passed,detail=detail};
        static bool Same(GlitterProgressSnapshot actual,Summary expected)=>actual!=null&&actual.Generation==expected.generation&&actual.Completed==expected.completed&&actual.Order.SequenceEqual(expected.order);
        static string Profile(string root,string name,string json)
        {string directory=Path.Combine(root,name);Directory.CreateDirectory(directory);string path=Path.Combine(directory,"player.json");File.WriteAllText(path,json);return path;}
        static GlitterProgressPayload Payload(string folder,int count,int revision)
        {int[] order=Enumerable.Range(0,count).ToArray();return new GlitterProgressPayload{Directory=folder,LevelId="fixture",Width=3,Height=2,Order=order,Bits=GlitterProgressSlots.BitsFromOrder(3,2,order),SkinRevision=revision};}
        [MenuItem("Glitter Pixel/Compare 21 progress recovery")]
        public static void Run()
        {
            if(EditorApplication.isPlaying)throw new InvalidOperationException("Stop Play mode before the isolated progress recovery comparison.");
            string root=Path.GetFullPath("work/glitter-pixel/verification/21-recovery-unity-"+DateTime.UtcNow.ToString("yyyyMMdd-HHmmssfff"));Directory.CreateDirectory(root);var report=new Report{directory=root};var results=new List<Case>();
            try
            {
                var source=JsonUtility.FromJson<Native>(File.ReadAllText("work/glitter-pixel/verification/21-progress-recovery-native.json"));var config=GlitterConfig.Load();var levels=GlitterLevel.Load(1);var level=levels[3];var board=GlitterBoard.Load(level.artwork_id);string originalText=File.ReadAllText(GlitterPlayer.SavePath);var originalPlayer=JsonUtility.FromJson<GlitterPlayer>(originalText);int[] originalOrder=originalPlayer.Level(level).order;
                foreach(var expected in source.resetRows)
                {
                    var seed=new GlitterPlayer();var record=seed.Level(level);record.order=(int[])originalOrder.Clone();record.elapsed=17;record.hintUses=2;record.replayCount=3;record.attempted=true;record.completed=expected.name=="completed-db";
                    string path=Profile(root,expected.name,JsonUtility.ToJson(seed));var player=GlitterPlayer.Load(config,path);record=player.Level(level);string profile=Path.GetDirectoryName(path);var artwork=new GlitterArtworkCache(profile);var store=new GlitterProgressStore(profile,player,artwork);store.Load(level,board,record);player.Save();
                    string directory=store.DirectoryFor(level.level_id);Directory.CreateDirectory(Path.Combine(artwork.Root,level.level_id,"gem_v1"));string cover=Path.Combine(artwork.Root,level.level_id,"pixel_art_progress.png"),completion=Path.Combine(artwork.Root,level.level_id,"gem_v1","screenshot.png"),mapping=Path.Combine(artwork.Root,level.level_id,"mapping.json"),stats=Path.Combine(directory,"level_stats.json");
                    File.WriteAllText(cover,"progress-fixture");File.WriteAllText(completion,"completion-fixture");File.WriteAllText(mapping,"mapping-fixture");File.WriteAllText(stats,"legacy-stat-fixture");
                    if(expected.name=="completed-slot"){int[] full=board.Pixels.SelectMany(cells=>cells).ToArray();GlitterProgressSlots.Save(directory,board.Width,board.Height,GlitterProgressSlots.BitsFromOrder(board.Width,board.Height,full),full,true);}
                    var changed=JsonUtility.FromJson<GlitterLevel>(JsonUtility.ToJson(level));changed.fill_steps++;
                    if(expected.name=="unknown-fingerprint"){foreach(string identity in new[]{"board_identity.json","board_identity.json.bak","board_identity.json.tmp"}){string file=Path.Combine(directory,identity);if(File.Exists(file))File.Delete(file);}}
                    bool firstSucceeded=true;if(expected.name=="deferred-reset")Directory.CreateDirectory(path+".tmp");
                    try{store.Load(changed,board,record);}catch(IOException){firstSucceeded=false;}catch(UnauthorizedAccessException){firstSucceeded=false;}
                    string marker=Path.Combine(directory,"mapping_stats_reset_pending.json");bool firstMarker=File.Exists(marker),firstStats=File.Exists(stats);bool firstMatches=firstSucceeded==expected.firstFinalize&&firstMarker==expected.markerAfterFirst&&firstStats==expected.legacyStatsAfterFirst;
                    if(expected.name=="deferred-reset")
                    {Directory.Delete(path+".tmp");player=GlitterPlayer.Load(config,path);record=player.Level(changed);store=new GlitterProgressStore(profile,player,artwork);store.Load(changed,board,record);}
                    bool cleared=!File.Exists(cover)&&GlitterProgressSlots.Best(directory)==null&&!File.Exists(Path.Combine(directory,"pixel_art_progress.json"));bool kept=File.ReadAllText(completion)=="completion-fixture"&&File.ReadAllText(mapping)=="mapping-fixture";
                    bool statsMatch=expected.resetCalls==0?record.elapsed==17&&record.hintUses==2&&record.replayCount==3:record.elapsed==0&&record.hintUses==0&&record.replayCount==0;
                    results.Add(Result("reset-"+expected.name,firstMatches&&cleared==expected.clearedProgress&&kept==expected.keptCompletion&&File.Exists(marker)==expected.markerAfter&&statsMatch));
                }
                foreach(var expected in source.legacyRows)
                {
                    var seed=new GlitterPlayer();var tiny=new GlitterLevel{level_id=expected.name,artwork_id="codec-input",grid_width=3,grid_height=2};var raw=new GlitterBoard{Width=3,Height=2,Groups=new short[6]};string path=Profile(root,expected.name,JsonUtility.ToJson(seed));var player=GlitterPlayer.Load(config,path);var record=player.Level(tiny);var store=new GlitterProgressStore(Path.GetDirectoryName(path),player,new GlitterArtworkCache(Path.GetDirectoryName(path)));string directory=store.DirectoryFor(tiny.level_id);Directory.CreateDirectory(directory);File.Copy(Path.Combine(source.directory,expected.name,"pixel_art_progress.json"),Path.Combine(directory,"pixel_art_progress.json"));
                    if(expected.name=="legacy-failed")Directory.CreateDirectory(Path.Combine(directory,GlitterProgressSlots.SlotA));var loaded=store.Load(tiny,raw,record);results.Add(Result(expected.name,Same(loaded,expected.loaded)&&File.Exists(Path.Combine(directory,"pixel_art_progress.json"))));
                }
                foreach(var expected in source.queueRows)
                {
                    string directory=Path.Combine(root,expected.name);Directory.CreateDirectory(directory);var queue=new GlitterProgressSaveQueue();queue.Enqueue(Payload(directory,1,1));queue.Enqueue(Payload(directory,2,2));queue.Enqueue(Payload(directory,3,3));bool waiting=queue.HasWaiting&&queue.ReplacedWaiting==1;
                    bool saved=true;if(expected.name=="queue-force")saved=queue.SaveNow(Payload(directory,4,4));else while(queue.Busy){queue.Tick();if(queue.Busy)Thread.Sleep(1);}
                    results.Add(Result(expected.name,waiting&&saved&&queue.HasWaiting==!expected.waitingEmpty&&queue.LastSavedCount==expected.lastCount&&queue.SavedSkinRevision==expected.skinRevision&&Same(GlitterProgressSlots.Best(directory,3,2),expected.best)));
                }
                string currentPath=Profile(root,"own-v1-migration",originalText);var current=GlitterPlayer.Load(config,currentPath);var currentRecord=current.Level(level);var currentStore=new GlitterProgressStore(Path.GetDirectoryName(currentPath),current,new GlitterArtworkCache(Path.GetDirectoryName(currentPath)));var migrated=currentStore.Load(level,board,currentRecord);results.Add(Result("own-v1-order-and-inferred-identity",migrated.Order.SequenceEqual(originalOrder)&&currentRecord.progressVersion==3&&currentRecord.progressIdentityInferred&&current.coins==originalPlayer.coins&&current.currentLevel==originalPlayer.currentLevel));
                string currentDirectory=currentStore.DirectoryFor(level.level_id);int extra=Enumerable.Range(0,board.Groups.Length).First(index=>board.Groups[index]>=0&&!originalOrder.Contains(index));var latest=originalOrder.Concat(new[]{extra}).ToArray();GlitterProgressSlots.Save(currentDirectory,board.Width,board.Height,GlitterProgressSlots.BitsFromOrder(board.Width,board.Height,latest),latest);currentRecord.order=latest;current.Save();
                foreach(string filename in new[]{GlitterProgressSlots.SlotA,GlitterProgressSlots.SlotB}){string file=Path.Combine(currentDirectory,filename);var bytes=File.ReadAllBytes(file);File.WriteAllBytes(file,bytes.Take(bytes.Length-3).ToArray());}
                var recovered=currentStore.Load(level,board,currentRecord);results.Add(Result("both-v3-bad-use-archived-legacy-not-live-json",recovered.Order.SequenceEqual(originalOrder)&&!recovered.Order.SequenceEqual(latest)));
                string missingPath=Profile(root,"migrated-with-no-disk-progress",originalText);var missing=GlitterPlayer.Load(config,missingPath);var missingRecord=missing.Level(level);missingRecord.progressVersion=3;var missingStore=new GlitterProgressStore(Path.GetDirectoryName(missingPath),missing,new GlitterArtworkCache(Path.GetDirectoryName(missingPath)));results.Add(Result("migrated-does-not-resurrect-live-order",missingStore.Load(level,board,missingRecord).Order.Length==0));
                var historySeed=new GlitterPlayer{coins=245};var historyRecord=historySeed.Level(level);historyRecord.completed=historyRecord.coinsGranted=true;historyRecord.elapsed=17;historyRecord.hintUses=2;historyRecord.completionSkin="yarn";historyRecord.completionCoins=new GlitterCompletionReceipt{version=1,@base=45,ad_multiplier=3,level_id=level.level_id};string historyPath=Profile(root,"same-id-new-art",JsonUtility.ToJson(historySeed));var history=GlitterPlayer.Load(config,historyPath);var historyStore=new GlitterProgressStore(Path.GetDirectoryName(historyPath),history,new GlitterArtworkCache(Path.GetDirectoryName(historyPath)));historyStore.Load(level,board,history.Level(level));var newArt=JsonUtility.FromJson<GlitterLevel>(JsonUtility.ToJson(levels[4]));newArt.level_id=level.level_id;var inherited=history.Level(newArt);historyStore.Load(newArt,GlitterBoard.Load(newArt.artwork_id),inherited);bool awarded=history.RecordCompletion(inherited,3,100,45,3);results.Add(Result("same-id-history-kept-without-second-award",inherited.elapsed==17&&inherited.hintUses==2&&inherited.completed&&inherited.completionSkin=="yarn"&&inherited.CompletionReceipt.@base==45&&!awarded&&history.coins==245));
            }
            catch(Exception error){report.error=error.ToString();}
            report.cases=results.ToArray();report.allPassed=string.IsNullOrEmpty(report.error)&&results.All(item=>item.passed);File.WriteAllText("work/glitter-pixel/verification/21-progress-recovery-comparison.json",JsonUtility.ToJson(report,true));Debug.Log("[GlitterPixel21.3] Store identity/recovery/queue comparison saved.");
        }
    }
}
