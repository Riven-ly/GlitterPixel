#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace GlitterPixel
{
    public sealed partial class GlitterFillObservation
    {
        [Serializable] class FeedbackSample
        {
            public float time,age,coreScale,effectScale,contentScale,counterScale,counterAlpha;
            public int tier,particles,pendingGroups,groupVersion;
            public bool page,counter;
            public Vector2 corePosition,coreSize,counterPosition,counterSize,numberAnchor;
        }
        [Serializable] class FeedbackShot {public string name;public FeedbackSample sample;}
        [Serializable] class FeedbackEvidence
        {
            public string scope="18.4 actual group1 evaluation wait then direct visual component tiers2..7/15; timingOnly limits follow-up to natural wait and counter start; copied profile, not original-device pixel/Android/audio-mixer acceptance",savePath,error;
            public bool timingOnly;
            public int mainBefore,mainAfter,groupBefore,groupAfter;
            public float groupBeganAt,drainedAt;
            public bool waitedForText,groupBegan,drained,allEnded,canceled,notRestored;
            public bool pausedFrozen,resumed;
            public List<FeedbackSample> samples=new List<FeedbackSample>();public List<FeedbackShot> poses=new List<FeedbackShot>();public string[] screenshots;
        }
        FeedbackEvidence feedbackEvidence;bool feedbackSampling;
        static Vector2 TopLeft(RectTransform rect)=>new Vector2(rect.anchoredPosition.x-rect.rect.width*.5f,-rect.anchoredPosition.y-rect.rect.height*.5f);
        FeedbackSample FeedbackNow()
        {
            var view=app.judgmentFeedback;return new FeedbackSample{time=Time.unscaledTime-started,age=view.Elapsed,tier=view.Tier,page=view.gameObject.activeInHierarchy,counter=view.counter.gameObject.activeInHierarchy,corePosition=TopLeft(view.title.rectTransform),coreSize=view.title.rectTransform.sizeDelta,coreScale=view.title.rectTransform.localScale.x,effectScale=view.effect.localScale.x,contentScale=view.content.localScale.x,counterPosition=TopLeft(view.counter),counterSize=view.counter.sizeDelta,counterScale=view.counter.localScale.x,counterAlpha=view.counterOpacity.alpha,particles=view.particles.ActiveCount,pendingGroups=FirstField<int>("feedbacks"),groupVersion=app.board.GroupFeedbackVersion,numberAnchor=view.NumberAnchor};
        }
        public void BeginFeedback(GlitterApp owner,bool timingOnly=false)
        {app=owner;feedbackEvidence=new FeedbackEvidence{savePath=GlitterPlayer.SavePath,timingOnly=timingOnly};itemId="18.4";Application.logMessageReceived+=FeedbackLog;StartCoroutine(ObserveFeedback());}
        void FeedbackLog(string message,string stack,LogType type)
        {if(feedbackEvidence!=null&&string.IsNullOrEmpty(feedbackEvidence.error)&&(type==LogType.Exception||type==LogType.Error)&&stack.Contains("GlitterPixel")){feedbackEvidence.error=message;finishing=true;}}
        IEnumerator ClipFrame(float age,string name)
        {while(app.judgmentFeedback.Playing&&app.judgmentFeedback.Elapsed<age)yield return null;captureQueue.Enqueue(name);yield return null;}
        IEnumerator ObserveFeedback()
        {
            while(app.State==null)yield return null;feedbackEvidence.mainBefore=app.Player.currentLevel;app.LoadLevel(10);IsolateGuideInput();app.UseGem();started=Time.unscaledTime;StartCoroutine(Capture());feedbackSampling=true;
            feedbackEvidence.groupBefore=app.board.GroupFeedbackVersion;app.SelectGroup(4,true);FinishJudgmentGroup(4);while(!app.judgmentFeedback.Playing)yield return null;captureQueue.Enqueue("natural-start");
            yield return ClipFrame(.07f,"natural-enter");
            if(feedbackEvidence.timingOnly)
            {
                float age=app.judgmentFeedback.Elapsed;app.gameObject.SendMessage("OnApplicationPause",true,SendMessageOptions.RequireReceiver);captureQueue.Enqueue("paused-pose");yield return new WaitForSecondsRealtime(.2f);feedbackEvidence.pausedFrozen=app.judgmentFeedback.Elapsed==age&&app.board.GroupFeedbackVersion==feedbackEvidence.groupBefore;
                app.gameObject.SendMessage("OnApplicationPause",false,SendMessageOptions.RequireReceiver);feedbackEvidence.resumed=app.judgmentFeedback.Playing&&app.judgmentFeedback.Elapsed==age;captureQueue.Enqueue("resumed-pose");yield return null;
            }
            yield return ClipFrame(.35f,"natural-stars");yield return ClipFrame(.9f,"natural-text-exit");feedbackEvidence.waitedForText=app.board.GroupFeedbackVersion==feedbackEvidence.groupBefore;
            while(app.board.GroupFeedbackVersion==feedbackEvidence.groupBefore)yield return null;float clock=(float)typeof(GlitterJudgmentFeedback).GetField("lastClock",System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic).GetValue(app.judgmentFeedback);feedbackEvidence.groupBeganAt=app.judgmentFeedback.Elapsed+Time.realtimeSinceStartup-clock;feedbackEvidence.groupBegan=feedbackEvidence.groupBeganAt>=1;captureQueue.Enqueue("natural-group-start");
            while(FirstField<int>("feedbacks")>0)yield return null;feedbackEvidence.drainedAt=Time.unscaledTime-started;feedbackEvidence.drained=true;feedbackEvidence.groupAfter=app.board.GroupFeedbackVersion;captureQueue.Enqueue("natural-drained");yield return null;
            if(feedbackEvidence.timingOnly)
            {
                app.judgmentFeedback.Play(7);captureQueue.Enqueue("tier7-start");yield return null;app.judgmentFeedback.Stop();feedbackSampling=false;feedbackEvidence.mainAfter=app.Player.currentLevel;app.SaveProgress();yield return null;finishing=true;yield break;
            }
            feedbackEvidence.allEnded=true;
            for(int tier=2;tier<=7;tier++)
            {
                app.judgmentFeedback.Play(tier);captureQueue.Enqueue("tier"+tier+"-start");yield return ClipFrame(tier>=7?.28f:.35f,"tier"+tier+"-middle");
                if(tier>=6)yield return ClipFrame(.58f,"tier"+tier+"-glow");yield return ClipFrame(tier>=6?1.21f:.93f,"tier"+tier+"-exit");while(app.judgmentFeedback.Playing)yield return null;feedbackEvidence.allEnded&=!app.judgmentFeedback.gameObject.activeInHierarchy;yield return null;
            }
            app.judgmentFeedback.Play(15);yield return ClipFrame(.55f,"tier15-two-digits");app.UseYarn();feedbackEvidence.canceled=!app.judgmentFeedback.Playing&&!app.judgmentFeedback.gameObject.activeInHierarchy&&app.judgmentFeedback.particles.ActiveCount==0;captureQueue.Enqueue("style-canceled");yield return new WaitForSecondsRealtime(.25f);feedbackEvidence.notRestored=!app.judgmentFeedback.Playing&&!app.judgmentFeedback.gameObject.activeInHierarchy;feedbackSampling=false;
            feedbackEvidence.mainAfter=app.Player.currentLevel;app.SaveProgress();yield return null;finishing=true;
        }
    }
}
#endif
