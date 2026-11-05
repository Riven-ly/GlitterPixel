using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Newtonsoft.Json.Linq;
using UnityEditor;
using UnityEngine;

namespace GlitterPixel.Editor
{
    public static class GlitterLevelClockComparison
    {
        [Serializable] class Stats {public long elapsed_ms;public int hint_uses,replay_count;public bool completed;public GlitterPlaySession[] play_sessions;}
        [Serializable] class Step {public string op,reason;public long now;public bool keep,value;}
        [Serializable] class Input {public string name;public long now,unix;public Stats stats;public bool cached;public string[] initial;public Step[] events;}
        [Serializable] class Inputs {public Input[] cases;}
        [Serializable] class Frame {public string label;public long accumulated,active,next;public int hints,current,saves,replay;public bool running,hadAttempt;public string[] reasons;public GlitterPlaySession[] sessions;public Stats stored;}
        [Serializable] class NativeRow {public string name;public Frame[] frames;}
        [Serializable] class Native {public NativeRow[] rows;}
        [Serializable] class Row {public string name;public bool passed;public string[] differences;}
        [Serializable] class Report {public string scope="21.4 actual C# ms/session model vs original methods at identical explicit clock/DB inputs; includes every checkpoint/local/stored-session/save-count frame. Not runtime UI/OS lifecycle/real timestamps or original SQLite durability proof.",error;public bool allPassed;public Row[] rows;public bool legacyRounded,legacyNoFictionalSessions,legacyReplayMarker,legacyZeroAttempt,newMsAuthoritative;}
        static Frame Snapshot(string label,GlitterLevelClock clock,GlitterLevelSave record,int saves)
        {return new Frame{label=label,accumulated=clock.AccumulatedMs,active=clock.ActiveStartedMs,next=clock.NextCheckpointMs,hints=clock.HintUses,current=clock.CurrentSession,saves=saves,replay=record.replayCount,running=clock.Running,hadAttempt=clock.HadSavedAttempt,reasons=clock.PauseReasons.OrderBy(value=>value,StringComparer.Ordinal).ToArray(),sessions=clock.Sessions,stored=new Stats{elapsed_ms=record.elapsedMs,hint_uses=record.hintUses,replay_count=record.replayCount,completed=record.completed,play_sessions=record.playSessions.Select(session=>session.Copy()).ToArray()}};}
        [MenuItem("Glitter Pixel/Compare 21 level clock")]
        public static void Run()
        {
            if(EditorApplication.isPlaying)throw new InvalidOperationException("Stop Play mode before the clock model comparison.");var report=new Report();var rows=new List<Row>();
            try
            {
                var inputs=JsonUtility.FromJson<Inputs>(File.ReadAllText("work/glitter-pixel/verification/21-clock-inputs.json"));var source=JsonUtility.FromJson<Native>(File.ReadAllText("work/glitter-pixel/verification/21-clock-native.json"));
                foreach(var input in inputs.cases)
                {
                    long now=input.now,unix=input.unix;int saves=0;var record=new GlitterLevelSave{id="clock-input",statisticsVersion=1,elapsedMs=input.stats.elapsed_ms,hintUses=input.stats.hint_uses,replayCount=input.stats.replay_count,completed=input.stats.completed,playSessions=input.stats.play_sessions.Select(session=>session.Copy()).ToList()};var clock=new GlitterLevelClock(()=>now,()=>unix,()=>saves++);clock.Load(record,input.cached,input.initial);var frames=new List<Frame>{Snapshot("load",clock,record,saves)};
                    for(int index=0;index<input.events.Length;index++)
                    {
                        var step=input.events[index];now=step.now;
                        switch(step.op)
                        {
                            case "checkpoint":clock.Checkpoint(step.keep);break;
                            case "pause":clock.SetPaused(step.reason,step.value);break;
                            case "hint":clock.HintConsumed();break;
                            case "logical":clock.LogicalComplete=step.value;break;
                            case "completion":clock.CompletionStarted=step.value;break;
                            case "suppress":clock.SuppressSaving=step.value;break;
                            case "replay":clock.Checkpoint(false);clock.MarkSessionReplayed();break;
                            case "tick":clock.Tick();break;
                        }
                        frames.Add(Snapshot(index+":"+step.op,clock,record,saves));
                    }
                    var expected=source.rows.Single(row=>row.name==input.name);var differences=new List<string>();if(frames.Count!=expected.frames.Length)differences.Add("frame-count");for(int i=0;i<Math.Min(frames.Count,expected.frames.Length);i++)if(!JToken.DeepEquals(JObject.Parse(JsonUtility.ToJson(frames[i])),JObject.Parse(JsonUtility.ToJson(expected.frames[i]))))differences.Add(frames[i].label);
                    rows.Add(new Row{name=input.name,passed=differences.Count==0,differences=differences.ToArray()});File.WriteAllText("work/glitter-pixel/verification/21-clock-"+input.name+"-unity.json",JsonUtility.ToJson(new NativeRow{name=input.name,frames=frames.ToArray()},true));
                }
                var legacy=new GlitterLevelSave{elapsed=1.2344f,attempted=true};legacy.EnsureStatistics();report.legacyRounded=legacy.elapsedMs==1234&&legacy.statisticsLegacyInferred;report.legacyNoFictionalSessions=legacy.playSessions.Count==0;legacy.lastAttemptReplayed=true;report.legacyReplayMarker=!GlitterLevelSave.HasUnfinishedPlayRecord(legacy,false);var zero=new GlitterLevelSave{elapsed=0,attempted=true};zero.EnsureStatistics();report.legacyZeroAttempt=GlitterLevelSave.HasUnfinishedPlayRecord(zero,false);var current=new GlitterLevelSave{statisticsVersion=1,elapsedMs=0,elapsed=999};current.EnsureStatistics();report.newMsAuthoritative=current.ElapsedSeconds==0;
            }
            catch(Exception error){report.error=error.ToString();}
            report.rows=rows.ToArray();report.allPassed=string.IsNullOrEmpty(report.error)&&rows.All(row=>row.passed)&&report.legacyRounded&&report.legacyNoFictionalSessions&&report.legacyReplayMarker&&report.legacyZeroAttempt&&report.newMsAuthoritative;File.WriteAllText("work/glitter-pixel/verification/21-clock-comparison.json",JsonUtility.ToJson(report,true));Debug.Log("[GlitterPixel21.4] Original local clock/session comparison saved.");
        }
    }
}
