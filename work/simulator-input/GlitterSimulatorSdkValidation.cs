using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.EventSystems;

namespace GlitterPixel.Editor
{
    [InitializeOnLoad]
    public static class GlitterSimulatorInputValidation
    {
        const string Key="GlitterPixel.SimulatorInputValidation.";
        const string Profile="GlitterPixel17PreviewSave",Campaign="GlitterPixel18PreviewGroup",Unset="__UNSET__";
        const string ReportPath="work/simulator-input/fix-report.json";
        [Serializable] sealed class Report
        {
            public bool passed,doubleTap,canceled,profileRestored,sourceCleared;
            public int stage,queued,taps,beforeCount,afterCount,initialGroup,targetGroup,selectedGroup;
            public string profilePath="",error="",sdkCounts="";
            public Vector2 point;
        }
        static GlitterUIFlow flow;
        static GlitterGameplayPanel panel;
        static int frames,lastFrame=-1,waitUntil,taps;
        static Vector2 point;

        static GlitterSimulatorInputValidation()
        {
            EditorApplication.update+=Tick;
            EditorApplication.playModeStateChanged+=OnPlayState;
            EditorApplication.delayCall+=()=>{if(Active&&!EditorApplication.isPlayingOrWillChangePlaymode&&Read().stage==99)Restore();};
        }
        static bool Active=>SessionState.GetBool(Key+"Active",false);
        static Report Read()=>JsonUtility.FromJson<Report>(SessionState.GetString(Key+"Report",JsonUtility.ToJson(new Report())));
        static void Save(Report report)=>SessionState.SetString(Key+"Report",JsonUtility.ToJson(report));
        static void Require(bool condition,string message){if(!condition)throw new InvalidOperationException(message);}

        [MenuItem("Glitter Pixel/Verification/Simulator queued double tap (isolated profile)")]
        public static void Run()
        {
            Require(!EditorApplication.isPlayingOrWillChangePlaymode&&!EditorApplication.isCompiling,"Start from stable Edit mode.");
            Require(!Active&&!SessionState.GetBool("GlitterPixel.OwnedConsole.Active",false),"An isolated preview is already active.");
            SessionState.SetString(Key+"Profile",SessionState.GetString(Profile,Unset));
            SessionState.SetInt(Key+"Campaign",SessionState.GetInt(Campaign,int.MinValue));
            SessionState.SetString(Key+"Deadline",DateTime.UtcNow.AddSeconds(90).Ticks.ToString());
            SessionState.SetBool(Key+"Active",true);Save(new Report());
            try{GlitterConsolePreview.Start(3,1,"gem");}
            catch(Exception error){var report=Read();report.error=error.ToString();report.stage=99;Save(report);Restore();throw;}
        }
        [MenuItem("Glitter Pixel/Verification/Simulator SDK double tap (isolated profile)")]
        public static void RunSdk()
        {Run();SessionState.SetBool(Key+"Sdk",true);}
        [MenuItem("Glitter Pixel/Verification/Simulator legacy baseline (isolated profile)")]
        public static void RunLegacy()
        {RunSdk();SessionState.SetBool(Key+"Legacy",true);}
        static void OnPlayState(PlayModeStateChange state)
        {
            if(!Active)return;
            if(state==PlayModeStateChange.EnteredPlayMode){frames=0;lastFrame=-1;}
            if(state==PlayModeStateChange.ExitingPlayMode)
            {
                var report=Read();
                if(report.stage!=99){report.error="Play exited before validation completed.";report.stage=99;Save(report);}
                Cleanup();
            }
            if(state==PlayModeStateChange.EnteredEditMode)EditorApplication.delayCall+=Restore;
        }
        static void Tick()
        {
            if(!Active||!EditorApplication.isPlaying||Read().stage==99)return;
            try
            {
                Require(DateTime.UtcNow.Ticks<long.Parse(SessionState.GetString(Key+"Deadline","0")),"Simulator input regression timed out.");
                EditorApplication.QueuePlayerLoopUpdate();
                if(lastFrame==Time.frameCount)return;lastFrame=Time.frameCount;frames++;
                var report=Read();
                if(report.stage==0)
                {
                    flow=UnityEngine.Object.FindObjectOfType<GlitterUIFlow>();
                    if(!flow||!flow.IsInitialized||flow.Session?.State==null)return;
                    report.profilePath=flow.Session.Player.LoadedProfilePath;
                    Require(SessionState.GetBool("GlitterPixel.OwnedConsole.Active",false),"The isolated preview profile is not active.");
                    flow.ShowGameplay(2);waitUntil=frames+5;report.stage=1;
                }
                else if(report.stage==1)
                {
                    if(frames<waitUntil)return;
                    panel=UIManager.Instance.GetUI<GlitterGameplayPanel>();
                    if(!panel||!panel.isOpen||panel.State==null)return;
                    Require(panel.LevelIndex==2&&!panel.InputBlocked&&!panel.TutorialCapturesPointer,"Gameplay input is blocked.");
                    var state=panel.State;int target=-1;
                    for(int i=0;i<state.Board.Groups.Length;i++)if(state.CanFill(i)&&state.Board.Groups[i]!=panel.Selected){target=i;break;}
                    Require(target>=0,"No other-color cell is available.");
                    var cell=state.Board.Cell(target);var board=panel.board;board.Zoom=board.MaxZoom;
                    board.Pan=new Vector2(cell.x+.5f-state.Board.Width*.5f,cell.y+.5f-state.Board.Height*.5f);board.SetTutorialView();
                    Canvas.ForceUpdateCanvases();point=board.ScreenCenter(target);
                    var camera=GlitterUICoordinates.CameraFor(board.viewport);
                    Require(camera&&camera.pixelRect.Contains(point),"The target is outside the actual game camera.");
                    Require(board.ScreenCell(point)==cell,"The board coordinate round trip failed.");
                    var hits=new List<RaycastResult>();EventSystem.current.RaycastAll(new PointerEventData(EventSystem.current){position=point},hits);
                    Require(hits.Count>0&&hits[0].gameObject==panel.boardInput.gameObject,"The target is covered instead of hitting BoardCanvasMask.");
                    report.point=point;report.initialGroup=panel.Selected;report.targetGroup=state.Board.Groups[target];report.beforeCount=state.Count;
                    taps=0;panel.boardInput.Tapped+=OnTap;
                    if(SessionState.GetBool(Key+"Sdk",false))GlitterSimulatorSdkBurst.Start(target,SessionState.GetBool(Key+"Legacy",false));
                    else
                    {
                        GlitterSimulatorBaseInput.Install(EventSystem.current);GlitterTouchInput.BeginSimulation();
                        Touch(TouchPhase.Began);Touch(TouchPhase.Ended);Touch(TouchPhase.Began);Touch(TouchPhase.Ended);
                    }
                    report.queued=4;report.stage=2;waitUntil=frames+5;
                }
                else if(report.stage==2)
                {
                    if(frames<waitUntil)return;
                    if(SessionState.GetBool(Key+"Sdk",false))
                    {
                        report.sdkCounts=GlitterSimulatorSdkBurst.LastReport;
                        if(!report.sdkCounts.StartsWith("PASS")&&!report.sdkCounts.StartsWith("FAIL")&&!report.sdkCounts.StartsWith("ERROR"))return;
                        Require(report.sdkCounts.StartsWith("PASS"),report.sdkCounts);
                    }
                    report.taps=taps;report.selectedGroup=panel.Selected;report.afterCount=panel.State.Count;
                    Require(taps==2,"Queued double tap produced "+taps+" taps; expected exactly two.");
                    Require(panel.Selected==report.targetGroup,"The second tap did not switch the selected color.");
                    Require(panel.State.Count==report.beforeCount,"Switching colors unexpectedly filled cells.");
                    Require(!panel.boardInput.PointerActive,"The released board pointer is still active.");
                    report.doubleTap=true;Touch(TouchPhase.Began);Touch(TouchPhase.Canceled);
                    report.queued+=2;report.stage=3;waitUntil=frames+3;
                }
                else if(report.stage==3)
                {
                    if(frames<waitUntil)return;
                    Require(taps==2&&panel.State.Count==report.beforeCount&&!panel.boardInput.PointerActive,"Canceled touch generated a tap or left input active.");
                    report.canceled=true;report.taps=taps;report.afterCount=panel.State.Count;Save(report);Finish(true,"");return;
                }
                Save(report);
            }
            catch(Exception error){Finish(false,error.ToString());}
        }
        static void OnTap(Vector2 position,bool shortTap)=>taps++;
        static void Touch(TouchPhase phase)=>GlitterTouchInput.EnqueueSimulatorTouch(0,point,phase);
        static void Cleanup()
        {if(panel)panel.boardInput.Tapped-=OnTap;GlitterTouchInput.ResetSimulation();}
        static void Finish(bool passed,string error)
        {
            var report=Read();report.passed=passed;report.error=error;report.stage=99;Save(report);
            Cleanup();EditorApplication.isPlaying=false;
        }
        static void Restore()
        {
            if(!Active||EditorApplication.isPlayingOrWillChangePlaymode)return;
            Cleanup();var report=Read();
            report.profileRestored=!SessionState.GetBool("GlitterPixel.OwnedConsole.Active",false)&&
                SessionState.GetString(Profile,Unset)==SessionState.GetString(Key+"Profile",Unset)&&
                SessionState.GetInt(Campaign,int.MinValue)==SessionState.GetInt(Key+"Campaign",int.MinValue);
            report.sourceCleared=!GlitterTouchInput.IsSimulated;report.passed&=report.profileRestored&&report.sourceCleared;
            Directory.CreateDirectory(Path.GetDirectoryName(ReportPath));File.WriteAllText(ReportPath,JsonUtility.ToJson(report,true));
            SessionState.EraseBool(Key+"Active");SessionState.EraseString(Key+"Report");SessionState.EraseString(Key+"Deadline");
            SessionState.EraseString(Key+"Profile");SessionState.EraseInt(Key+"Campaign");
            SessionState.EraseBool(Key+"Sdk");
            SessionState.EraseBool(Key+"Legacy");
            flow=null;panel=null;
            if(report.passed)Debug.Log("[Simulator Input] Passed: "+ReportPath);else Debug.LogError("[Simulator Input] Failed: "+report.error+" "+ReportPath);
        }
    }
}
