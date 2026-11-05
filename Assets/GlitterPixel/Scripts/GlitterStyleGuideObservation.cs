#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEngine;
using UnityEngine.UI;

namespace GlitterPixel
{
    public sealed partial class GlitterFillObservation
    {
        [Serializable] class StyleGuideSample
        {
            public float time,sinceEntry,read,stable;public string kind,tool;public int committed,visible,selected;
            public bool hasIntro,toolPending,groupDone,tipSaved,shown,modal,mask,handsHidden;public Vector2 panelPosition,panelSize;
        }
        [Serializable] class StyleGuideShot{public string name;public StyleGuideSample sample;}
        [Serializable] class StyleGuideEvidence
        {
            public string scope="17.5 original level3 style guide; genuine Hint lesson and first-color preparation for primary path; actual saved pre-show checkpoint for button paths; callbacks/frames, not Android physical touch",path,savePath,checkpoint,error,skinBefore,skinAfter;
            public bool beganWithIntro,waitedForHint,waitedForColor,shownAfterColor,shownWithoutIntro,readingPaused,expired,entryClosed,openedPicker,saveBeforeRead,reloadedNoRepeat;
            public int mainBefore,mainAfter,group,colorCount;public float firstShownAt,readBeforeSettings,readWhileSettings,readAtEnd;public List<StyleGuideSample> samples=new List<StyleGuideSample>();public List<StyleGuideShot> poses=new List<StyleGuideShot>();public string[] screenshots;
        }
        StyleGuideEvidence styleGuide;bool styleSampling;
        string StyleKind=>FirstField<object>("navigationKind").ToString();
        bool StyleVisible=>StyleKind=="Style"&&app.referenceGuide.VisualVisible;
        bool StyleProperty(string name)=>(bool)typeof(GlitterApp).GetProperty(name,BindingFlags.NonPublic|BindingFlags.Instance).GetValue(app);
        StyleGuideSample StyleSample()=>new StyleGuideSample
        {
            time=Time.unscaledTime-started,sinceEntry=Time.unscaledTime-FirstField<float>("navigationEntered"),read=FirstField<float>("navigationStyleRead"),stable=FirstField<float>("navigationStable"),kind=StyleKind,tool=FirstField<string>("toolIntroId"),committed=app.State.Count,visible=app.State.Visible,selected=app.Selected,
            hasIntro=StyleProperty("ToolIntroHasLesson"),toolPending=StyleProperty("ToolIntroPending"),groupDone=FirstField<bool>("navigationStyleGroupCompleted"),tipSaved=app.Player.styleTipShown,shown=StyleVisible,modal=app.Modal,mask=app.referenceGuide.focus.gameObject.activeInHierarchy,handsHidden=app.referenceGuide.hands.All(h=>!h.gameObject.activeSelf),panelPosition=app.referenceGuide.panel.anchoredPosition,panelSize=app.referenceGuide.PanelSize
        };
        public void BeginStyleGuide(GlitterApp owner,string path)
        {app=owner;styleGuide=new StyleGuideEvidence{path=path,savePath=GlitterPlayer.SavePath};itemId="17.5";Application.logMessageReceived+=StyleGuideLog;StartCoroutine(ObserveStyleGuide());}
        void StyleGuideLog(string message,string stack,LogType type)
        {if(styleGuide!=null&&string.IsNullOrEmpty(styleGuide.error)&&(type==LogType.Exception||type==LogType.Error)&&stack.Contains("GlitterPixel")){styleGuide.error=message;finishing=true;}}
        IEnumerator ObserveStyleGuide()
        {
            while(app.State==null)yield return null;styleGuide.mainBefore=app.Player.currentLevel;app.LoadLevel(2);IsolateGuideInput();started=Time.unscaledTime;styleSampling=true;StartCoroutine(Capture());styleGuide.beganWithIntro=StyleProperty("ToolIntroHasLesson");styleGuide.skinBefore=app.Player.skin;
            if(styleGuide.path=="reading")
            {
                float until=Time.unscaledTime+5;while((FirstField<string>("toolIntroId")!="hint"||!FirstField<bool>("toolIntroVisible"))&&Time.unscaledTime<until)yield return null;
                styleGuide.waitedForHint=!app.Player.styleTipShown&&StyleKind!="Style";captureQueue.Enqueue("hint-prerequisite");yield return null;app.toolButtons[0].onClick.Invoke();
                until=Time.unscaledTime+3;while(!app.Player.toolTutorials.Contains("context_learned_hint")&&Time.unscaledTime<until)yield return null;
                yield return new WaitForSecondsRealtime(.75f);styleGuide.waitedForColor=!app.Player.styleTipShown&&StyleProperty("ToolIntroHasLesson")&&!FirstField<bool>("navigationStyleGroupCompleted");captureQueue.Enqueue("waiting-first-color");
                if(app.board.ShouldResetZoom){app.zoomButton.GetComponent<Button>().onClick.Invoke();while(app.board.Moving)yield return null;}
                int group=app.Selected;styleGuide.group=group;app.SelectGroup(group,true);
                while(!app.State.IsComplete(group))
                {
                    while(app.InputBlocked)yield return null;int seed=app.State.Board.Pixels[group].First(app.State.CanFill);app.Tap(app.board.ScreenCenter(seed));
                    if(app.State.IsComplete(group))
                    {
                        app.SaveProgress();styleGuide.checkpoint=Path.Combine(Path.GetDirectoryName(GlitterPlayer.SavePath),"style-before-show.json");File.Copy(GlitterPlayer.SavePath,styleGuide.checkpoint);UnityEditor.SessionState.SetString("GlitterPixel17StyleCheckpoint",styleGuide.checkpoint);
                    }
                    while(app.State.Visible<app.State.Count)yield return null;
                }
                styleGuide.colorCount=app.State.GroupCount[group];captureQueue.Enqueue("first-color-arrived");
            }
            float deadline=Time.unscaledTime+8;while(!StyleVisible&&Time.unscaledTime<deadline)yield return null;
            if(!StyleVisible){styleGuide.error="Style did not appear after its genuine prerequisite state.";finishing=true;yield break;}
            styleGuide.firstShownAt=Time.unscaledTime-started;styleGuide.shownAfterColor=styleGuide.path=="reading"&&FirstField<bool>("navigationStyleGroupCompleted");styleGuide.shownWithoutIntro=!StyleProperty("ToolIntroHasLesson");styleGuide.saveBeforeRead=app.Player.styleTipShown&&FirstField<float>("navigationStyleRead")<.1f;captureQueue.Enqueue("style-start");
            if(styleGuide.path=="reading")
            {
                yield return new WaitForSecondsRealtime(1);captureQueue.Enqueue("style-hold");styleGuide.readBeforeSettings=FirstField<float>("navigationStyleRead");app.OpenSettings();captureQueue.Enqueue("hidden-on-settings-open");yield return new WaitForSecondsRealtime(.55f);
                styleGuide.readWhileSettings=FirstField<float>("navigationStyleRead");styleGuide.readingPaused=styleGuide.readBeforeSettings==styleGuide.readWhileSettings&&!app.referenceGuide.VisualVisible;
                app.CloseSettings();while(app.Modal)yield return null;while(!StyleVisible)yield return null;captureQueue.Enqueue("style-restored");
                deadline=Time.unscaledTime+4;while(StyleKind=="Style"&&Time.unscaledTime<deadline)yield return null;styleGuide.readAtEnd=FirstField<float>("navigationStyleRead");styleGuide.expired=StyleKind=="None";captureQueue.Enqueue("style-expired");
            }
            else
            {
                yield return new WaitForSecondsRealtime(.25f);
                if(styleGuide.path=="choose"){app.skinButton.GetComponent<Button>().onClick.Invoke();styleGuide.openedPicker=app.skinPanel.activeInHierarchy;}
                else app.cycleButton.GetComponent<Button>().onClick.Invoke();
                styleGuide.entryClosed=StyleKind=="None"&&!app.guidePanel.activeInHierarchy;styleGuide.skinAfter=app.Player.skin;captureQueue.Enqueue("entry-dismissed");yield return null;
                if(styleGuide.path=="choose"){app.CloseSkins();while(app.Modal)yield return null;}
            }
            yield return null;app.LoadLevel(2);yield return new WaitForSecondsRealtime(.85f);styleGuide.reloadedNoRepeat=app.Player.styleTipShown&&StyleKind!="Style";styleGuide.mainAfter=app.Player.currentLevel;captureQueue.Enqueue("style-reload");yield return null;finishing=true;
        }
    }
}
#endif
