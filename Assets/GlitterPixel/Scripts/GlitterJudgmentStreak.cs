using System.Collections.Generic;

namespace GlitterPixel
{
    // judgment_component_streak.gd: counts only manual components since this color selection.
    public sealed class GlitterJudgmentStreak
    {
        int group=-1,count;
        readonly Dictionary<int,int> completedCounts=new Dictionary<int,int>();
        readonly Dictionary<int,int> completedTiers=new Dictionary<int,int>();
        public void SelectColor(int value)
        {if(value==group)return;group=value;count=0;}
        public void RecordBlock(int value,bool completed)
        {
            if(value<0||value!=group||completedCounts.ContainsKey(value))return;
            count++;if(completed)completedCounts[value]=count;
        }
        public int UnassignedCompletedCount(int value)
        {return completedTiers.ContainsKey(value)?0:completedCounts.TryGetValue(value,out int result)?result:0;}
        public void SetCompletedTier(int value,int tier)
        {if(completedCounts.ContainsKey(value)&&!completedTiers.ContainsKey(value))completedTiers[value]=tier;}
        public int TakeCompletedTier(int value)
        {completedTiers.TryGetValue(value,out int tier);completedTiers.Remove(value);return tier;}
        public int TakeCompletedCount(int value)
        {completedCounts.TryGetValue(value,out int result);completedCounts.Remove(value);return result;}
        public void Reset()
        {group=-1;count=0;completedCounts.Clear();completedTiers.Clear();}
    }
}
