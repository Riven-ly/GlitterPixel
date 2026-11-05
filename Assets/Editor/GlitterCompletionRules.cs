using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace GlitterPixel.Editor
{
    public static class GlitterCompletionRules
    {
        [Serializable] class InputCase
        {public long milliseconds;public int steps,maxCombo;public double average;public string comboGrade,skin,timeText,timeGrade,rating,message;public int[] picks;public bool messageCached;}
        [Serializable] class LedgerStep {public string name;public int balance,@base,multiplier;public bool bonusClaimed,settled;}
        [Serializable] class Reference {public InputCase[] cases;public LedgerStep[] ledger;public bool bonus,repeatedBonus;public int completedWithoutReceiptBalance,zeroRewardBalance;}
        [Serializable] class CaseResult {public long milliseconds;public string timeText,timeGrade,comboGrade,rating,message;public int randomCalls;}
        [Serializable] class Evidence
        {public string scope="19.2 actual C# model against original method harness; in-memory inputs only, no player file/scene/qualification changes; not whole settlement UI, save failure or Android proof";public bool completedWithoutReceipt,zeroReward,legacyWalletUnchanged,legacyInferred,emptyReceiptRoundTrip;public List<string> errors=new List<string>();public List<CaseResult> cases=new List<CaseResult>();public List<LedgerStep> ledger=new List<LedgerStep>();}
        [MenuItem("Glitter Pixel/Verify 19 completion rules")]
        public static void Verify()
        {
            var reference=JsonUtility.FromJson<Reference>(File.ReadAllText("work/glitter-pixel/verification/19-completion-native.json"));var evidence=new Evidence();
            void Check(bool ok,string reason){if(!ok)evidence.errors.Add(reason);}
            foreach(var input in reference.cases)
            {
                int index=0;var result=new GlitterCompletionSummary(input.milliseconds/1000.0,input.steps,input.average,input.maxCombo,input.comboGrade,input.skin,(min,max)=>{int value=input.picks[index++];Check(value>=min&&value<max,"Random range mismatch");return value;});
                Check(result.TimeText==input.timeText&&result.TimeGrade==input.timeGrade&&result.Rating==input.rating&&result.ComboGrade==input.comboGrade&&result.MaxCombo==input.maxCombo&&result.Message==input.message&&index==input.picks.Length&&input.messageCached,"Scoring/text/cache input "+input.milliseconds+" / "+input.skin);
                evidence.cases.Add(new CaseResult{milliseconds=input.milliseconds,timeText=result.TimeText,timeGrade=result.TimeGrade,comboGrade=result.ComboGrade,rating=result.Rating,message=result.Message,randomCalls=index});
            }
            var player=new GlitterPlayer{coins=200};var record=new GlitterLevelSave{id="fixture"};
            var serializedEmpty=JsonUtility.FromJson<GlitterLevelSave>(JsonUtility.ToJson(new GlitterLevelSave{id="round-trip"}));var roundTripPlayer=new GlitterPlayer{coins=200};evidence.emptyReceiptRoundTrip=serializedEmpty.CompletionReceipt==null&&roundTripPlayer.RecordCompletion(serializedEmpty,0,100,45,3)&&roundTripPlayer.coins==245&&serializedEmpty.CompletionReceipt.@base==45;Check(evidence.emptyReceiptRoundTrip,"Inline empty receipt blocked first grant");
            void Ledger(int index)
            {
                var receipt=record.completionCoins;var step=new LedgerStep{name=reference.ledger[index].name,balance=player.coins,@base=receipt.@base,multiplier=receipt.ad_multiplier,bonusClaimed=receipt.bonus_claimed,settled=receipt.settled};var expected=reference.ledger[index];
                Check(step.balance==expected.balance&&step.@base==expected.@base&&step.multiplier==expected.multiplier&&step.bonusClaimed==expected.bonusClaimed&&step.settled==expected.settled,"Receipt "+step.name);evidence.ledger.Add(step);
            }
            Check(player.RecordCompletion(record,0,100,45,3),"First base grant");Ledger(0);Check(record.completionCoins.BeforeCollection(player.coins)==200,"Held base balance");
            Check(!player.RecordCompletion(record,0,100,50,9),"Repeated completion changed frozen receipt");Ledger(1);
            Check(record.completionCoins.ClaimBonus(ref player.coins)==reference.bonus,"First bonus claim");Ledger(2);Check(record.completionCoins.BeforeCollection(player.coins)==player.coins,"Settled balance");
            Check(record.completionCoins.ClaimBonus(ref player.coins)==reference.repeatedBonus,"Repeated bonus claim");Ledger(3);
            var completedPlayer=new GlitterPlayer{coins=200};var completedRecord=new GlitterLevelSave{id="fixture",completed=true};completedPlayer.RecordCompletion(completedRecord,0,100,45,3);evidence.completedWithoutReceipt=completedPlayer.coins==reference.completedWithoutReceiptBalance&&completedRecord.CompletionReceipt==null;Check(evidence.completedWithoutReceipt,"Completed without receipt was credited");
            var zeroPlayer=new GlitterPlayer{coins=200};var zeroRecord=new GlitterLevelSave{id="fixture"};zeroPlayer.RecordCompletion(zeroRecord,0,100,0,3);evidence.zeroReward=zeroPlayer.coins==reference.zeroRewardBalance&&zeroRecord.CompletionReceipt==null;Check(evidence.zeroReward,"Zero reward created a receipt");
            var legacyPlayer=new GlitterPlayer{coins=245};var legacyRecord=new GlitterLevelSave{id="fixture",completed=true,coinsGranted=true};legacyRecord.RestoreLegacyReceipt(new GlitterLevel{level_id="fixture",difficulty=1},new GlitterConfig());evidence.legacyWalletUnchanged=legacyPlayer.coins==245;evidence.legacyInferred=legacyRecord.completionCoins.inferredLegacy;Check(evidence.legacyWalletUnchanged&&evidence.legacyInferred,"Legacy inference changed wallet or lost provenance");
            File.WriteAllText("work/glitter-pixel/verification/19-completion-rules.json",JsonUtility.ToJson(evidence,true));Debug.Log("[GlitterPixel 19.2] Rule comparison errors: "+evidence.errors.Count);
        }
    }
}
