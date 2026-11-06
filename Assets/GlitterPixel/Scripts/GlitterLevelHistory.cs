using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace GlitterPixel
{
    public partial class GlitterPlayer
    {
        public bool IsLevelCompleted(string id)=>levels.Any(record=>record.id==id&&record.completed);
        internal void InheritLevelHistory(GlitterLevelSave target,GlitterLevelSave source)
        {
            if(source==null)return;target.inheritedArtwork=source.artwork;
            target.elapsed=source.elapsed;target.hintUses=source.hintUses;target.replayCount=source.replayCount;target.attempted=source.attempted;target.lastAttemptReplayed=source.lastAttemptReplayed;
            target.statisticsVersion=source.statisticsVersion;target.statisticsLegacyInferred=source.statisticsLegacyInferred;target.elapsedMs=source.elapsedMs;target.playSessions=source.playSessions==null?new System.Collections.Generic.List<GlitterPlaySession>():source.playSessions.Select(session=>session.Copy()).ToList();
            target.maxCombo=source.maxCombo;target.onePassColors=source.onePassColors;target.onePass=JsonUtility.FromJson<GlitterOnePassSnapshot>(JsonUtility.ToJson(source.onePass??new GlitterOnePassSnapshot()));
            target.floatingAttempt=source.floatingAttempt;target.floatingSeen=source.floatingSeen;
            target.rewardedColorGroups=source.rewardedColorGroups==null?new List<int>():new List<int>(source.rewardedColorGroups);
            target.completed=source.completed;target.coinsGranted=source.coinsGranted;target.bonusGranted=source.bonusGranted;target.coinsCollected=source.coinsCollected;target.completionCoins=source.completionCoins;
            target.completionSkin=source.completionSkin;target.completionVariant=source.completionVariant;target.completionStyleInferred=source.completionStyleInferred;
        }
        internal void ShareLevelCompletion(GlitterLevelSave target)
        {
            var others=levels.Where(record=>record.id==target.id&&record!=target).ToArray();target.completed|=others.Any(record=>record.completed);target.coinsGranted|=others.Any(record=>record.coinsGranted);target.bonusGranted|=others.Any(record=>record.bonusGranted);target.coinsCollected|=others.Any(record=>record.coinsCollected);
            var rewarded=new HashSet<int>(target.rewardedColorGroups??new List<int>());
            foreach(var other in others)rewarded.UnionWith(other.rewardedColorGroups??new List<int>());
            target.rewardedColorGroups=rewarded.OrderBy(group=>group).ToList();
            foreach(var other in others)other.rewardedColorGroups=target.rewardedColorGroups;
            if(target.CompletionReceipt==null){var receipt=others.LastOrDefault(record=>record.CompletionReceipt!=null);if(receipt!=null)target.completionCoins=receipt.completionCoins;}
            if(string.IsNullOrEmpty(target.completionSkin)){var style=others.LastOrDefault(record=>!string.IsNullOrEmpty(record.completionSkin));if(style!=null){target.completionSkin=style.completionSkin;target.completionVariant=style.completionVariant;target.completionStyleInferred=style.completionStyleInferred;}}
        }
        internal void ResetUnfinishedStatistics(string id)
        {
            foreach(var record in levels.Where(record=>record.id==id))
            {record.elapsed=0;record.elapsedMs=0;record.playSessions=new System.Collections.Generic.List<GlitterPlaySession>();record.statisticsVersion=1;record.statisticsLegacyInferred=false;record.hintUses=record.replayCount=record.maxCombo=record.onePassColors=0;record.attempted=record.lastAttemptReplayed=false;record.onePass=new GlitterOnePassSnapshot();}
        }
    }
}
