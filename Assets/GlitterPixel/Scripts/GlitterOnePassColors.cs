using System;
using System.Collections.Generic;

namespace GlitterPixel
{
    [Serializable] public sealed class GlitterOnePassSnapshot
    {
        public int version;
        public string fingerprint="";
        public int[] statuses=Array.Empty<int>(),history=Array.Empty<int>();
        public int active_group=-1,current_combo,max_combo;
    }

    // one_pass_color_stats.gd. Selection interruption is also the judgment combo reset condition.
    public sealed class GlitterOnePassColors
    {
        const int Untouched=0,Active=1,Interrupted=2,Complete=3;
        int[] totals,statuses;
        readonly List<int> history=new List<int>();
        readonly HashSet<int> partialGroups=new HashSet<int>();
        public int ActiveGroup {get;private set;}=-1;
        public int CurrentCombo {get;private set;}
        public int MaxCombo {get;private set;}
        public void Restore(GlitterOnePassSnapshot saved,string fingerprint,int[] groupTotals,int[] colored)
        {
            totals=(int[])groupTotals.Clone();statuses=new int[totals.Length];ActiveGroup=-1;CurrentCombo=MaxCombo=0;history.Clear();partialGroups.Clear();
            bool matches=(saved.version==1||saved.version==2)&&saved.fingerprint==fingerprint;
            for(int group=0;group<totals.Length;group++)
            {
                int count=group<colored.Length?colored[group]:0,old=matches&&group<saved.statuses.Length?saved.statuses[group]:Untouched;
                if(count>0&&count<totals[group])partialGroups.Add(group);
                if(count<=0)statuses[group]=old==Interrupted||old==Complete?Interrupted:Untouched;
                else if(totals[group]>0&&count>=totals[group]&&old==Complete)statuses[group]=Complete;
                else if(count<totals[group]&&old==Active)statuses[group]=Active;
                else statuses[group]=Interrupted;
            }
            if(matches&&saved.version==2)
            {
                var seen=new HashSet<int>();
                foreach(int group in saved.history)
                {
                    if(group<0||group>=totals.Length||totals[group]<=0||statuses[group]!=Complete||!seen.Add(group)){BreakCombo();continue;}
                    RecordCompletion(group);
                }
                int restored=saved.active_group;
                if(restored>=0&&restored<totals.Length&&restored<colored.Length&&colored[restored]>0&&colored[restored]<totals[restored]&&(statuses[restored]==Active||statuses[restored]==Interrupted))ActiveGroup=restored;
            }
            else if(matches&&saved.version==1)
            {for(int group=0;group<statuses.Length;group++)if(statuses[group]==Active){ActiveGroup=group;break;}}
        }
        public bool SelectColor(int group,bool manual=true)
        {
            if(ActiveGroup==group)return false;int previous=ActiveGroup;
            if(manual&&previous>=0){if(statuses[previous]==Active)statuses[previous]=Interrupted;BreakCombo();}
            ActiveGroup=partialGroups.Contains(group)?group:-1;
            return previous!=ActiveGroup||(manual&&previous>=0);
        }
        public bool BeginFill(int group,int coloredBefore,bool trackSelection=true)
        {
            if(group<0||group>=statuses.Length||totals[group]<=0||statuses[group]==Complete)return false;
            bool changed=trackSelection&&SelectColor(group,false);
            if(statuses[group]==Untouched){statuses[group]=coloredBefore==0?Active:Interrupted;changed=true;}
            partialGroups.Add(group);
            if(trackSelection&&(statuses[group]==Active||statuses[group]==Interrupted)&&ActiveGroup!=group){ActiveGroup=group;changed=true;}
            return changed;
        }
        public bool FinishFill(int group,bool completed)
        {
            if(!completed||group<0||group>=statuses.Length)return false;bool wasPartial=partialGroups.Remove(group);
            if(statuses[group]!=Active){if(ActiveGroup==group){ActiveGroup=-1;return true;}return wasPartial;}
            statuses[group]=Complete;if(ActiveGroup==group)ActiveGroup=-1;RecordCompletion(group);return true;
        }
        void RecordCompletion(int group){history.Add(group);CurrentCombo++;MaxCombo=Math.Max(MaxCombo,CurrentCombo);}
        void BreakCombo(){CurrentCombo=0;if(history.Count>0&&history[history.Count-1]!=-1)history.Add(-1);}
        public GlitterOnePassSnapshot Snapshot(string fingerprint)=>new GlitterOnePassSnapshot{version=2,fingerprint=fingerprint,statuses=(int[])statuses.Clone(),history=history.ToArray(),active_group=ActiveGroup,current_combo=CurrentCombo,max_combo=MaxCombo};
        public int CompletedCount {get{int count=0;for(int group=0;group<statuses.Length;group++)if(totals[group]>0&&statuses[group]==Complete)count++;return count;}}
        public int TotalCount {get{int count=0;foreach(int total in totals)if(total>0)count++;return count;}}
        public string Grade=>TotalCount<=0?"B":MaxCombo*100>=TotalCount*80?"S":MaxCombo*100>=TotalCount*50?"A":"B";
    }
}
