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
        [Serializable] public sealed class ProgressRuntimeInput
        {public int[] order;public long generation;public float elapsed;public int replay;}
        [Serializable] class ProgressRuntimePose
        {public string name,skin;public int count,visible,savedCount,revision;public long generation;public bool home,game,busy,active,completed;}
        [Serializable] class ProgressRuntimeEvidence
        {
            public string scope="21.3 actual App on genuine copied profile. Normal UI fill/style/Home/Play/pause/restart callbacks; later cold-run file inputs corrupt only copied latest slot or copied board identity. No qualification/stock/currency/order assignment to runtime App; no broad render/scoring/physical OS validation.",mode,savePath,error;
            public bool migrated,inferred,asyncSaved,skinRevisionSaved,pauseFlushed,homeReadsLatest,fallbackReadsOther,playedSaved,replayCleared,replayCounted,identityReset,identityRebound,orderKept,mainUnchanged,coinsUnchanged,stockUnchanged;
            public int beforeMain,afterMain,beforeCoins,afterCoins,beforeCount,afterCount;public int[] durableOrder;public List<ProgressRuntimePose> poses=new List<ProgressRuntimePose>();public string[] screenshots;
        }
        ProgressRuntimeEvidence progressRuntimeEvidence;ProgressRuntimeInput progressRuntimeInput;EventSystem progressRuntimeEvents;bool progressRuntimeEventsEnabled;
        public void BeginProgressRuntime(GlitterApp owner,string mode,string expected)
        {app=owner;progressRuntimeEvidence=new ProgressRuntimeEvidence{mode=mode,savePath=GlitterPlayer.SavePath};progressRuntimeInput=string.IsNullOrEmpty(expected)?new ProgressRuntimeInput():JsonUtility.FromJson<ProgressRuntimeInput>(expected);itemId="21.3";Application.logMessageReceived+=ProgressRuntimeLog;StartCoroutine(ObserveProgressRuntime());}
        void ProgressRuntimeLog(string message,string stack,LogType type)
        {if(progressRuntimeEvidence!=null&&string.IsNullOrEmpty(progressRuntimeEvidence.error)&&(type==LogType.Error||type==LogType.Exception)&&stack.Contains("GlitterPixel")){progressRuntimeEvidence.error=message;StopAllCoroutines();Finish();}}
        void ReleaseProgressRuntimeObservation()
        {Application.logMessageReceived-=ProgressRuntimeLog;if(progressRuntimeEvents!=null)progressRuntimeEvents.enabled=progressRuntimeEventsEnabled;if(app!=null&&app.galleryView!=null)app.galleryView.scroll.ObservationInputHeld=false;}
        GlitterProgressSnapshot CurrentRuntimeSlot()=>GlitterProgressSlots.Best(app.ProgressStore.DirectoryFor(app.Levels[app.LevelIndex].level_id),app.State.Board.Width,app.State.Board.Height);
        ProgressRuntimePose ProgressRuntimeNow(string name)
        {var slot=CurrentRuntimeSlot();return new ProgressRuntimePose{name=name,skin=app.Player.skin,count=app.State.Count,visible=app.State.Visible,savedCount=app.ProgressSaves.LastSavedCount,revision=app.ProgressSaves.SavedSkinRevision,generation=slot?.Generation??0,home=app.homePage.activeSelf,game=app.gamePage.activeSelf,busy=app.ProgressSaves.Busy,active=app.ProgressContextActive,completed=slot?.Completed??false};}
        IEnumerator WaitProgressRuntime(Func<bool> done,string failure)
        {float until=Time.realtimeSinceStartup+25;while(!done()){if(Time.realtimeSinceStartup>until){progressRuntimeEvidence.error=failure;Finish();yield break;}yield return null;}}
        void FillOneRuntimeColor()
        {
            int group=Enumerable.Range(0,app.State.GroupCount.Length).First(index=>!app.State.IsComplete(index));int cell=app.State.Board.Pixels[group].First(index=>app.State.CanFill(index));app.SelectGroup(group,true);app.Tap(app.board.ScreenCenter(cell),false);
        }
        IEnumerator ObserveProgressRuntime()
        {
            while(app.State==null)yield return null;var e=progressRuntimeEvidence;e.beforeMain=app.Player.currentLevel;e.beforeCoins=app.Player.coins;e.beforeCount=app.State.Count;int[] stock={app.Player.hints,app.Player.bombs,app.Player.magic};var level=app.Levels[app.LevelIndex];var record=app.Player.Level(level);
            progressRuntimeEvents=EventSystem.current;progressRuntimeEventsEnabled=progressRuntimeEvents.enabled;progressRuntimeEvents.enabled=false;app.galleryView.scroll.ObservationInputHeld=true;StartCoroutine(Capture());
            if(e.mode=="normal")
            {
                e.durableOrder=app.State.Order.ToArray();var initial=CurrentRuntimeSlot();e.migrated=initial!=null&&initial.Order.SequenceEqual(e.durableOrder)&&record.progressVersion==3;e.inferred=record.progressIdentityInferred;yield return GalleryShot("legacy-order-migrated-home");app.PlayCurrent();while(app.homePage.activeSelf)yield return null;
                yield return WaitProgressRuntime(()=>!app.InputBlocked,"Initial gameplay input remained blocked.");if(finished)yield break;FillOneRuntimeColor();int firstCount=app.State.Count;
                yield return WaitProgressRuntime(()=>app.ProgressSaves.StartedCount>0&&!app.ProgressSaves.Busy&&app.ProgressSaves.LastSavedCount==firstCount,"The normal asynchronous progress save did not finish.");if(finished)yield break;e.asyncSaved=firstCount>e.beforeCount&&CurrentRuntimeSlot().Order.SequenceEqual(app.State.Order);
                yield return WaitProgressRuntime(()=>app.State.Visible==app.State.Count&&app.SkinSwitchReason.Length==0,"Current fill feedback did not release for the style revision.");if(finished)yield break;long beforeRevision=CurrentRuntimeSlot().Generation;app.UseYarn();
                yield return WaitProgressRuntime(()=>!app.SkinSwitching&&!app.ProgressSaves.Busy&&app.ProgressSaves.SavedSkinRevision>0,"The unchanged-count style revision was not saved.");if(finished)yield break;e.skinRevisionSaved=CurrentRuntimeSlot().Generation>beforeRevision&&CurrentRuntimeSlot().Order.SequenceEqual(app.State.Order);yield return GalleryShot("real-fill-and-skin-revision-saved");
                yield return WaitProgressRuntime(()=>!app.InputBlocked&&app.SkinSwitchReason.Length==0,"Input did not release for the forced checkpoint.");if(finished)yield break;FillOneRuntimeColor();int secondCount=app.State.Count;app.gameObject.BroadcastMessage("OnApplicationPause",true,SendMessageOptions.DontRequireReceiver);e.pauseFlushed=secondCount>firstCount&&!app.ProgressSaves.Busy&&CurrentRuntimeSlot().Order.SequenceEqual(app.State.Order);yield return GalleryShot("pause-flushed-current-committed-order");app.gameObject.BroadcastMessage("OnApplicationPause",false,SendMessageOptions.DontRequireReceiver);
                yield return WaitProgressRuntime(()=>app.State.Visible==app.State.Count&&app.SkinSwitchReason.Length==0,"The resumed fill did not drain.");if(finished)yield break;e.durableOrder=app.State.Order.ToArray();app.ShowHome();e.homeReadsLatest=!app.ProgressContextActive&&app.State.Order.SequenceEqual(e.durableOrder);yield return GalleryShot("home-reads-durable-latest");
            }
            else if(e.mode=="fallback")
            {
                var current=CurrentRuntimeSlot();e.fallbackReadsOther=current!=null&&current.Generation==progressRuntimeInput.generation&&app.State.Order.SequenceEqual(progressRuntimeInput.order);e.durableOrder=app.State.Order.ToArray();yield return GalleryShot("cold-home-uses-previous-valid-slot");app.PlayCurrent();while(app.homePage.activeSelf)yield return null;e.playedSaved=app.State.Order.SequenceEqual(e.durableOrder);int replays=record.replayCount;
                app.RestartLevel();yield return null;yield return null;e.replayCleared=app.State.Count==0&&app.State.Order.Count==0;e.replayCounted=app.Player.Level(level).replayCount==replays+1;yield return GalleryShot("restart-clears-slots-and-legacy");app.ShowHome();e.replayCleared&=app.State.Count==0&&CurrentRuntimeSlot()!=null&&CurrentRuntimeSlot().Order.Length==0;yield return GalleryShot("restarted-empty-home");
            }
            else
            {
                e.identityReset=(progressRuntimeInput.elapsed>0||progressRuntimeInput.replay>0)&&record.elapsed==0&&record.replayCount==0&&record.hintUses==0&&record.onePass.version==0&&app.State.Count==0;string folder=app.ProgressStore.DirectoryFor(level.level_id);var identity=Newtonsoft.Json.Linq.JObject.Parse(File.ReadAllText(Path.Combine(folder,"board_identity.json")));e.identityRebound=(string)identity["fingerprint"]==level.CacheFingerprint&&!File.Exists(Path.Combine(folder,"mapping_stats_reset_pending.json"));yield return GalleryShot("mismatched-unfinished-stats-and-progress-reset");
            }
            e.afterCount=app.State.Count;e.orderKept=e.mode=="normal"?app.State.Order.SequenceEqual(e.durableOrder):e.mode=="fallback"?app.State.Count==0:app.State.Count==0;e.afterMain=app.Player.currentLevel;e.afterCoins=app.Player.coins;e.mainUnchanged=e.afterMain==e.beforeMain;e.coinsUnchanged=e.afterCoins==e.beforeCoins;e.stockUnchanged=stock.SequenceEqual(new[]{app.Player.hints,app.Player.bombs,app.Player.magic});finishing=true;
        }
    }
}
#endif
