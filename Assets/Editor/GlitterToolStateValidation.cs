using System;
using System.IO;
using System.Reflection;
using UnityEditor;
using UnityEngine;

namespace GlitterPixel.Editor
{
    [InitializeOnLoad]
    public static class GlitterToolStateValidation
    {
        const string Key="GlitterPixel.ToolStateValidation.",Profile="GlitterPixel17PreviewSave",Campaign="GlitterPixel18PreviewGroup",Unset="__UNSET__";
        const string ReportPath="work/glitter-pixel/verification/tool-state-runtime.json";
        [Serializable] sealed class Report
        {
            public bool passed,lockedBefore,lockedAfterCompletion,lockedAfterRefresh,unlockedOnNext,inventoryImmediate,profileRestored;
            public int stage,playerLevelBefore,playerLevelAfter,unlockedLevelAfter,bombsBefore,bombsAfter;
            public string profilePath="",error="";
        }
        static GlitterUIFlow flow;
        static GlitterGameplayPanel panel;
        static int frame=-1,frames,waitUntil;
        static bool Active=>SessionState.GetBool(Key+"Active",false);
        static Report Read()=>JsonUtility.FromJson<Report>(SessionState.GetString(Key+"Report",JsonUtility.ToJson(new Report())));
        static void Save(Report report)=>SessionState.SetString(Key+"Report",JsonUtility.ToJson(report));
        static void Require(bool condition,string message){if(!condition)throw new InvalidOperationException(message);}
        static GlitterToolStateValidation()
        {
            EditorApplication.update+=Tick;EditorApplication.playModeStateChanged+=OnPlayState;
            EditorApplication.delayCall+=()=>{if(Active&&!EditorApplication.isPlayingOrWillChangePlaymode&&Read().stage==99)Restore();};
        }
        [MenuItem("Glitter Pixel/Verification/Tool state and level unlock (isolated profile)")]
        public static void Run()
        {
            Require(!EditorApplication.isPlayingOrWillChangePlaymode&&!EditorApplication.isCompiling,"Start from stable Edit mode.");
            Require(!Active&&!SessionState.GetBool("GlitterPixel.OwnedConsole.Active",false),"An isolated preview is already active.");
            SessionState.SetString(Key+"Profile",SessionState.GetString(Profile,Unset));
            SessionState.SetInt(Key+"Campaign",SessionState.GetInt(Campaign,int.MinValue));
            SessionState.SetBool(Key+"Paused",EditorApplication.isPaused);
            SessionState.SetString(Key+"Deadline",DateTime.UtcNow.AddSeconds(90).Ticks.ToString());
            SessionState.SetBool(Key+"Active",true);Save(new Report());
            try{GlitterConsolePreview.Start(GlitterConfig.Load().BombUnlockLevel-1,1,"gem");}
            catch(Exception error){Finish(false,error.ToString());if(!EditorApplication.isPlayingOrWillChangePlaymode)Restore();}
        }
        static void OnPlayState(PlayModeStateChange state)
        {
            if(!Active)return;
            if(state==PlayModeStateChange.EnteredPlayMode){frame=-1;frames=0;EditorApplication.isPaused=false;}
            if(state==PlayModeStateChange.ExitingPlayMode&&Read().stage!=99)Finish(false,"Play exited before validation completed.");
            if(state==PlayModeStateChange.EnteredEditMode)EditorApplication.delayCall+=Restore;
        }
        static bool BombLocked()=>!panel.toolIcons[1].gameObject.activeSelf&&panel.toolLocks[1].gameObject.activeSelf&&panel.toolLockLabels[1].gameObject.activeSelf&&!panel.toolBadges[1].gameObject.activeSelf;
        static void Tick()
        {
            if(!Active||!EditorApplication.isPlaying||Read().stage==99)return;
            try
            {
                Require(DateTime.UtcNow.Ticks<long.Parse(SessionState.GetString(Key+"Deadline","0")),"Tool state validation timed out.");
                EditorApplication.QueuePlayerLoopUpdate();if(frame==Time.frameCount)return;frame=Time.frameCount;frames++;
                var report=Read();
                if(report.stage==0)
                {
                    flow=UnityEngine.Object.FindObjectOfType<GlitterUIFlow>();
                    if(!flow||!flow.IsInitialized||flow.Session?.State==null)return;
                    Require(SessionState.GetBool("GlitterPixel.OwnedConsole.Active",false),"The isolated preview is not active.");
                    report.profilePath=flow.Session.Player.LoadedProfilePath;
                    Require(report.profilePath==SessionState.GetString(Profile,Unset),"Session is not using the isolated profile.");
                    Require(flow.Session.Config.BombUnlockLevel==6,"This fixture expects bomb unlock at level 6.");
                    flow.ShowGameplay(4);waitUntil=frames+5;report.stage=1;
                }
                else if(report.stage==1)
                {
                    if(frames<waitUntil)return;panel=UIManager.Instance.GetUI<GlitterGameplayPanel>();
                    if(!panel||!panel.isOpen||panel.State==null||panel.LevelIndex!=4)return;
                    report.playerLevelBefore=flow.Session.Player.currentLevel;
                    report.lockedBefore=BombLocked();Require(report.lockedBefore,"Bomb was already unlocked in level 5.");
                    var state=flow.Session.State;
                    for(int i=0;i<state.Board.Groups.Length;i++)if(state.CanFill(i)){state.Commit(i);state.Arrive(i);}
                    Require(flow.Session.FinalizeCompletion()!=null,"The completed board did not finalize.");
                    report.playerLevelAfter=flow.Session.Player.currentLevel;report.unlockedLevelAfter=flow.Session.UnlockedLevel;
                    Require(report.playerLevelBefore==4&&report.playerLevelAfter==5&&report.unlockedLevelAfter==6,"Completion did not advance the isolated player from level 5 to level 6.");
                    waitUntil=frames+5;report.stage=2;
                }
                else if(report.stage==2)
                {
                    if(frames<waitUntil)return;
                    Require(panel.LevelIndex==4,"Gameplay unexpectedly changed levels.");
                    report.lockedAfterCompletion=BombLocked();Require(report.lockedAfterCompletion,"Bomb unlocked on the completed level-5 page.");
                    var refresh=typeof(GlitterGameplayPanel).GetMethod("RefreshInventory",BindingFlags.Instance|BindingFlags.NonPublic);
                    Require(refresh!=null,"RefreshInventory could not be found.");refresh.Invoke(panel,null);
                    report.lockedAfterRefresh=BombLocked();Require(report.lockedAfterRefresh,"Explicit inventory refresh unlocked bomb on level 5.");
                    flow.ShowGameplay(5);waitUntil=frames+5;report.stage=3;
                }
                else if(report.stage==3)
                {
                    if(frames<waitUntil)return;panel=UIManager.Instance.GetUI<GlitterGameplayPanel>();
                    if(!panel||!panel.isOpen||panel.LevelIndex!=5)return;
                    report.unlockedOnNext=panel.toolIcons[1].gameObject.activeSelf&&!panel.toolLocks[1].gameObject.activeSelf&&!panel.toolLockLabels[1].gameObject.activeSelf;
                    Require(report.unlockedOnNext,"Bomb did not unlock after entering level 6.");
                    report.bombsBefore=flow.Session.CountTool("bomb");
                    Require(flow.Session.GrantTool("bomb",1)!=null,"The isolated inventory grant failed.");
                    report.bombsAfter=flow.Session.CountTool("bomb");
                    report.inventoryImmediate=report.bombsAfter==report.bombsBefore+1&&panel.toolCounts[1].text==report.bombsAfter.ToString();
                    Require(report.inventoryImmediate,"InventoryChanged did not update the quantity immediately.");
                    Save(report);Finish(true,"");return;
                }
                Save(report);
            }
            catch(Exception error){Finish(false,error.ToString());}
        }
        static void Finish(bool passed,string error)
        {
            var report=Read();report.passed=passed;report.error=error;report.stage=99;Save(report);
            if(EditorApplication.isPlayingOrWillChangePlaymode)EditorApplication.isPlaying=false;
        }
        static void Restore()
        {
            if(!Active||EditorApplication.isPlayingOrWillChangePlaymode)return;
            var report=Read();report.profileRestored=!SessionState.GetBool("GlitterPixel.OwnedConsole.Active",false)&&
                SessionState.GetString(Profile,Unset)==SessionState.GetString(Key+"Profile",Unset)&&SessionState.GetInt(Campaign,int.MinValue)==SessionState.GetInt(Key+"Campaign",int.MinValue);
            report.passed&=report.profileRestored;EditorApplication.isPaused=SessionState.GetBool(Key+"Paused",false);
            Directory.CreateDirectory(Path.GetDirectoryName(ReportPath));File.WriteAllText(ReportPath,JsonUtility.ToJson(report,true));
            SessionState.EraseBool(Key+"Active");SessionState.EraseBool(Key+"Paused");SessionState.EraseString(Key+"Report");SessionState.EraseString(Key+"Deadline");SessionState.EraseString(Key+"Profile");SessionState.EraseInt(Key+"Campaign");
            flow=null;panel=null;
            if(report.passed)Debug.Log("[Tool State] Passed: "+ReportPath);else Debug.LogError("[Tool State] Failed: "+report.error+" "+ReportPath);
        }
    }
}
