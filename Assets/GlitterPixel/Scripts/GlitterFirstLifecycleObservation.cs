#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;

namespace GlitterPixel
{
    public sealed partial class GlitterFillObservation
    {
        [Serializable] class FirstLifecycleSample
        {public float time,zoom,doubleTime;public int phase,selected,hints,committed;public bool guide,tutorialDone,moving;}
        [Serializable] class FirstLifecycleShot{public string name;public FirstLifecycleSample sample;}
        [Serializable] class FirstLifecycleEvidence
        {
            public string scope,path,savePath,checkpoint,error;public int initialSelection,hintsBefore,hintsAfter,count,invalidCell=-1;
            public bool resumedTarget,freeFocusDidNotSpend,invalidDidNotFillOrSeedDouble,lessonCompleted,orderPreserved,savedProgressSkipped,fixtureFieldAbsent;
            public List<FirstLifecycleSample> samples=new List<FirstLifecycleSample>();public List<FirstLifecycleShot> poses=new List<FirstLifecycleShot>();public string[] screenshots;
        }
        FirstLifecycleEvidence firstLifecycle;bool firstLifecycleSampling;
        FirstLifecycleSample FirstLifecycleSampleNow()=>new FirstLifecycleSample{time=Time.unscaledTime-started,zoom=app.board.Zoom,doubleTime=FirstField<float>("doubleTime"),phase=FirstField<int>("tutorialPhase"),selected=app.Selected,hints=app.Player.hints,committed=app.State.Count,guide=app.referenceGuide.VisualVisible,tutorialDone=app.Player.tutorialDone,moving=app.board.Moving};
        public void BeginFirstLifecycle(GlitterApp owner,string path)
        {
            app=owner;itemId="17.7";firstLifecycle=new FirstLifecycleEvidence{path=path,savePath=GlitterPlayer.SavePath,scope=path=="cancel"?"17.7 fresh first tutorial, actual free-focus cancellation/resume and invalid-tap routing; no profile flags assigned":"17.7 compatibility INPUT FIXTURE: genuine first-fill order with tutorialDone field omitted, explicitly not emulator/private data or naturally obtained qualification"};
            Application.logMessageReceived+=FirstLifecycleLog;StartCoroutine(ObserveFirstLifecycle());
        }
        void FirstLifecycleLog(string message,string stack,LogType type)
        {if(firstLifecycle!=null&&string.IsNullOrEmpty(firstLifecycle.error)&&(type==LogType.Error||type==LogType.Exception)&&stack.Contains("GlitterPixel")){firstLifecycle.error=message;finishing=true;}}
        IEnumerator ObserveFirstLifecycle()
        {
            while(app.State==null)yield return null;started=Time.unscaledTime;firstLifecycleSampling=true;IsolateGuideInput();StartCoroutine(Capture());firstLifecycle.initialSelection=app.Selected;firstLifecycle.hintsBefore=app.Player.hints;
            if(firstLifecycle.path=="saved")
            {
                string input=File.ReadAllText("work/glitter-pixel/verification/17-first-saved-input.json");firstLifecycle.fixtureFieldAbsent=!input.Contains("\"tutorialDone\"");var fixture=JsonUtility.FromJson<GlitterPlayer>(input);var record=fixture.levels.First(s=>s.id==app.Levels[0].level_id&&s.artwork==app.Levels[0].artwork_id);
                yield return new WaitForSecondsRealtime(.65f);firstLifecycle.orderPreserved=record.order.SequenceEqual(app.State.Order);firstLifecycle.count=app.State.Count;firstLifecycle.savedProgressSkipped=app.Player.tutorialDone&&FirstField<int>("tutorialPhase")==0&&!app.referenceGuide.VisualVisible;captureQueue.Enqueue("saved-progress-entry");
            }
            else
            {
                captureQueue.Enqueue("fresh-select");yield return null;int group=app.State.NextGroup(-1);Vector2 point=app.PaletteSource(group);app.paletteMotion.BeginPointer(point,-1);app.paletteMotion.EndPointer(point,-1);
                yield return new WaitForSecondsRealtime(.2f);captureQueue.Enqueue("free-focus-middle");yield return null;app.gameObject.SendMessage("OnApplicationPause",true,SendMessageOptions.RequireReceiver);captureQueue.Enqueue("cancelled-target");yield return new WaitForSecondsRealtime(.07f);app.gameObject.SendMessage("OnApplicationPause",false,SendMessageOptions.RequireReceiver);yield return null;
                firstLifecycle.resumedTarget=FirstField<int>("tutorialPhase")==3&&!app.board.Moving&&app.referenceGuide.VisualVisible;firstLifecycle.freeFocusDidNotSpend=app.Player.hints==firstLifecycle.hintsBefore;captureQueue.Enqueue("resumed-target");
                for(int cell=0;cell<app.State.Board.Groups.Length;cell++)
                {
                    if(!app.State.CanFill(cell)||app.State.Board.Groups[cell]==group)continue;var p=app.State.Board.Cell(cell);if(GlitterRules.Nearest(app.State,p,group,app.board.Zoom)>=0)continue;var screen=app.board.ScreenCenter(cell);var design=app.DesignPoint(screen);
                    if(design.x>110&&design.x<600&&design.y>300&&design.y<700){firstLifecycle.invalidCell=cell;break;}
                }
                if(firstLifecycle.invalidCell>=0)
                {
                    int before=app.State.Count;app.Tap(app.board.ScreenCenter(firstLifecycle.invalidCell));yield return new WaitForSecondsRealtime(.04f);app.Tap(app.board.ScreenCenter(firstLifecycle.invalidCell));firstLifecycle.invalidDidNotFillOrSeedDouble=app.State.Count==before&&app.Selected==group&&FirstField<float>("doubleTime")<0;
                }
                int target=FirstField<int>("guideTarget");app.Tap(app.board.ScreenCenter(target));firstLifecycle.lessonCompleted=app.Player.tutorialDone;firstLifecycle.count=app.State.Count;app.SaveProgress();firstLifecycle.checkpoint=Path.Combine(Path.GetDirectoryName(GlitterPlayer.SavePath),"first-fill-commit.json");File.Copy(GlitterPlayer.SavePath,firstLifecycle.checkpoint);captureQueue.Enqueue("resumed-fill-commit");
                while(app.State.Visible<app.State.Count)yield return null;
            }
            firstLifecycle.hintsAfter=app.Player.hints;yield return null;finishing=true;
        }
    }
}
#endif
