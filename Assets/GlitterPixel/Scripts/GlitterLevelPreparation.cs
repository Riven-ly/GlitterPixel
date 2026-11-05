using System;
using System.Collections.Generic;
using System.IO;
using System.Threading.Tasks;

namespace GlitterPixel
{
    public sealed class GlitterPreparedBoard
    {
        public string LevelId,Error="";
        public GlitterBoard Board;
        public bool Completed,Success,Discarded;
        internal string artwork;
        internal byte[] bytes;
        internal Task<GlitterBoard> worker;
    }
    // LevelPrepareQueue request/dedup/discard/publish lifecycle. Imported GPB1 replaces native PNG generation.
    public sealed class GlitterLevelPreparation
    {
        readonly Dictionary<string,GlitterPreparedBoard> jobs=new Dictionary<string,GlitterPreparedBoard>();
        readonly Queue<GlitterPreparedBoard> pending=new Queue<GlitterPreparedBoard>();
        GlitterPreparedBoard active;
        public int StartedCount {get;private set;}
        public GlitterPreparedBoard Request(GlitterLevel level)
        {
            if(jobs.TryGetValue(level.level_id,out var old)&&(!old.Completed||old.Success&&!old.Discarded))return old;
            var job=new GlitterPreparedBoard{LevelId=level.level_id,artwork=level.artwork_id};jobs[level.level_id]=job;
            try{job.bytes=GlitterBoard.ReadBytes(level.artwork_id);}catch(FileNotFoundException e){job.Error=e.Message;job.Completed=true;return job;}
            pending.Enqueue(job);StartNext();return job;
        }
        void StartNext()
        {
            if(active!=null)return;while(pending.Count>0){var job=pending.Dequeue();if(job.Discarded)continue;active=job;StartedCount++;job.worker=Task.Run(()=>GlitterBoard.FromBytes(job.bytes,job.artwork));break;}
        }
        void CompleteActive()
        {
            var job=active;if(job.worker.IsFaulted)job.Error=job.worker.Exception.GetBaseException().Message;else if(!job.Discarded){job.Board=job.worker.Result;job.Success=true;}job.bytes=null;job.worker=null;job.Completed=true;active=null;
        }
        public void Tick(){if(active!=null&&active.worker.IsCompleted)CompleteActive();StartNext();}
        public GlitterBoard Load(GlitterLevel level)
        {return jobs.TryGetValue(level.level_id,out var job)&&job.Completed&&job.Success&&!job.Discarded?job.Board:GlitterBoard.Load(level.artwork_id);}
        public void Discard(string levelId)
        {
            if(!jobs.TryGetValue(levelId,out var job))return;job.Discarded=true;job.Success=false;job.Board=null;if(job!=active){job.Completed=true;jobs.Remove(levelId);}
        }
        public void Finish(){if(active==null)return;try{active.worker.Wait();}catch(AggregateException){}CompleteActive();pending.Clear();}
    }
}
