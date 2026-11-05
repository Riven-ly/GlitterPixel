using System;
using System.Collections.Generic;
using System.Linq;

namespace GlitterPixel
{
    // BoardController's local integer-ms/session clock. Reporting/network has no role here.
    public sealed class GlitterLevelClock
    {
        readonly Func<long> now,unix;
        readonly Action save;
        readonly HashSet<string> reasons=new HashSet<string>();
        readonly List<GlitterPlaySession> sessions=new List<GlitterPlaySession>();
        GlitterLevelSave record;
        bool cachedComplete;
        int currentSession=-1;
        public bool Loaded {get;private set;}
        public bool Running {get;private set;}
        public bool HadSavedAttempt {get;private set;}
        public bool CompletionStarted,LogicalComplete,SuppressSaving;
        public bool InTree=true;
        public long AccumulatedMs {get;private set;}
        public long ActiveStartedMs {get;private set;}
        public long NextCheckpointMs {get;private set;}
        public int HintUses {get;private set;}
        public int CurrentSession=>currentSession;
        public string[] PauseReasons=>reasons.ToArray();
        public GlitterPlaySession[] Sessions=>sessions.Select(session=>session.Copy()).ToArray();
        public GlitterLevelClock(Func<long> monotonicMilliseconds,Func<long> unixMilliseconds,Action save)
        {now=monotonicMilliseconds;unix=unixMilliseconds;this.save=save;}
        public void Load(GlitterLevelSave value,bool completedBitmap,IEnumerable<string> initialReasons=null)
        {
            record=value;record.EnsureStatistics();cachedComplete=completedBitmap;HadSavedAttempt=GlitterLevelSave.HasUnfinishedPlayRecord(record,completedBitmap);AccumulatedMs=Math.Max(0,record.elapsedMs);HintUses=Math.Max(0,record.hintUses);
            sessions.Clear();if(record.playSessions!=null)sessions.AddRange(record.playSessions.Select(session=>session.Copy()));reasons.Clear();if(initialReasons!=null)foreach(string reason in initialReasons)reasons.Add(reason);
            Loaded=true;CompletionStarted=false;LogicalComplete=completedBitmap;SuppressSaving=false;InTree=true;currentSession=-1;Running=!completedBitmap&&reasons.Count==0;
            if(!completedBitmap){sessions.Add(new GlitterPlaySession{started_at_unix_ms=unix(),elapsed_ms=0,hint_uses=0});currentSession=sessions.Count-1;ActiveStartedMs=Running?now():0;NextCheckpointMs=Running?ActiveStartedMs+10000:0;}
            else{ActiveStartedMs=0;NextCheckpointMs=0;}
        }
        void Persist()
        {
            record.elapsedMs=AccumulatedMs;record.elapsed=(float)(AccumulatedMs/1000.0);record.hintUses=HintUses;record.playSessions=sessions.Select(session=>session.Copy()).ToList();record.replayCount=Math.Max(record.replayCount,sessions.Count(session=>session.end_reason=="replay"));record.statisticsVersion=1;save();
        }
        public void Checkpoint(bool keepRunning)
        {
            if(!Loaded||SuppressSaving)return;long stamp=now();
            if(Running&&ActiveStartedMs>0){long delta=Math.Max(0,stamp-ActiveStartedMs);AccumulatedMs+=delta;if(currentSession>=0&&currentSession<sessions.Count)sessions[currentSession].elapsed_ms=Math.Max(0,sessions[currentSession].elapsed_ms)+delta;}
            Running=keepRunning&&!CompletionStarted&&!cachedComplete&&reasons.Count==0&&!LogicalComplete;ActiveStartedMs=Running?stamp:0;NextCheckpointMs=Running?stamp+10000:0;Persist();
        }
        public void Resume()
        {
            if(!Loaded||SuppressSaving||CompletionStarted||Running||cachedComplete||LogicalComplete||reasons.Count>0||!InTree)return;Running=true;ActiveStartedMs=now();NextCheckpointMs=ActiveStartedMs+10000;
        }
        public void SetPaused(string reason,bool paused)
        {
            bool before=reasons.Count>0;if(paused)reasons.Add(reason);else reasons.Remove(reason);bool after=reasons.Count>0;
            if(after&&!before)Checkpoint(false);else if(before&&!after)Resume();
        }
        public void Tick(){if(Running&&NextCheckpointMs>0&&now()>=NextCheckpointMs)Checkpoint(true);}
        public void HintConsumed()
        {
            HintUses++;if(currentSession>=0&&currentSession<sessions.Count)sessions[currentSession].hint_uses=Math.Max(0,sessions[currentSession].hint_uses)+1;Checkpoint(Running);
        }
        public void MarkSessionReplayed()
        {if(currentSession<0||currentSession>=sessions.Count)return;sessions[currentSession].end_reason="replay";Persist();}
        public void Leave(){if(Loaded)Checkpoint(false);Loaded=false;InTree=false;}
    }
}
