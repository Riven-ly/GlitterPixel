#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEngine.Rendering;

namespace GlitterPixel
{
    // Temporary Editor observation driver. No board, inventory, or reward values are assigned.
    public sealed partial class GlitterFillObservation : MonoBehaviour
    {
        [Serializable] class Sample
        {
            public float time;public int committed,visible,pending;public bool completing;
        }
        [Serializable] class Evidence
        {
            public string scope="06 original BFS/precommit and actual single-Gem arrival; software pause/resume input, not Android OS integration";
            public bool precommitMatchesOriginal,visibleWaitedForArrival,pauseKeptPending,resumeDrainedPending,arrivalOrderMatchesOriginal;
            public int before,after;public List<Sample> samples=new List<Sample>();public string[] screenshots;public string error;
        }
        class Shot {public string name;public Color32[] pixels;public int width,height;}
        [Serializable] class PaletteEvidence
        {public string scope;public int before,after;public bool capturedRemovalMiddle;public List<Sample> samples;public string[] screenshots;public string error;}
        [Serializable] class ReceiptSample
        {public float time,age;public int inventory,coins;public string marker,badge,armed;public bool active,arrived,modal;}
        [Serializable] class ReceiptEvidence
        {public string scope,id,action,error;public int beforeInventory,beforeCoins;public List<ReceiptSample> samples=new List<ReceiptSample>();public string[] screenshots;}
        [Serializable] class FloatingSample
        {public float time,phaseTime,visibleTime,x,iconScale,progress;public int hints;public string phase;public bool cardActive,receipt;public long nextUnixMs;}
        [Serializable] class FloatingEvidence
        {public string scope="15 actual floating hint entry/claim/exit and reload persistence; genuine gameplay preparation",error,shown,reloadedShown,reloadedPhase;public int mainLevel,pendingAfterReload,beforeClaim,afterClaim;public List<FloatingSample> samples=new List<FloatingSample>();public string[] screenshots;}
        [Serializable] class PreferenceSample
        {public float time,alpha,scale,knob;public bool modal,settings,skinSwitching;public string skin;public int committed,visible,selected,hints;}
        [Serializable] class PreferenceEvidence
        {
            public string scope="16 settings/skin/exit/restart only; restart uses an unused preview level",error;
            public int hintsBefore,hintsAfter,switchedCommitted,switchedVisible,switchedArrivals,immediateSelection,delayedSelection,restartIndex,replayBefore,replayAfter,restartBeforeCount,restartAfterCount,hintTotalBefore,hintTotalAfter;
            public float elapsedBefore,elapsedAfter;public string seenBefore,seenAfter;
            public bool switchedOrderPreserved,homeOrderPreserved,resumeOrderPreserved,originalSettingsRestored;
            public List<PreferenceSample> samples=new List<PreferenceSample>();public string[] screenshots;
        }
        [Serializable] class FirstGuideSample
        {public float time,gestureTime,handScale,zoom;public int phase,selected,committed,visible,hints;public Vector2 hand,pan;public bool visibleGuide,mask;}
        [Serializable] class FirstGuideShot{public string name;public FirstGuideSample sample;}
        [Serializable] class FirstGuideEvidence
        {
            public string scope="17.2 actual forced double-tap with an isolated new-player save; first tutorial is genuine eligibility preparation. Pointer entry methods and static raycasts, not Android physical touch",savePath,error;
            public int group,target,tap,hintsBefore,hintsAfter;public bool differentRegionVisible,selectedThroughPalette,lessonCompleted,waitsForAutoColor;
            public int navigationTarget,selectedBeforeDouble,selectedAfterDouble,countBeforeDouble,countAfterDouble;
            public bool headerCaptured,manualSelectionBlocked,wrongTapBlocked,dragCancelled,longPressCancelled,pauseResetTap,resumedGuide,singleTapDidNotSwitch,learnedSaved,pendingCleared,successExpired;
            public List<FirstGuideSample> samples=new List<FirstGuideSample>();public List<FirstGuideShot> poses=new List<FirstGuideShot>();public string[] screenshots;
        }
        GlitterApp app;GlitterState state;
        int[] expectedTargets;
        int beforeCount,beforeVisible,requests;
        float started,lastVisibleAt=-1,previousSample=-1;
        bool pauseSent,resumeSent,middleQueued,impactQueued,endQueued,finishing,finished;
        readonly List<int> arrivals=new List<int>();
        readonly Queue<string> captureQueue=new Queue<string>();
        readonly List<Shot> shots=new List<Shot>();
        Evidence result=new Evidence();
        GlitterPaletteItem paletteItem;
        bool removalQueued;
        bool waveQueued;
        bool loopQueued,approachQueued;
        string itemId="06";
        ReceiptEvidence receipt;
        FloatingEvidence floating;
        PreferenceEvidence preferences;
        FirstGuideEvidence firstGuide;
        UnityEngine.EventSystems.EventSystem guideEventSystem;GlitterBoardInput guideInput;
        bool guideEventsEnabled,guideInputEnabled,guidePaletteInputHeld,guideInputRestored,guideInputCaptured,guideRawEnabled;
        bool enterQueued,visibleQueued,pulseQueued,countdownQueued,claimSent,exitQueued;
        bool holdQueued,flightQueued,arrivalQueued,fadeQueued;
        public void BeginFirstTutorial(GlitterApp owner)
        {app=owner;itemId="17.2";firstGuide=new FirstGuideEvidence{savePath=GlitterPlayer.SavePath};Application.logMessageReceived+=FirstGuideLog;StartCoroutine(ObserveFirstTutorial());}
        T FirstField<T>(string name)=>(T)typeof(GlitterApp).GetField(name,System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Instance).GetValue(app);
        void FirstGuideLog(string message,string stack,LogType type)
        {if(firstGuide!=null&&string.IsNullOrEmpty(firstGuide.error)&&(type==LogType.Exception||type==LogType.Error)&&stack.Contains("GlitterPixel"))firstGuide.error=message;}
        FirstGuideSample GuideSample()=>new FirstGuideSample{time=Time.unscaledTime-started,gestureTime=app.referenceGuide.Elapsed,hand=app.referenceGuide.hands[0].rectTransform.anchoredPosition,handScale=app.referenceGuide.hands[0].rectTransform.localScale.x,zoom=app.board.Zoom,pan=app.board.Pan,phase=FirstField<int>("tutorialPhase"),selected=app.Selected,committed=app.State.Count,visible=app.State.Visible,hints=app.Player.hints,visibleGuide=app.guidePanel.activeInHierarchy,mask=app.referenceGuide.focus.gameObject.activeInHierarchy};
        IEnumerator ObserveFirstTutorial()
        {
            while(app.State==null)yield return null;started=Time.unscaledTime;state=app.State;
            guideEventSystem=UnityEngine.EventSystems.EventSystem.current;guideEventsEnabled=guideEventSystem.enabled;guideEventSystem.enabled=false;
            guideInput=app.board.viewport.GetComponentInParent<GlitterBoardInput>();guideInputEnabled=guideInput.enabled;guideInput.enabled=false;
            guidePaletteInputHeld=app.paletteMotion.ObservationInputHeld;app.paletteMotion.ObservationInputHeld=true;guideRawEnabled=app.GetComponent<GlitterGuideInput>().enabled;app.GetComponent<GlitterGuideInput>().enabled=false;guideInputCaptured=true;
            StartCoroutine(Capture());captureQueue.Enqueue("select-start");firstGuide.group=app.State.NextGroup(-1);firstGuide.hintsBefore=app.Player.hints;
            yield return new WaitForSecondsRealtime(.27f);captureQueue.Enqueue("select-contact");yield return new WaitForSecondsRealtime(.19f);captureQueue.Enqueue("select-retreat");yield return null;
            Vector2 point=app.PaletteSource(firstGuide.group);app.paletteMotion.BeginPointer(point,-1);app.paletteMotion.EndPointer(point,-1);firstGuide.selectedThroughPalette=FirstField<int>("tutorialPhase")==2;
            yield return new WaitForSecondsRealtime(.22f);captureQueue.Enqueue("focus-middle");while(app.board.Moving)yield return null;
            firstGuide.target=FirstField<int>("guideTarget");captureQueue.Enqueue("target-start");yield return new WaitForSecondsRealtime(.32f);captureQueue.Enqueue("target-pulse");yield return null;
            var component=new HashSet<int>(GlitterRules.Connected(app.State,firstGuide.target));firstGuide.tap=firstGuide.target;
            foreach(int cell in app.State.Board.Pixels[firstGuide.group])
            {
                Vector2 screen=app.board.ScreenCenter(cell);var designPoint=app.DesignPoint(screen);
                if(!component.Contains(cell)&&designPoint.x>0&&designPoint.x<720&&designPoint.y>200&&designPoint.y<846)
                {firstGuide.tap=cell;firstGuide.differentRegionVisible=true;break;}
            }
            app.Tap(app.board.ScreenCenter(firstGuide.tap));firstGuide.lessonCompleted=app.Player.tutorialDone;firstGuide.waitsForAutoColor=FirstField<bool>("firstNextPending");
            captureQueue.Enqueue("lesson-release");while(app.State.Visible<app.State.Count)yield return null;yield return new WaitForSecondsRealtime(.36f);
            captureQueue.Enqueue("after-auto-window");yield return null;
            float deadline=Time.unscaledTime+6;while(Time.unscaledTime<deadline&&(!app.ForcedDoubleGuide||!app.referenceGuide.VisualVisible||!app.referenceGuide.focus.gameObject.activeInHierarchy))yield return null;
            if(!app.ForcedDoubleGuide||!app.referenceGuide.focus.gameObject.activeInHierarchy){firstGuide.error="The genuine automatic color handoff did not reach the forced double-tap overlay.";finishing=true;yield break;}
            firstGuide.navigationTarget=FirstField<int>("navigationTarget");firstGuide.selectedBeforeDouble=app.Selected;firstGuide.countBeforeDouble=app.State.Count;
            var zoomRect=(RectTransform)app.zoomButton.transform;var eventData=new UnityEngine.EventSystems.PointerEventData(guideEventSystem){position=RectTransformUtility.WorldToScreenPoint(null,zoomRect.TransformPoint(zoomRect.rect.center))};var hits=new List<UnityEngine.EventSystems.RaycastResult>();guideEventSystem.RaycastAll(eventData,hits);firstGuide.headerCaptured=hits.Count>0&&hits[0].gameObject==app.forcedGuideBlocker.gameObject;
            captureQueue.Enqueue("double-ready");
            while(app.referenceGuide.Elapsed%1.65f<.34f||app.referenceGuide.Elapsed%1.65f>.39f)yield return null;captureQueue.Enqueue("double-first-contact");
            while(app.referenceGuide.Elapsed%1.65f<.54f||app.referenceGuide.Elapsed%1.65f>.59f)yield return null;captureQueue.Enqueue("double-second-contact");yield return null;
            app.SelectGroup(app.State.NextGroup(app.Selected),true);firstGuide.manualSelectionBlocked=app.Selected==firstGuide.selectedBeforeDouble;
            app.Tap(Vector2.zero);firstGuide.wrongTapBlocked=app.Selected==firstGuide.selectedBeforeDouble&&app.State.Count==firstGuide.countBeforeDouble;
            point=app.board.ScreenCenter(firstGuide.navigationTarget);GuidePress(point);yield return new WaitForSecondsRealtime(.04f);GuideRelease(point+Vector2.right*13);firstGuide.dragCancelled=FirstField<float>("forcedTapAt")<0&&app.Selected==firstGuide.selectedBeforeDouble;
            GuidePress(point);yield return new WaitForSecondsRealtime(.31f);GuideRelease(point);firstGuide.longPressCancelled=FirstField<float>("forcedTapAt")<0&&app.Selected==firstGuide.selectedBeforeDouble;
            GuidePress(point);GuideRelease(point);app.gameObject.SendMessage("OnApplicationPause",true,SendMessageOptions.RequireReceiver);firstGuide.pauseResetTap=FirstField<float>("forcedTapAt")<0;captureQueue.Enqueue("double-paused");yield return new WaitForSecondsRealtime(.08f);
            app.gameObject.SendMessage("OnApplicationPause",false,SendMessageOptions.RequireReceiver);yield return null;while(!app.referenceGuide.VisualVisible)yield return null;firstGuide.resumedGuide=true;captureQueue.Enqueue("double-resumed");
            GuidePress(point);GuideRelease(point);firstGuide.singleTapDidNotSwitch=app.Selected==firstGuide.selectedBeforeDouble;yield return new WaitForSecondsRealtime(.1f);GuidePress(point);GuideRelease(point);
            firstGuide.selectedAfterDouble=app.Selected;firstGuide.countAfterDouble=app.State.Count;firstGuide.learnedSaved=app.Player.doubleTapLearned&&app.Player.doubleTapHandled;firstGuide.pendingCleared=!app.Player.doubleTapPending;
            captureQueue.Enqueue("double-success");yield return new WaitForSecondsRealtime(.8f);captureQueue.Enqueue("success-hold");yield return new WaitForSecondsRealtime(1.3f);firstGuide.successExpired=!app.guidePanel.activeInHierarchy;captureQueue.Enqueue("success-ended");yield return null;
            firstGuide.hintsAfter=app.Player.hints;finishing=true;
        }
        void GuidePress(Vector2 point)=>typeof(GlitterApp).GetMethod("ForcedGuidePress",System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic).Invoke(app,new object[]{point});
        void GuideRelease(Vector2 point)=>typeof(GlitterApp).GetMethod("ForcedGuideRelease",System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic).Invoke(app,new object[]{point,false});
        void RestoreGuideInput()
        {
            if(guideInputRestored||!guideInputCaptured)return;guideInputRestored=true;
            guideEventSystem.enabled=guideEventsEnabled;guideInput.enabled=guideInputEnabled;app.paletteMotion.ObservationInputHeld=guidePaletteInputHeld;app.GetComponent<GlitterGuideInput>().enabled=guideRawEnabled;
        }
        public void BeginPreferences(GlitterApp owner)
        {app=owner;started=Time.unscaledTime;preferences=new PreferenceEvidence();itemId="16";Application.logMessageReceived+=PreferenceLog;StartCoroutine(Capture());StartCoroutine(ObservePreferences());}
        void PreferenceLog(string message,string stack,LogType type)
        {if(preferences!=null&&string.IsNullOrEmpty(preferences.error)&&(type==LogType.Exception||type==LogType.Error)&&stack.Contains("GlitterPixel"))preferences.error=message;}
        IEnumerator ObservePreferences()
        {
            app.PlayCurrent();yield return null;bool[] original={app.Player.vibration,app.Player.sound,app.Player.highlight,app.Player.autoSwitch};string skin=app.Player.skin;
            preferences.hintsBefore=app.Player.hints;app.Hint();app.OpenSettings();captureQueue.Enqueue("settings-start");
            while(app.preferencesView.SettingsState==1&&app.preferencesView.SettingsElapsed<.10f)yield return null;captureQueue.Enqueue("settings-middle");
            while(app.preferencesView.SettingsState==1)yield return null;captureQueue.Enqueue("settings-open");
            while(app.board.Moving)yield return null;preferences.hintsAfter=app.Player.hints;
            app.ToggleSetting(0);float at=Time.unscaledTime+.06f;while(Time.unscaledTime<at)yield return null;captureQueue.Enqueue("toggle-middle");
            yield return new WaitForSecondsRealtime(.12f);for(int i=0;i<4;i++){if(i>0)app.ToggleSetting(i);yield return null;app.ToggleSetting(i);yield return new WaitForSecondsRealtime(.14f);}
            app.CloseSettings();at=Time.unscaledTime+.07f;while(Time.unscaledTime<at)yield return null;captureQueue.Enqueue("settings-close-middle");while(app.Modal)yield return null;captureQueue.Enqueue("settings-closed");
            preferences.originalSettingsRestored=original.SequenceEqual(new[]{app.Player.vibration,app.Player.sound,app.Player.highlight,app.Player.autoSwitch});
            app.OpenSkins();yield return null;captureQueue.Enqueue("skin-picker");app.CloseSkins();while(app.Modal)yield return null;
            int group=app.State.NextGroup(-1),seed;while(true)
            {
                seed=app.State.Board.Pixels[group].First(app.State.CanFill);var region=GlitterRules.Connected(app.State,seed);int remaining=app.State.Board.Pixels[group].Count(app.State.CanFill);
                if(region.Count==remaining)break;app.SelectGroup(group,true);app.Tap(app.board.ScreenCenter(seed));while(app.State.Visible<app.State.Count)yield return null;
            }
            app.SelectGroup(group,true);app.Tap(app.board.ScreenCenter(seed));var order=app.State.Order.ToArray();int arrived=0;Action<int[]> observe=cells=>arrived+=cells.Length;app.FillArrivalObserved+=observe;
            if(skin=="yarn")app.UseGem();else app.UseYarn();preferences.switchedCommitted=app.State.Count;preferences.switchedVisible=app.State.Visible;preferences.switchedOrderPreserved=order.SequenceEqual(app.State.Order);preferences.immediateSelection=app.Selected;
            while(app.SkinSwitching)yield return null;captureQueue.Enqueue("skin-settled");yield return new WaitForSecondsRealtime(.35f);preferences.delayedSelection=app.Selected;preferences.switchedArrivals=arrived;app.FillArrivalObserved-=observe;
            if(skin=="gem")app.UseGem();else if(skin=="yarn")app.UseYarn();else app.UseShimmer();yield return null;
            order=app.State.Order.ToArray();app.OpenSettings();yield return new WaitForSecondsRealtime(.25f);app.ReturnHomeFromSettings();preferences.homeOrderPreserved=order.SequenceEqual(app.State.Order);
            app.OpenSettings();yield return null;captureQueue.Enqueue("home-settings");app.CloseSettings();while(app.Modal)yield return null;app.PlayCurrent();preferences.resumeOrderPreserved=order.SequenceEqual(app.State.Order);
            int preview=Enumerable.Range(app.Player.currentLevel+1,app.Levels.Length-app.Player.currentLevel-1).First(i=>!app.Player.levels.Any(s=>s.id==app.Levels[i].level_id&&s.artwork==app.Levels[i].artwork_id&&(s.order.Length>0||s.completed||s.attempted||s.elapsed>0||s.hintUses>0)));
            preferences.restartIndex=preview;app.LoadLevel(preview);yield return null;if(app.unlockPanel.activeSelf)app.AcceptUnlock();app.Hint();while(app.board.Moving)yield return null;
            while(app.State.Progress<.5f)
            {
                group=app.State.NextGroup(-1);app.SelectGroup(group,true);seed=app.State.Board.Pixels[group].First(app.State.CanFill);app.Tap(app.board.ScreenCenter(seed));while(app.State.Visible<app.State.Count)yield return null;
            }
            yield return null;var save=app.Player.Level(app.Levels[preview]);preferences.seenBefore=app.floatingController.ShownProgress;preferences.elapsedBefore=save.elapsed;preferences.hintTotalBefore=save.hintUses;preferences.replayBefore=save.replayCount;preferences.restartBeforeCount=app.State.Count;
            app.RestartLevel();save=app.Player.Level(app.Levels[preview]);preferences.elapsedAfter=save.elapsed;preferences.hintTotalAfter=save.hintUses;preferences.replayAfter=save.replayCount;preferences.restartAfterCount=app.State.Count;preferences.seenAfter=app.floatingController.ShownProgress;captureQueue.Enqueue("restart-cleared");
            yield return null;app.PlayCurrent();captureQueue.Enqueue("end");finishing=true;
        }
        public void PrepareFloatingSample(GlitterApp owner)=>StartCoroutine(PrepareFloating(owner));
        IEnumerator PrepareFloating(GlitterApp owner)
        {
            owner.PlayCurrent();yield return null;
            while(owner.Player.currentLevel+1<owner.Config.unlockRDBoosterB)
            {
                int level=owner.LevelIndex;
                while(!owner.State.Complete)
                {
                    if(owner.unlockPanel.activeSelf)owner.AcceptUnlock();while(owner.InputBlocked)yield return null;
                    int group=owner.State.NextGroup(-1);owner.SelectGroup(group,true);int seed=owner.State.Board.Pixels[group].First(owner.State.CanFill);owner.Tap(owner.board.ScreenCenter(seed));while(owner.State.Visible<owner.State.Count)yield return null;
                }
                while(!owner.completionPage.activeSelf)yield return null;owner.NextLevel();while(owner.LevelIndex==level)yield return null;
            }
            BeginFloating(owner);float target=float.Parse(owner.Config.RDTipBoosterProgressB.Split(',')[0],System.Globalization.CultureInfo.InvariantCulture);
            while(owner.State.Progress*100<target)
            {
                if(owner.unlockPanel.activeSelf)owner.AcceptUnlock();while(owner.InputBlocked)yield return null;
                int group=owner.State.NextGroup(-1);owner.SelectGroup(group,true);int seed=owner.State.Board.Pixels[group].First(owner.State.CanFill);owner.Tap(owner.board.ScreenCenter(seed));while(owner.State.Visible<owner.State.Count)yield return null;
            }
        }
        public void BeginFloating(GlitterApp owner)
        {itemId="15";app=owner;state=app.State;started=Time.unscaledTime;floating=new FloatingEvidence{mainLevel=app.Player.currentLevel+1};StartCoroutine(Capture());}
        void TickFloatingObservation(float age)
        {
            var controller=app.floatingController;var phase=controller.CurrentPhase;
            if(phase==GlitterFloatingHint.Phase.Entering)
            {
                if(!enterQueued){enterQueued=true;captureQueue.Enqueue("entry-start");}
                if(controller.PhaseElapsed>=.25f&&!middleQueued){middleQueued=true;captureQueue.Enqueue("entry-middle");}
            }
            if(phase==GlitterFloatingHint.Phase.Visible)
            {
                if(!visibleQueued){visibleQueued=true;captureQueue.Enqueue("visible");}
                if(controller.VisibleElapsed>=.44f&&!pulseQueued){pulseQueued=true;captureQueue.Enqueue("pulse");}
                if(controller.VisibleElapsed>=1.9f&&!countdownQueued){countdownQueued=true;captureQueue.Enqueue("countdown");}
                if(controller.VisibleElapsed>=2.2f&&!claimSent)
                {claimSent=true;floating.beforeClaim=app.Player.hints;app.ClaimFloatingHint();app.ClaimFloatingHint();floating.afterClaim=app.Player.hints;captureQueue.Enqueue("claimed");}
            }
            if(claimSent&&controller.CurrentPhase==GlitterFloatingHint.Phase.Exiting&&controller.PhaseElapsed>=.15f&&!exitQueued){exitQueued=true;captureQueue.Enqueue("exit-middle");}
            floating.samples.Add(new FloatingSample{time=age,phaseTime=controller.PhaseElapsed,visibleTime=controller.VisibleElapsed,x=controller.card.anchoredPosition.x,iconScale=controller.icon.localScale.x,progress=controller.ring.progress,hints=app.Player.hints,phase=controller.CurrentPhase.ToString(),cardActive=controller.card.gameObject.activeSelf,receipt=app.ReceiptActive,nextUnixMs=app.Player.floatingAvailableUnixMs});
            if(claimSent&&controller.CurrentPhase==GlitterFloatingHint.Phase.Cooldown&&!endQueued){endQueued=true;captureQueue.Enqueue("end");finishing=true;}
        }
        public void BeginReceipt(GlitterApp owner,string action,string id)
        {
            itemId="14";app=owner;state=app.State;started=Time.unscaledTime;
            receipt=new ReceiptEvidence{scope="14 actual inventory/marker/wallet/receipt only; no fill algorithm checks",id=id,action=action,beforeInventory=app.Player.Count(id),beforeCoins=app.Player.coins};
            if(action=="cancel"||action=="layers")app.ClaimTool(id,1,action=="layers");
            else
            {
                if(!app.purchasePanel.activeSelf)app.UseTool(id);
                if(action=="buy"){app.BuyTool();app.BuyTool();}else {app.ClaimFreeTool();app.ClaimFreeTool();}
            }
            if(!app.ReceiptActive){result.error="The requested receipt did not start in the actual UI state.";finishing=true;}
            captureQueue.Enqueue("start");RecordReceipt(0);StartCoroutine(Capture());
        }
        void RecordReceipt(float age)
        {
            int i=Array.IndexOf(new[]{"hint","bomb","magic"},receipt.id);
            receipt.samples.Add(new ReceiptSample{time=age,age=app.ReceiptElapsed,inventory=app.Player.Count(receipt.id),coins=app.Player.coins,
                marker=app.toolCounts[i].gameObject.activeSelf?app.toolCounts[i].text:"+",badge=app.toolBadges[i].sprite.name,armed=app.Armed,active=app.ReceiptActive,arrived=app.ReceiptArrived,modal=app.Modal});
        }
        void TickReceiptObservation(float age)
        {
            if(app.State!=state){result.error="The receipt state changed during observation.";finishing=true;return;}
            if(age>=.17f&&!middleQueued){middleQueued=true;captureQueue.Enqueue("pop");}
            if(age>=.38f&&!holdQueued){holdQueued=true;captureQueue.Enqueue("hold");}
            if(age>=.9f&&!flightQueued&&receipt.action!="cancel"){flightQueued=true;captureQueue.Enqueue("flight");}
            if(app.ReceiptArrived&&app.ReceiptActive&&!arrivalQueued){arrivalQueued=true;captureQueue.Enqueue("arrival");}
            if(app.ReceiptElapsed>=1.37f&&!fadeQueued&&receipt.action!="cancel"){fadeQueued=true;captureQueue.Enqueue("fade");}
            if(receipt.action=="cancel")
            {
                if(app.ReceiptElapsed>=.42f&&!pauseSent){pauseSent=true;app.gameObject.SendMessage("OnApplicationPause",true);captureQueue.Enqueue("cancelled");}
                if(pauseSent&&!resumeSent&&age>=.65f){resumeSent=true;app.gameObject.SendMessage("OnApplicationPause",false);}
            }
            RecordReceipt(age);
            if(!app.ReceiptActive&&(receipt.action!="cancel"||resumeSent)&&!endQueued){endQueued=true;captureQueue.Enqueue("end");finishing=true;}
        }
        public void BeginPalette(GlitterApp owner,int seed,string systemId="07")
        {
            itemId=systemId;app=owner;state=app.State;paletteItem=app.paletteItems[state.Board.Groups[seed]];
            beforeCount=state.Count;beforeVisible=state.Visible;started=Time.unscaledTime;app.FillArrivalObserved+=OnArrivals;
            app.Tap(app.board.ScreenCenter(seed));expectedTargets=state.Order.Skip(beforeCount).ToArray();result.before=beforeCount;
            result.scope=systemId+" current presentation only; no algorithm assertion or pause/resume test repeated";
            captureQueue.Enqueue("start");StartCoroutine(Capture());
        }
        public void Begin(GlitterApp owner,int seed,int[] targets,int[] expectedOrder,int[] expectedCounts)
        {
            app=owner;state=app.State;expectedTargets=targets;beforeCount=state.Count;beforeVisible=state.Visible;started=Time.unscaledTime;
            app.FillArrivalObserved+=OnArrivals;
            app.Tap(app.board.ScreenCenter(seed));
            result.precommitMatchesOriginal=state.Order.SequenceEqual(expectedOrder)&&state.GroupCount.SequenceEqual(expectedCounts);
            result.visibleWaitedForArrival=state.Visible==beforeVisible;result.before=beforeCount;
            captureQueue.Enqueue("start");StartCoroutine(Capture());
        }
        void OnArrivals(int[] cells)
        {foreach(int i in cells)if(Array.IndexOf(expectedTargets,i)>=0)arrivals.Add(i);}
        void LateUpdate()
        {
            if(progressRuntimeEvidence!=null)return;
            if(profileBootstrapEvidence!=null)return;
            if(galleryLifecycleEvidence!=null)return;
            if(galleryUpgradeEvidence!=null)return;
            if(galleryDetailEvidence!=null){if(app.galleryView.detail.Showing)galleryDetailEvidence.samples.Add(GalleryDetailNow("frame"));return;}
            if(galleryPreviewEvidence!=null)return;
            if(galleryEvidence!=null)return;
            if(homeEvidence!=null)return;
            if(integratedEvidence!=null)return;
            if(continueEvidence!=null)return;
            if(actionEvidence!=null)return;
            if(artworkEvidence!=null)return;
            if(coinEvidence!=null){TickCoinObservation();return;}
            if(app==null||finished)return;float age=Time.unscaledTime-started;
            if(replayEvidence!=null){TickReplayObservation();return;}
            if(completionUIEvidence!=null){TickCompletionUIObservation();return;}
            if(tailEvidence!=null){if(tailSampling)tailEvidence.samples.Add(TailNow());return;}
            if(sequenceEvidence!=null){TickSequenceObservation();return;}
            if(interfaceEvidence!=null){if(interfaceSampling)interfaceEvidence.samples.Add(InterfaceNow());return;}
            if(progressEvidence!=null){if(progressSampling)progressEvidence.samples.Add(ProgressNow());return;}
            if(feedbackEvidence!=null){if(feedbackSampling)feedbackEvidence.samples.Add(FeedbackNow());return;}
            if(judgmentEvidence!=null)return;
            if(hardEvidence!=null){if(hardSampling&&app.State!=null)hardEvidence.samples.Add(HardSample());return;}
            if(firstLifecycle!=null){if(firstLifecycleSampling&&app.State!=null)firstLifecycle.samples.Add(FirstLifecycleSampleNow());return;}
            if(idleGuide!=null){if(idleSampling&&app.State!=null&&(age-idleLastSample>=.05f||idleLastVisible!=app.idleZoomGuide.VisualVisible)){idleLastSample=age;idleLastVisible=app.idleZoomGuide.VisualVisible;idleGuide.samples.Add(IdleSample());}return;}
            if(styleGuide!=null){if(styleSampling&&app.State!=null)styleGuide.samples.Add(StyleSample());return;}
            if(toolGuide!=null){if(toolSampling&&app.State!=null)toolGuide.samples.Add(ToolSample());return;}
            if(zoomGuide!=null){if(zoomSampling&&app.State!=null)zoomGuide.samples.Add(ZoomSample());return;}
            if(firstGuide!=null){if(app.State!=null)firstGuide.samples.Add(GuideSample());return;}
            if(preferences!=null)
            {preferences.samples.Add(new PreferenceSample{time=age,alpha=app.preferencesView.settingsOpacity.alpha,scale=app.preferencesView.settingsCard.localScale.x,knob=app.settingKnobs[0].rectTransform.anchoredPosition.x,modal=app.Modal,settings=app.settingsPanel.activeSelf,skinSwitching=app.SkinSwitching,skin=app.Player.skin,committed=app.State.Count,visible=app.State.Visible,selected=app.Selected,hints=app.Player.hints});return;}
            if(floating!=null){TickFloatingObservation(age);return;}
            if(receipt!=null){TickReceiptObservation(age);return;}
            if(app.State!=state){Abort("The gameplay state changed during observation.");return;}
            if(previousSample!=Time.unscaledTime)
            {
                previousSample=Time.unscaledTime;result.samples.Add(new Sample{time=age,committed=state.Count,visible=state.Visible,pending=state.Count-state.Visible,completing=app.Completing});
            }
            if(age>=.10f&&!middleQueued){middleQueued=true;captureQueue.Enqueue("middle");}
            if(itemId=="12"&&age>=.5f&&!waveQueued){waveQueued=true;captureQueue.Enqueue("wave-middle");}
            if(itemId=="13"&&age>=.42f&&!loopQueued){loopQueued=true;captureQueue.Enqueue("loop-middle");}
            if(itemId=="13"&&age>=.82f&&!approachQueued){approachQueued=true;captureQueue.Enqueue("approach");}
            if(paletteItem==null&&age>=.12f&&!pauseSent)
            {
                pauseSent=true;app.gameObject.SendMessage("OnApplicationPause",true,SendMessageOptions.RequireReceiver);
                result.pauseKeptPending=state.Count-state.Visible==expectedTargets.Length;
            }
            if(paletteItem==null&&age>=.45f&&!resumeSent)
            {
                resumeSent=true;result.pauseKeptPending&=state.Visible==beforeVisible;
                app.gameObject.SendMessage("OnApplicationPause",false,SendMessageOptions.RequireReceiver);
            }
            if(state.Visible>beforeVisible&&!impactQueued){impactQueued=true;captureQueue.Enqueue("arrivals");}
            if(paletteItem!=null&&paletteItem.Removing&&paletteItem.RemovalProgress>=.33f&&!removalQueued)
            {removalQueued=true;captureQueue.Enqueue("removal-middle");}
            if(state.Visible>=beforeVisible+expectedTargets.Length)
            {
                if(lastVisibleAt<0)lastVisibleAt=Time.unscaledTime;
                float ending=itemId=="13"?2.1f:itemId=="12"?1.25f:.95f;
                if(Time.unscaledTime-lastVisibleAt>=ending&&!endQueued){endQueued=true;captureQueue.Enqueue("end");finishing=true;}
            }
            if(age>12&&!finishing)Abort("The expected arrivals did not drain within the observation window.");
        }
        IEnumerator Capture()
        {
            while(!finished)
            {
                yield return new WaitForEndOfFrame();
                if(captureQueue.Count>0)
                {
                    string label=captureQueue.Dequeue();int w=Screen.width,h=Screen.height;
                    if(firstGuide!=null)firstGuide.poses.Add(new FirstGuideShot{name=label,sample=GuideSample()});
                    if(zoomGuide!=null)zoomGuide.poses.Add(new ZoomGuideShot{name=label,sample=ZoomSample()});
                    if(toolGuide!=null)toolGuide.poses.Add(new ToolGuideShot{name=label,sample=ToolSample()});
                    if(styleGuide!=null)styleGuide.poses.Add(new StyleGuideShot{name=label,sample=StyleSample()});
                    if(idleGuide!=null)idleGuide.poses.Add(new IdleGuideShot{name=label,sample=IdleSample()});
                    if(firstLifecycle!=null)firstLifecycle.poses.Add(new FirstLifecycleShot{name=label,sample=FirstLifecycleSampleNow()});
                    if(hardEvidence!=null)hardEvidence.poses.Add(new HardIntroShot{name=label,sample=HardSample()});
                    if(feedbackEvidence!=null)feedbackEvidence.poses.Add(new FeedbackShot{name=label,sample=FeedbackNow()});
                    if(progressEvidence!=null)progressEvidence.poses.Add(ProgressFrame(label));
                    if(interfaceEvidence!=null)interfaceEvidence.poses.Add(new InterfaceShot{name=label,sample=InterfaceNow()});
                    if(sequenceEvidence!=null)sequenceEvidence.poses.Add(new SequenceShot{name=label,sample=SequenceNow()});
                    if(tailEvidence!=null)tailEvidence.poses.Add(new TailShot{name=label,sample=TailNow()});
                    if(completionUIEvidence!=null)completionUIEvidence.poses.Add(new CompletionUIShot{name=label,sample=CompletionUINow()});
                    if(replayEvidence!=null&&replaySampling)replayEvidence.poses.Add(new ReplayShot{name=label,sample=ReplayNow()});
                    if(coinEvidence!=null)coinEvidence.poses.Add(CoinFrame(label));
                    if(artworkEvidence!=null)artworkEvidence.poses.Add(new ArtworkShot{name=label,sample=ArtworkNow()});
                    if(actionEvidence!=null)actionEvidence.poses.Add(new ActionShot{name=label,sample=ActionNow()});
                    if(continueEvidence!=null)continueEvidence.poses.Add(new ContinueShot{name=label,sample=ContinueNow()});
                    if(integratedEvidence!=null)integratedEvidence.poses.Add(IntegratedFrame(label));
                    if(homeEvidence!=null)homeEvidence.poses.Add(new HomeShot{name=label,sample=HomeNow()});
                    if(galleryEvidence!=null)galleryEvidence.poses.Add(GalleryNow(label));
                    if(galleryPreviewEvidence!=null)galleryPreviewEvidence.poses.Add(GalleryPreviewNow(label));
                    if(galleryDetailEvidence!=null)galleryDetailEvidence.poses.Add(GalleryDetailNow(label));
                    if(galleryUpgradeEvidence!=null)galleryUpgradeEvidence.poses.Add(GalleryDetailNow(label));
                    if(galleryLifecycleEvidence!=null)galleryLifecycleEvidence.poses.Add(GalleryDetailNow(label));
                    if(profileBootstrapEvidence!=null)profileBootstrapEvidence.poses.Add(ProfileBootstrapNow(label));
                    if(progressRuntimeEvidence!=null)progressRuntimeEvidence.poses.Add(ProgressRuntimeNow(label));
                    var rt=RenderTexture.GetTemporary(w,h,0,RenderTextureFormat.ARGB32);ScreenCapture.CaptureScreenshotIntoRenderTexture(rt);requests++;
                    AsyncGPUReadback.Request(rt,0,TextureFormat.RGBA32,request=>
                    {
                        if(request.hasError)result.error="GPU screenshot readback failed.";
                        else shots.Add(new Shot{name=label,pixels=request.GetData<Color32>().ToArray(),width=w,height=h});
                        requests--;RenderTexture.ReleaseTemporary(rt);
                    });
                }
                if(finishing&&captureQueue.Count==0&&requests==0)Finish();
            }
        }
        void Finish()
        {
            if(finished)return;finished=true;app.FillArrivalObserved-=OnArrivals;
            if(progressRuntimeEvidence!=null)
            {ReleaseProgressRuntimeObservation();progressRuntimeEvidence.screenshots=SaveShots("21-progress-runtime-"+progressRuntimeEvidence.mode);File.WriteAllText("work/glitter-pixel/verification/21-progress-runtime-"+progressRuntimeEvidence.mode+".json",JsonUtility.ToJson(progressRuntimeEvidence,true));Destroy(this);return;}
            if(profileBootstrapEvidence!=null)
            {ReleaseProfileBootstrapObservation();profileBootstrapEvidence.screenshots=SaveShots("21-profile-bootstrap");File.WriteAllText("work/glitter-pixel/verification/21-profile-bootstrap-runtime.json",JsonUtility.ToJson(profileBootstrapEvidence,true));Destroy(this);return;}
            if(galleryLifecycleEvidence!=null)
            {ReleaseGalleryLifecycleObservation();galleryLifecycleEvidence.screenshots=SaveShots("20-gallery-lifecycle-"+galleryLifecycleEvidence.mode);File.WriteAllText("work/glitter-pixel/verification/20-gallery-lifecycle-"+galleryLifecycleEvidence.mode+".json",JsonUtility.ToJson(galleryLifecycleEvidence,true));Destroy(this);return;}
            if(galleryUpgradeEvidence!=null)
            {ReleaseGalleryUpgradeObservation();galleryUpgradeEvidence.screenshots=SaveShots("20-gallery-upgrade-"+galleryUpgradeEvidence.mode);File.WriteAllText("work/glitter-pixel/verification/20-gallery-upgrade-"+galleryUpgradeEvidence.mode+".json",JsonUtility.ToJson(galleryUpgradeEvidence,true));Destroy(this);return;}
            if(galleryDetailEvidence!=null)
            {ReleaseGalleryDetailObservation();galleryDetailEvidence.screenshots=SaveShots("20-gallery-detail-"+galleryDetailEvidence.mode);File.WriteAllText("work/glitter-pixel/verification/20-gallery-detail-"+galleryDetailEvidence.mode+".json",JsonUtility.ToJson(galleryDetailEvidence,true));Destroy(this);return;}
            if(galleryPreviewEvidence!=null)
            {ReleaseGalleryPreviewObservation();galleryPreviewEvidence.screenshots=SaveShots("20-gallery-preview-"+galleryPreviewEvidence.mode);File.WriteAllText("work/glitter-pixel/verification/20-gallery-preview-"+galleryPreviewEvidence.mode+".json",JsonUtility.ToJson(galleryPreviewEvidence,true));Destroy(this);return;}
            if(galleryEvidence!=null)
            {ReleaseGalleryObservation();galleryEvidence.screenshots=SaveShots("20-gallery-list");File.WriteAllText("work/glitter-pixel/verification/20-gallery-list.json",JsonUtility.ToJson(galleryEvidence,true));Destroy(this);return;}
            if(homeEvidence!=null)
            {ReleaseHomeObservation();homeEvidence.screenshots=SaveShots("20-home-"+homeEvidence.mode);File.WriteAllText("work/glitter-pixel/verification/20-home-"+homeEvidence.mode+".json",JsonUtility.ToJson(homeEvidence,true));Destroy(this);return;}
            if(integratedEvidence!=null)
            {RestoreGuideInput();ReleaseIntegratedObservation();integratedEvidence.screenshots=SaveShots("19-integrated");File.WriteAllText("work/glitter-pixel/verification/19-integrated-runtime.json",JsonUtility.ToJson(integratedEvidence,true));Destroy(this);return;}
            if(continueEvidence!=null)
            {ReleaseContinueObservation();continueEvidence.screenshots=SaveShots("19-continue-"+continueEvidence.mode);File.WriteAllText("work/glitter-pixel/verification/19-continue-"+continueEvidence.mode+".json",JsonUtility.ToJson(continueEvidence,true));Destroy(this);return;}
            if(actionEvidence!=null)
            {ReleaseActionObservation();actionEvidence.screenshots=SaveShots("19-actions-"+actionEvidence.mode);File.WriteAllText("work/glitter-pixel/verification/19-actions-"+actionEvidence.mode+".json",JsonUtility.ToJson(actionEvidence,true));Destroy(this);return;}
            if(artworkEvidence!=null)
            {RestoreGuideInput();ReleaseArtworkObservation();artworkEvidence.screenshots=SaveShots("19-artwork-"+artworkEvidence.mode);File.WriteAllText("work/glitter-pixel/verification/19-artwork-"+artworkEvidence.mode+".json",JsonUtility.ToJson(artworkEvidence,true));Destroy(this);return;}
            if(coinEvidence!=null)
            {coinEvents.enabled=coinEventsEnabled;app.CompletionCoinArrived-=RecordCoinArrival;coinEvidence.screenshots=SaveShots("19-coins-"+coinEvidence.path);File.WriteAllText("work/glitter-pixel/verification/19-coins-"+coinEvidence.path+".json",JsonUtility.ToJson(coinEvidence,true));Destroy(this);return;}
            if(replayEvidence!=null)
            {replayEvents.enabled=replayEventsEnabled;replayEvidence.screenshots=SaveShots("19-replay-"+replayEvidence.skin);File.WriteAllText("work/glitter-pixel/verification/19-replay-"+replayEvidence.skin+".json",JsonUtility.ToJson(replayEvidence,true));Destroy(this);return;}
            if(completionUIEvidence!=null)
            {completionEvents.enabled=completionEventsWasEnabled;completionUIEvidence.screenshots=SaveShots("19-completion-ui-"+completionUIEvidence.path);File.WriteAllText("work/glitter-pixel/verification/19-completion-ui-"+completionUIEvidence.path+".json",JsonUtility.ToJson(completionUIEvidence,true));Destroy(this);return;}
            if(tailEvidence!=null)
            {RestoreGuideInput();tailEvidence.screenshots=SaveShots("19-sequence-tail");File.WriteAllText("work/glitter-pixel/verification/19-sequence-tail.json",JsonUtility.ToJson(tailEvidence,true));Destroy(this);return;}
            if(sequenceEvidence!=null)
            {RestoreGuideInput();app.CompletionPhaseObserved-=RecordSequencePhase;sequenceEvidence.screenshots=SaveShots("19-sequence-"+sequenceEvidence.skin);File.WriteAllText("work/glitter-pixel/verification/19-sequence-"+sequenceEvidence.skin+".json",JsonUtility.ToJson(sequenceEvidence,true));Destroy(this);return;}
            if(interfaceEvidence!=null)
            {RestoreGuideInput();interfaceEvidence.screenshots=SaveShots("18-interfaces");File.WriteAllText("work/glitter-pixel/verification/18-interfaces-runtime.json",JsonUtility.ToJson(interfaceEvidence,true));Destroy(this);return;}
            if(progressEvidence!=null)
            {RestoreGuideInput();app.ProgressArrivalObserved-=RecordProgressArrival;progressEvidence.screenshots=SaveShots("18-progress");File.WriteAllText("work/glitter-pixel/verification/18-progress-runtime.json",JsonUtility.ToJson(progressEvidence,true));Destroy(this);return;}
            if(feedbackEvidence!=null)
            {RestoreGuideInput();string name=feedbackEvidence.timingOnly?"18-feedback-timing":"18-feedback-runtime";feedbackEvidence.screenshots=SaveShots(name);File.WriteAllText("work/glitter-pixel/verification/"+name+".json",JsonUtility.ToJson(feedbackEvidence,true));Destroy(this);return;}
            if(judgmentEvidence!=null)
            {RestoreGuideInput();app.JudgmentObserved-=RecordJudgment;File.WriteAllText("work/glitter-pixel/verification/18-judgment-runtime.json",JsonUtility.ToJson(judgmentEvidence,true));Destroy(this);return;}
            if(hardEvidence!=null)
            {RestoreGuideInput();hardEvidence.screenshots=SaveShots("18-hard-"+hardEvidence.path);if(string.IsNullOrEmpty(hardEvidence.error))hardEvidence.error=result.error;File.WriteAllText("work/glitter-pixel/verification/18-hard-"+hardEvidence.path+".json",JsonUtility.ToJson(hardEvidence,true));Destroy(this);return;}
            if(firstLifecycle!=null)
            {RestoreGuideInput();firstLifecycle.screenshots=SaveShots("17-first-life-"+firstLifecycle.path);if(string.IsNullOrEmpty(firstLifecycle.error))firstLifecycle.error=result.error;File.WriteAllText("work/glitter-pixel/verification/17-first-life-"+firstLifecycle.path+".json",JsonUtility.ToJson(firstLifecycle,true));Destroy(this);return;}
            if(idleGuide!=null)
            {RestoreGuideInput();idleGuide.screenshots=SaveShots("17-idle");if(string.IsNullOrEmpty(idleGuide.error))idleGuide.error=result.error;File.WriteAllText("work/glitter-pixel/verification/17-idle.json",JsonUtility.ToJson(idleGuide,true));Destroy(this);return;}
            if(styleGuide!=null)
            {RestoreGuideInput();styleGuide.screenshots=SaveShots("17-style-"+styleGuide.path);if(string.IsNullOrEmpty(styleGuide.error))styleGuide.error=result.error;File.WriteAllText("work/glitter-pixel/verification/17-style-"+styleGuide.path+".json",JsonUtility.ToJson(styleGuide,true));Destroy(this);return;}
            if(toolGuide!=null)
            {RestoreGuideInput();toolGuide.screenshots=SaveShots("17-tool-"+toolGuide.id);if(string.IsNullOrEmpty(toolGuide.error))toolGuide.error=result.error;File.WriteAllText("work/glitter-pixel/verification/17-tool-"+toolGuide.id+".json",JsonUtility.ToJson(toolGuide,true));Destroy(this);return;}
            if(zoomGuide!=null)
            {RestoreGuideInput();zoomGuide.screenshots=SaveShots("17-zoom-"+zoomGuide.path);if(string.IsNullOrEmpty(zoomGuide.error))zoomGuide.error=result.error;File.WriteAllText("work/glitter-pixel/verification/17-zoom-"+zoomGuide.path+".json",JsonUtility.ToJson(zoomGuide,true));Destroy(this);return;}
            if(firstGuide!=null)
            {RestoreGuideInput();firstGuide.screenshots=SaveShots("17-double");if(string.IsNullOrEmpty(firstGuide.error))firstGuide.error=result.error;File.WriteAllText("work/glitter-pixel/verification/17-double-runtime.json",JsonUtility.ToJson(firstGuide,true));Destroy(this);return;}
            if(preferences!=null)
            {preferences.screenshots=SaveShots("16-preferences");if(string.IsNullOrEmpty(preferences.error))preferences.error=result.error;File.WriteAllText("work/glitter-pixel/verification/16-preferences-runtime.json",JsonUtility.ToJson(preferences,true));Destroy(this);return;}
            if(floating!=null)
            {
                floating.screenshots=SaveShots("15-floating");floating.error=result.error;floating.shown=app.floatingController.ShownProgress;
                app.LoadLevel(app.LevelIndex);floating.reloadedShown=app.floatingController.ShownProgress;floating.reloadedPhase=app.floatingController.CurrentPhase.ToString();floating.pendingAfterReload=app.floatingController.PendingProgressCount;
                File.WriteAllText("work/glitter-pixel/verification/15-floating-runtime.json",JsonUtility.ToJson(floating,true));Destroy(this);return;
            }
            if(receipt!=null)
            {
                receipt.screenshots=SaveShots("14-receipt-"+receipt.action);receipt.error=result.error;
                File.WriteAllText("work/glitter-pixel/verification/14-receipt-"+receipt.action+".json",JsonUtility.ToJson(receipt,true));Destroy(this);return;
            }
            result.resumeDrainedPending=state.Visible>=beforeVisible+expectedTargets.Length;result.after=state.Count;
            result.arrivalOrderMatchesOriginal=arrivals.SequenceEqual(expectedTargets);
            result.screenshots=SaveShots(itemId+"-fill");
            string report=paletteItem==null?JsonUtility.ToJson(result,true):JsonUtility.ToJson(new PaletteEvidence{scope=result.scope,before=result.before,after=result.after,
                capturedRemovalMiddle=shots.Any(s=>s.name=="removal-middle"),samples=result.samples,screenshots=result.screenshots,error=result.error},true);
            File.WriteAllText("work/glitter-pixel/verification/"+itemId+"-fill-runtime.json",report);
            Debug.Log("[GlitterPixel "+itemId+"] Actual animation observation recorded.");Destroy(this);
        }
        string[] SaveShots(string prefix)
        {
            string folder="work/glitter-pixel/verification/"+prefix+"-"+DateTime.UtcNow.ToString("HHmmssfff");Directory.CreateDirectory(folder);
            var paths=new List<string>();
            foreach(var shot in shots)
            {
                if(SystemInfo.graphicsUVStartsAtTop)
                {
                    var row=new Color32[shot.width];
                    for(int y=0;y<shot.height/2;y++)
                    {
                        int top=y*shot.width,bottom=(shot.height-1-y)*shot.width;
                        Array.Copy(shot.pixels,top,row,0,shot.width);Array.Copy(shot.pixels,bottom,shot.pixels,top,shot.width);Array.Copy(row,0,shot.pixels,bottom,shot.width);
                    }
                }
                var image=new Texture2D(shot.width,shot.height,TextureFormat.RGBA32,false,true);image.SetPixels32(shot.pixels);image.Apply();
                string path=folder+"/"+shot.name+".png";File.WriteAllBytes(path,image.EncodeToPNG());paths.Add(path);Destroy(image);
            }
            return paths.ToArray();
        }
        void Abort(string error)
        {result.error=error;finishing=true;if(pauseSent&&!resumeSent){resumeSent=true;app.gameObject.SendMessage("OnApplicationPause",false,SendMessageOptions.RequireReceiver);}}
        void OnDestroy(){Application.logMessageReceived-=PreferenceLog;Application.logMessageReceived-=FirstGuideLog;Application.logMessageReceived-=ZoomGuideLog;Application.logMessageReceived-=ToolGuideLog;Application.logMessageReceived-=StyleGuideLog;Application.logMessageReceived-=IdleGuideLog;Application.logMessageReceived-=FirstLifecycleLog;Application.logMessageReceived-=HardIntroLog;Application.logMessageReceived-=JudgmentLog;Application.logMessageReceived-=FeedbackLog;Application.logMessageReceived-=ProgressLog;Application.logMessageReceived-=InterfaceLog;Application.logMessageReceived-=SequenceLog;Application.logMessageReceived-=TailLog;Application.logMessageReceived-=CompletionUILog;Application.logMessageReceived-=ReplayLog;RestoreGuideInput();if(app!=null){app.FillArrivalObserved-=OnArrivals;app.JudgmentObserved-=RecordJudgment;app.ProgressArrivalObserved-=RecordProgressArrival;app.CompletionPhaseObserved-=RecordSequencePhase;}}
    }
}
#endif
