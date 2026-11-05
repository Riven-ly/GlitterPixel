#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEngine.EventSystems;

namespace GlitterPixel
{
    public sealed partial class GlitterFillObservation
    {
        [Serializable] class ActionSample
        {public double time,feedbackAge;public string feedback;public bool saving,sharing,feedbackActive,page;public float scale,opacity,alpha;public Vector2 feedbackSize;public Color color;public int previewCount;}
        [Serializable] class ActionShot {public string name;public ActionSample sample;}
        [Serializable] class ActionEvidence
        {
            public string scope="19.7.3 static Save/Share UnityEvents, actual copied-profile export, source feedback/press/cancel; desktop share unsupported is actual failure branch, Android bridge/device outside this evidence",mode,savePath,error,exportPath,firstFeedback,shareFeedback;
            public bool waitedForCache,duplicateBlocked,busyDisabled,pressMiddle,exported,failedAsExpected,reenabled,feedbackEnded,shareFailed,minimumWidthMatched,replacementSurvivedOldDeadline,canceledPending,cacheContinued,noStaleCallbacks,stockUnchanged,mainUnchanged,coinsUnchanged;
            public int saves,shares,mainBefore,mainAfter,coinsBefore,coinsAfter,previewAtExport;public List<ActionShot> poses=new List<ActionShot>();public string[] screenshots;
        }
        ActionEvidence actionEvidence;double actionObservedAt;EventSystem actionEvents;bool actionEventsEnabled;
        ActionSample ActionNow()=>new ActionSample{time=Time.realtimeSinceStartupAsDouble-actionObservedAt,feedbackAge=app.completionView.FeedbackElapsed,feedback=app.completionView.actionFeedbackText.text,saving=app.completionView.SaveBusy,sharing=app.completionView.ShareBusy,feedbackActive=app.completionView.actionFeedback.gameObject.activeSelf,page=app.completionPage.activeSelf,scale=app.completionView.save.transform.localScale.x,opacity=app.completionView.utilityOpacity[0].alpha,alpha=app.completionView.actionFeedbackOpacity.alpha,feedbackSize=app.completionView.actionFeedback.rect.size,color=app.completionView.actionFeedbackPanel.color,previewCount=app.completionReplay.ActivatedCount};
        public void BeginArtworkActions(GlitterApp owner,string mode)
        {app=owner;actionEvidence=new ActionEvidence{mode=mode,savePath=GlitterPlayer.SavePath};itemId="19.7.3";Application.logMessageReceived+=ActionLog;app.ArtworkActionBegan+=RecordActionBegin;StartCoroutine(ObserveArtworkActions());}
        void RecordActionBegin(bool saving){if(saving)actionEvidence.saves++;else actionEvidence.shares++;}
        void ReleaseActionObservation(){Application.logMessageReceived-=ActionLog;if(actionEvents!=null)actionEvents.enabled=actionEventsEnabled;if(app!=null)app.ArtworkActionBegan-=RecordActionBegin;}
        void ActionLog(string message,string stack,LogType type)
        {if(actionEvidence!=null&&string.IsNullOrEmpty(actionEvidence.error)&&(type==LogType.Exception||type==LogType.Error)&&stack.Contains("GlitterPixel")){actionEvidence.error=message;StopAllCoroutines();Finish();}}
        IEnumerator ObserveArtworkActions()
        {
            while(app.State==null)yield return null;actionEvidence.mainBefore=app.Player.currentLevel;actionEvidence.coinsBefore=app.Player.coins;int[] stock={app.Player.hints,app.Player.bombs,app.Player.magic};app.LoadLevel(10);actionEvents=EventSystem.current;actionEventsEnabled=actionEvents.enabled;actionEvents.enabled=false;
            if(actionEvidence.mode=="io-failure")File.WriteAllText(Path.Combine(Path.GetDirectoryName(GlitterPlayer.SavePath),"SavedArtwork"),"19.7.3 copied-profile destination collision fixture");
            actionObservedAt=Time.realtimeSinceStartupAsDouble;StartCoroutine(Capture());var view=app.completionView;var job=app.CurrentArtworkJob;view.save.onClick.Invoke();actionEvidence.waitedForCache=!job.Completed&&view.SaveBusy;actionEvidence.busyDisabled=!view.save.interactable;view.save.onClick.Invoke();actionEvidence.duplicateBlocked=actionEvidence.saves==1;captureQueue.Enqueue("save-start");
            while(Time.realtimeSinceStartupAsDouble-actionObservedAt<.035)yield return null;actionEvidence.pressMiddle=view.save.transform.localScale.x<1&&view.save.transform.localScale.x>=.9f;captureQueue.Enqueue("press-middle");yield return null;
            if(actionEvidence.mode=="cancel")
            {
                bool pending=view.SaveBusy;app.LoadLevel(11);yield return null;actionEvidence.canceledPending=pending&&!view.SaveBusy&&!view.actionFeedback.gameObject.activeSelf;while(!job.Completed)yield return null;actionEvidence.cacheContinued=job.Success;yield return new WaitForSecondsRealtime(2.8f);actionEvidence.noStaleCallbacks=app.LevelIndex==11&&!view.actionFeedback.gameObject.activeSelf&&!Directory.Exists(Path.Combine(Path.GetDirectoryName(GlitterPlayer.SavePath),"SavedArtwork"));captureQueue.Enqueue("after-canceled-save");yield return null;
            }
            else
            {
                while(view.SaveBusy)yield return null;actionEvidence.exportPath=app.LastSavedArtworkPath;actionEvidence.exported=actionEvidence.exportPath.Length>0&&File.Exists(actionEvidence.exportPath);actionEvidence.previewAtExport=app.completionReplay.ActivatedCount;actionEvidence.firstFeedback=view.actionFeedbackText.text;actionEvidence.reenabled=view.save.interactable;
                if(actionEvidence.mode=="io-failure"){actionEvidence.failedAsExpected=!actionEvidence.exported&&actionEvidence.firstFeedback=="Couldn't save. Try again."&&app.LastArtworkActionError.Length>0;actionEvidence.minimumWidthMatched=Mathf.Abs(view.actionFeedback.rect.width-317)<.01f;}
                while(view.FeedbackElapsed<.07)yield return null;captureQueue.Enqueue("feedback-enter-middle");yield return null;while(view.FeedbackElapsed<.45)yield return null;captureQueue.Enqueue("feedback-hold");yield return null;while(view.FeedbackElapsed<2.47)yield return null;captureQueue.Enqueue("feedback-fade-middle");yield return null;while(view.actionFeedback.gameObject.activeSelf)yield return null;actionEvidence.feedbackEnded=true;captureQueue.Enqueue("feedback-ended");yield return null;
                if(actionEvidence.mode=="normal")
                {
                    view.share.onClick.Invoke();while(view.ShareBusy)yield return null;double shareAt=Time.realtimeSinceStartupAsDouble;actionEvidence.shareFeedback=view.actionFeedbackText.text;actionEvidence.shareFailed=actionEvidence.shareFeedback=="Couldn't share. Try again."&&view.share.interactable;actionEvidence.minimumWidthMatched=Mathf.Abs(view.actionFeedback.rect.width-328)<.01f;yield return new WaitForSecondsRealtime(.2f);captureQueue.Enqueue("share-failure");yield return new WaitForSecondsRealtime(.12f);view.save.onClick.Invoke();while(view.SaveBusy)yield return null;
                    while(Time.realtimeSinceStartupAsDouble-shareAt<2.68)yield return null;actionEvidence.replacementSurvivedOldDeadline=view.actionFeedback.gameObject.activeSelf&&view.actionFeedbackText.text=="Saved to Artwork";captureQueue.Enqueue("replacement-past-old-end");yield return null;app.LoadLevel(11);yield return new WaitForSecondsRealtime(.7f);actionEvidence.noStaleCallbacks=app.LevelIndex==11&&!view.actionFeedback.gameObject.activeSelf&&!view.SaveBusy&&!view.ShareBusy;captureQueue.Enqueue("after-feedback-cancel");yield return null;
                }
            }
            actionEvidence.mainAfter=app.Player.currentLevel;actionEvidence.coinsAfter=app.Player.coins;actionEvidence.mainUnchanged=actionEvidence.mainBefore==actionEvidence.mainAfter;actionEvidence.coinsUnchanged=actionEvidence.coinsBefore==actionEvidence.coinsAfter;actionEvidence.stockUnchanged=stock.SequenceEqual(new[]{app.Player.hints,app.Player.bombs,app.Player.magic});finishing=true;
        }
    }
}
#endif
