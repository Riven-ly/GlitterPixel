using System;
using System.Collections.Generic;
using System.Linq;

namespace GlitterPixel
{
    [Serializable] public sealed class GlitterPlaySession
    {
        public long started_at_unix_ms,elapsed_ms;
        public int hint_uses;
        public string end_reason="";
        public GlitterPlaySession Copy()=>new GlitterPlaySession{started_at_unix_ms=started_at_unix_ms,elapsed_ms=elapsed_ms,hint_uses=hint_uses,end_reason=end_reason};
    }
    public partial class GlitterLevelSave
    {
        public int statisticsVersion;
        public bool statisticsLegacyInferred;
        public long elapsedMs;
        public List<GlitterPlaySession> playSessions=new List<GlitterPlaySession>();
        public double ElapsedSeconds=>statisticsVersion>=1?Math.Max(0,elapsedMs)/1000.0:Math.Max(0,elapsed);
        public void EnsureStatistics()
        {
            if(statisticsVersion>=1)return;
            elapsedMs=Math.Max(0,(long)Math.Round((double)Math.Max(0,elapsed)*1000,MidpointRounding.AwayFromZero));statisticsVersion=1;statisticsLegacyInferred=true;
            if(playSessions==null)playSessions=new List<GlitterPlaySession>();
        }
        public static bool HasUnfinishedPlayRecord(GlitterLevelSave record,bool completedBitmap)
        {
            if(completedBitmap||record.completed)return false;
            if(record.playSessions!=null&&record.playSessions.Count>0)return record.playSessions[record.playSessions.Count-1].end_reason!="replay";
            if(record.statisticsLegacyInferred&&record.lastAttemptReplayed)return false;
            return record.elapsedMs>0||record.hintUses>0||record.statisticsLegacyInferred&&record.attempted;
        }
    }
}
