using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace GlitterPixel
{
    public sealed partial class GlitterApp
    {
        public GlitterPreferencesView preferencesView;
        public ShaderVariantCollection gameplayShaders;
        bool settingsModalHeld,skinModalHeld,skinSwitching,cycleBusy,restartBusy,returningHome;
        int skinReleaseFrame=-1,cycleReleaseFrame=-1,feedbackGeneration;
        string activeGemVariant="single";
        public bool SkinSwitching=>skinSwitching;
        public string SkinSwitchReason=>skinSwitching?"Finishing the switch…":Completing||restartBusy?"Skin changes are unavailable during completion.":FirstTutorialShowing?"Finish the tutorial first.":"";
        public void OpenSettings()
        {
            bool gameplay=gamePage.activeInHierarchy;
            if(Modal||returningHome||skinSwitching||gameplay&&(LevelIndex==0||tutorialPhase>0||Completing))return;
            Click();CancelTool();settingsModalHeld=true;RefreshSettings();settingsPanel.SetActive(true);preferencesView.OpenSettings(!gameplay);HideNavigationForBlock();ResetIdleHint();TickHardIntro();
        }
        public void CloseSettings()
        {if(!settingsPanel.activeSelf)return;Click();preferencesView.CloseSettings();LastInteraction=Time.unscaledTime;}
        internal void ToggleSetting(int i)
        {
            if(i==0){Player.vibration=!Player.vibration;Click();}
            if(i==1){if(Player.sound)Click();Player.sound=!Player.sound;if(Player.sound)Click();}
            if(i==2){Player.highlight=!Player.highlight;Click();}
            if(i==3){Player.autoSwitch=!Player.autoSwitch;if(!Player.autoSwitch)selectionGeneration++;Click();}
            Player.Save();board.Highlight=Player.highlight;board.MarkDirty();RefreshSettings();
        }
        void RefreshSettings()
        {
            bool[] values={Player.vibration,Player.sound,Player.highlight,Player.autoSwitch};
            for(int i=0;i<4;i++)preferencesView.SetToggle(i,values[i],settingsPanel.activeSelf);
        }
        public void ReturnHomeFromSettings()
        {if(returningHome)return;returningHome=true;ShowHomeCore(true);}
        void ResetPreferences()
        {
            settingsModalHeld=skinModalHeld=skinSwitching=cycleBusy=restartBusy=returningHome=false;skinReleaseFrame=cycleReleaseFrame=-1;
            settingsPanel.SetActive(false);skinPanel.SetActive(false);preferencesView.ResetMotion();
        }
        void TickPreferences(float delta)
        {
            if(preferencesView.Tick(delta))settingsModalHeld=false;
            if(skinReleaseFrame>=0&&Time.frameCount>=skinReleaseFrame){skinReleaseFrame=-1;skinModalHeld=false;}
            if(cycleReleaseFrame>=0&&Time.frameCount>=cycleReleaseFrame){cycleReleaseFrame=-1;cycleBusy=false;}
            preferencesView.SyncSkins(SkinSwitchReason);
            bool available=!Modal&&!cycleBusy&&SkinSwitchReason.Length==0;
            preferencesView.SetSkinEntryAvailable(available);
        }
        public void RestartLevel()
        {
            if(State==null||skinSwitching||restartBusy||Completing)return;restartBusy=true;
            EndProgressContext();ProgressStore.ClearProgress(Levels[LevelIndex].level_id);
            levelSave.order=Array.Empty<int>();levelSave.maxCombo=0;levelSave.onePassColors=0;levelSave.onePass=new GlitterOnePassSnapshot();levelSave.replayCount++;
            levelSave.lastAttemptReplayed=true;levelSave.attempted=false;
            // Totals remain cumulative in the original replay record; only progress and one-pass state are reset.
            State=null;Player.Save();LoadLevel(LevelIndex);
        }
        public void OpenSkins()
        {
            if(Modal||cycleBusy||SkinSwitchReason.Length>0)return;Click();skinModalHeld=true;skinPanel.SetActive(true);CancelTool();preferencesView.LayoutSkins();preferencesView.SyncSkins(SkinSwitchReason,true);NavigationStyleEntryPressed();HideNavigationForBlock();ResetIdleHint();TickHardIntro();
        }
        public void CloseSkins()
        {if(!skinPanel.activeSelf)return;skinPanel.SetActive(false);skinReleaseFrame=Time.frameCount+1;}
        public void UseGem()=>SelectSkin("gem");
        public void UseYarn()=>SelectSkin("yarn");
        public void UseShimmer()=>SelectSkin("shimmer");
        void SelectSkin(string id)
        {if(Modal&&!skinPanel.activeSelf)return;if(TrySwitchSkin(id,Player.gemVariant)){Click();CloseSkins();}}
        public void ToggleGemVariant()
        {if(SkinSwitchReason.Length>0)return;string variant=Player.gemVariant=="single"?"multiline":"single";if(TrySwitchSkin("gem",variant)){Click();CloseSkins();}}
        public void CycleSkin()
        {
            if(Modal||cycleBusy||SkinSwitchReason.Length>0)return;cycleBusy=true;
            string[] ids={"gem","yarn","shimmer"};string id=ids[(Array.IndexOf(ids,Player.skin)+1)%ids.Length];
            if(TrySwitchSkin(id,Player.gemVariant))Click();cycleReleaseFrame=Time.frameCount+1;NavigationStyleEntryPressed();
        }
        bool TrySwitchSkin(string id,string variant)
        {
            ClearDoubleTap();if(SkinSwitchReason.Length>0)return false;
            if(id==Player.skin&&(id!="gem"||variant==activeGemVariant))return true;
            var pendingGroups=new List<int>();foreach(int i in State.Order)if(!State.Arrived[i]&&!pendingGroups.Contains(State.Board.Groups[i]))pendingGroups.Add(State.Board.Groups[i]);
            bool pending=State.Visible<State.Count;skinSwitching=true;feedbackGeneration++;feedbacks=0;
            CancelTool();StopToolPresentation();hintGeneration++;if(board.IsHintMove)board.CancelMove();board.ClearHint();
            board.GetComponentInChildren<GlitterBoardInput>(true).CancelForStyle();
            judgmentFeedback.Stop();effects.ClearToolImpacts();loopSource.Stop();completionSource.Stop();
            ClearProgressFlights();pendingFillSources.Clear();State.Settle();Flights.Clear();Threads.Clear();bombWaves.Clear();shimmerFill.Clear();nextGemLane=0;
            Player.skin=id;Player.gemVariant=variant;activeGemVariant=variant;board.ChangeSkin(id);board.RefreshData();
            foreach(int group in pendingGroups)if(State.IsComplete(group)&&!groupNotified[group])
            {
                groupNotified[group]=true;State.Hidden[group]=true;
                int completedCount=judgmentComponents.TakeCompletedCount(group),completedTier=judgmentComponents.TakeCompletedTier(group);
#if UNITY_EDITOR
                ObserveJudgment("silent",group,count:completedCount,tier:completedTier);
#endif
                if(Selected==group)
                {if(Player.autoSwitch)StartCoroutine(AutoSelect(group,selectionGeneration,generation));else Selected=board.Selected=-1;}
            }
            SetupPalette(true);board.Selected=Selected;board.MarkDirty();ProgressSkinChanged();LaunchEntries.ActiveSelectionAccepted();
            if(pending)StartCoroutine(CompleteSkinSwitch(generation));else FinishSkinSwitch();return true;
        }
        IEnumerator CompleteSkinSwitch(int token)
        {yield return null;if(token==generation)FinishSkinSwitch();}
        void FinishSkinSwitch()
        {
            skinSwitching=false;
            if(State.Complete&&!Completing){Completing=true;StartCoroutine(CompleteLevel(generation));}
        }
    }
}
