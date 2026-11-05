#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace GlitterPixel
{
    public sealed partial class GlitterFillObservation
    {
        [Serializable] class HardIntroSample
        {public float time,age,alpha;public bool active,page,paused,modal,guide,tool,idle;public int level,count;public Vector2 position,scale;}
        [Serializable] class HardIntroShot{public string name;public HardIntroSample sample;}
        [Serializable] class HardIntroEvidence
        {
            public string scope="18.2 native hard predicate difficulty>=3; genuine catalogC hard entries and catalogB medium entry in separate Editor previews, copied save, no difficulty/attempt/stock/main progress assigned",path,savePath,error,message;
            public int campaign,index,difficulty,secondIndex,mainBefore,mainAfter;public bool shown,pausedFrozen,resumed,ended,reloadSuppressed,rayPassed,closedOnModal,notRestoredAfterModal,mediumSuppressed;
            public float pauseAge;public List<HardIntroSample> samples=new List<HardIntroSample>();public List<HardIntroShot> poses=new List<HardIntroShot>();public string[] screenshots;
        }
        HardIntroEvidence hardEvidence;bool hardSampling;
        HardIntroSample HardSample()=>new HardIntroSample
        {
            time=Time.unscaledTime-started,age=FirstField<float>("hardIntroElapsed"),alpha=app.hardIntroOpacity.alpha,active=app.hardIntroActive,page=app.hardIntroPage.activeInHierarchy,paused=FirstField<bool>("applicationPaused"),modal=app.Modal,guide=app.referenceGuide.VisualVisible,tool=app.ToolTutorialActive,idle=app.idleZoomGuide.VisualVisible,level=app.LevelIndex,count=app.State.Count,position=app.hardIntroCard.anchoredPosition,scale=app.hardIntroCard.localScale
        };
        public void BeginHardIntro(GlitterApp owner,string path)
        {app=owner;hardEvidence=new HardIntroEvidence{path=path,savePath=GlitterPlayer.SavePath};itemId="18.2";Application.logMessageReceived+=HardIntroLog;StartCoroutine(ObserveHardIntro());}
        void HardIntroLog(string message,string stack,LogType type)
        {if(hardEvidence!=null&&string.IsNullOrEmpty(hardEvidence.error)&&(type==LogType.Exception||type==LogType.Error)&&stack.Contains("GlitterPixel")){hardEvidence.error=message;finishing=true;}}
        IEnumerator ObserveHardIntro()
        {
            while(app.State==null)yield return null;hardEvidence.campaign=app.campaignGroup;hardEvidence.mainBefore=app.Player.currentLevel;
            int index=Enumerable.Range(0,app.Levels.Length).First(i=>hardEvidence.path=="timeline"?app.Levels[i].IsHard:app.Levels[i].difficulty==2);hardEvidence.index=index;hardEvidence.difficulty=app.Levels[index].difficulty;app.LoadLevel(index);IsolateGuideInput();started=Time.unscaledTime;hardSampling=true;StartCoroutine(Capture());
            if(hardEvidence.path=="medium")
            {yield return new WaitForSecondsRealtime(.25f);hardEvidence.mediumSuppressed=!app.hardIntroActive&&!app.hardIntroPage.activeInHierarchy;captureQueue.Enqueue("medium-no-hard-card");}
            else
            {
                hardEvidence.shown=app.hardIntroActive;hardEvidence.message=app.hardIntroMessage.text;captureQueue.Enqueue("hard-start");
                while(FirstField<float>("hardIntroElapsed")<.055f&&app.hardIntroActive)yield return null;captureQueue.Enqueue("enter-middle");yield return null;
                var center=CenterScreen(app.hardIntroCard);hardEvidence.rayPassed=RayHits(center,app.board.viewport.GetComponentInParent<GlitterBoardInput>().gameObject);
                hardEvidence.pauseAge=FirstField<float>("hardIntroElapsed");app.gameObject.SendMessage("OnApplicationPause",true,SendMessageOptions.RequireReceiver);captureQueue.Enqueue("paused-hidden");yield return new WaitForSecondsRealtime(.15f);
                hardEvidence.pausedFrozen=app.hardIntroActive&&!app.hardIntroPage.activeInHierarchy&&FirstField<float>("hardIntroElapsed")==hardEvidence.pauseAge;app.gameObject.SendMessage("OnApplicationPause",false,SendMessageOptions.RequireReceiver);hardEvidence.resumed=app.hardIntroActive&&app.hardIntroPage.activeInHierarchy;captureQueue.Enqueue("resumed-enter");
                while(FirstField<float>("hardIntroElapsed")<.2f&&app.hardIntroActive)yield return null;captureQueue.Enqueue("hard-hold");while(FirstField<float>("hardIntroElapsed")<1.24f&&app.hardIntroActive)yield return null;captureQueue.Enqueue("fade-middle");while(app.hardIntroActive)yield return null;hardEvidence.ended=!app.hardIntroPage.activeInHierarchy;captureQueue.Enqueue("hard-ended");yield return null;
                app.LoadLevel(index);yield return null;hardEvidence.reloadSuppressed=FirstField<bool>("hadSavedAttempt")&&!app.hardIntroActive;captureQueue.Enqueue("attempt-reload");yield return null;
                int next=Enumerable.Range(index+1,app.Levels.Length-index-1).First(i=>app.Levels[i].IsHard);hardEvidence.secondIndex=next;app.LoadLevel(next);yield return new WaitForSecondsRealtime(.2f);app.OpenSettings();hardEvidence.closedOnModal=!app.hardIntroActive&&!app.hardIntroPage.activeInHierarchy;captureQueue.Enqueue("modal-close");app.CloseSettings();while(app.Modal)yield return null;yield return new WaitForSecondsRealtime(.2f);hardEvidence.notRestoredAfterModal=!app.hardIntroActive;captureQueue.Enqueue("after-modal");
            }
            hardEvidence.mainAfter=app.Player.currentLevel;yield return null;finishing=true;
        }
    }
}
#endif
