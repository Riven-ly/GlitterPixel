using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.IO;
using UnityEngine;
using UnityEngine.UI;

namespace GlitterPixel
{
    [Serializable] public sealed class GlitterFlight
    {
        public int cell,group;public long sequence;public float launch,size;public Vector2 source;public Color color;public bool visible=true,effect=true,tailLimited,shine;
    }
    public sealed class GlitterThread
    {
        public int group,arrived;public List<int> cells;public float started,interval,startSize,arcSign,retractAt=-1;public Vector2 head,source,lastOrigin;public GlitterThreadRequest request;
    }
    public sealed class GlitterThreadRequest {public int group,remaining;public List<int> overflow;public bool tailScheduled;}

    public sealed partial class GlitterApp : MonoBehaviour
    {
        [Header("Original 1.4101 configuration")]
        [Range(0,2)] public int campaignGroup=1;
        [Tooltip("-1 continues the local save. Editor preview only; normal builds use the saved level.")]
        public int editorStartLevel=-1;
        public Canvas canvas;
        public GlitterBoardView board;
        public GlitterShimmerFill shimmerFill;
        public GameObject gamePage,homePage,completionPage,galleryPage;
        public GameObject settingsPanel,skinPanel,purchasePanel,rewardPanel,guidePanel,unlockPanel;
        public GameObject settingsEntry,zoomButton,skinButton,cycleButton;
        public Text[] coinLabels;
        public Text progressLabel;
        public Image progressFill;
        public Image[] milestoneImages;
        public ScrollRect paletteScroll;
        public GlitterPaletteScroll paletteMotion;
        public RectTransform paletteContent;
        public GlitterPaletteItem[] paletteItems;
        public Button[] toolButtons;
        public Image[] toolIcons,toolLocks,toolBadges;
        public Text[] toolCounts,toolLockLabels;
        public RawImage homePreview,resultImage;
        public Text homeLevel,homeProgress,resultTime,resultRating,resultCombo,resultMessage,resultReward,nextCaption;
        public GlitterCompletionView completionView;
        public GlitterCompletionReplay completionReplay;
        public bool CollectingCompletionCoins=>collecting;
        public Image[] resultGrades;
        public Button resultNext,resultBonus;
        public Text[] settingLabels;
        public Image[] settingTracks,settingKnobs;
        public Text purchaseTitle,purchaseDescription,purchaseQuantity,purchasePrice,purchaseFree;
        public Image purchaseIcon,rewardIcon,toolEffectIcon;
        public RectTransform rewardRays;
        public Text rewardAmount,unlockTitle,unlockDescription;
        public Image unlockIcon;
        public GlitterEffectsGraphic effects;
        public Image judgmentImage;
        public GlitterJudgmentFeedback judgmentFeedback;
        public Text toastLabel;
        public GameObject floatingHint;
        public GlitterFloatingGraphic floatingHintRing;
        public GlitterFloatingHint floatingController;
        public Text floatingHintAmount;
        public GlitterGalleryView galleryView;
        public GlitterGalleryPreviewLoader GalleryPreviews {get;private set;}
        public AudioSource soundSource,loopSource,completionSource,toolSource;

        public GlitterPlayer Player { get; private set; }
        public GlitterConfig Config { get; private set; }
        public GlitterState State { get; private set; }
        public GlitterLevel[] Levels { get; private set; }
        public int LevelIndex { get; private set; }
        public int Selected { get; private set; }=-1;
        public string Armed { get; private set; }="";
        public float CanvasScale => canvas.scaleFactor;
        public float LastInteraction;
        public bool Completing { get; private set; }
        public bool Modal => collecting||settingsModalHeld||skinModalHeld||settingsPanel.activeSelf||skinPanel.activeSelf||purchasePanel.activeSelf||rewardPanel.activeSelf||unlockPanel.activeSelf;
        public bool InputBlocked => applicationPaused||skinSwitching||restartBusy||State==null||!gamePage.activeSelf||Completing||Modal||board.Moving||presenting;
        public bool GesturesBlocked => applicationPaused||skinSwitching||restartBusy||State==null||!gamePage.activeSelf||Completing||Modal||board.Moving||tutorialPhase>0||ForcedDoubleGuide||ToolIntroCaptureInput;
        public readonly List<GlitterFlight> Flights=new List<GlitterFlight>();
        public readonly List<GlitterThread> Threads=new List<GlitterThread>();
        readonly List<GlitterBombWave> bombWaves=new List<GlitterBombWave>();
        public string PresentingTool => presentingId;
        public float ToolAge => presentingId.Length==0?-1:Time.unscaledTime-toolStarted;
        public int ToolCell => toolCell;
        public readonly List<GlitterRibbon> Ribbons=new List<GlitterRibbon>();
#if UNITY_EDITOR
        public event Action<int[]> FillArrivalObserved;
#endif

        GlitterLevelSave levelSave;
        GlitterCompletionSummary completionSummary;
        GlitterCompletionSummary CompletionSummary=>completionSummary??(completionSummary=new GlitterCompletionSummary(levelSave.elapsed,Levels[LevelIndex].fill_steps,Config.AverageFillStepSeconds,onePassColors.MaxCombo,onePassColors.Grade,board.Skin,UnityEngine.Random.Range));
        bool hadSavedAttempt;
        int generation,selectionGeneration,toolGeneration,feedbacks,combo;
        readonly GlitterJudgmentStreak judgmentComponents=new GlitterJudgmentStreak();
        readonly GlitterOnePassColors onePassColors=new GlitterOnePassColors();
        bool[] groupNotified;
        float doubleTime=-1,lastPlaced=-100,displayedProgress,lastCheckpoint;
        Vector2 doublePosition;
        string purchaseTool="hint",presentingId="";
        bool presenting;
        int toolCell=-1;
        float toolStarted;
        Vector2 toolSourceScreen;
        AudioClip magicSweep;
        int tutorialPhase,guideTarget=-1,guideGroup;
        long nextFlightSequence;int nextGemLane;
        bool applicationPaused,applicationFocused=true;
        float judgmentPausedAt,judgmentPausedSeconds;
        float JudgmentClock=>(applicationPaused?judgmentPausedAt:Time.realtimeSinceStartup)-judgmentPausedSeconds;

        void Start()
        {
            gameplayShaders.WarmUp();
            Application.targetFrameRate=60;Screen.sleepTimeout=SleepTimeout.NeverSleep;
            Config=GlitterConfig.Load();Player=GlitterPlayer.Load(Config);
            InitializeLaunchEntries();
            artworkCache=new GlitterArtworkCache(Path.GetDirectoryName(Player.ProfilePath));InitializeProgressStorage();
            GalleryPreviews=new GlitterGalleryPreviewLoader(artworkCache);
            galleryView.Initialize();
            progressView.MilestoneReached+=OnProgressMilestone;
            completionView.InitialReplayRequested+=()=>completionReplay.Replay();
            completionCoins.Arrived+=OnCompletionCoinArrived;
#if UNITY_EDITOR
            campaignGroup=UnityEditor.SessionState.GetInt("GlitterPixel18PreviewGroup",campaignGroup);
#endif
            Levels=GlitterLevel.Load(campaignGroup);
            board.ShimmerGroupStarted+=()=>PlaySound("assets/audio/sfx/color_complete",1.05f);
            for(int i=0;i<settingTracks.Length;i++){int index=i;settingTracks[i].GetComponent<Button>().onClick.AddListener(()=>ToggleSetting(index));}
            ClosePanels();LastInteraction=Time.unscaledTime;
            int initial=Player.tutorialDone?Mathf.Clamp(Player.currentLevel,0,Levels.Length-1):0;
            if(Application.isEditor&&editorStartLevel>=0)initial=Mathf.Clamp(editorStartLevel,0,Levels.Length-1);
            if(Player.tutorialDone&&editorStartLevel<0)ShowHomeCore(false);else LoadLevel(initial);
        }
        public void LoadLevel(int index)=>LoadLevelCore(index,true);
        void LoadLevelCore(int index,bool gameplay)
        {
            homeTransitioning=false;board.enabled=true;
            ResetCompletionNavigation();
            ResetCompletionPresentation();CloseHardIntro();judgmentFeedback.Stop();FinishReceipt(false);floatingController.LeaveLevel();ResetPreferences();generation++;toolGeneration++;selectionGeneration++;feedbackGeneration++;StopAllCoroutines();feedbacks=0;nextFlightSequence=0;nextGemLane=0;
            SaveProgress();Flights.Clear();Threads.Clear();bombWaves.Clear();shimmerFill.Clear();effects.ClearToolImpacts();ClearProgressFlights();pendingFillSources.Clear();loopSource.Stop();toolSource.Stop();ClosePanels();
            EndProgressContext();
            LaunchEntries.Release(this);if(gameplay)LaunchEntries.Acquire(this);
            Completing=false;presenting=false;presentingId=Armed="";toolEffectIcon.gameObject.SetActive(false);ResetFirstTutorial();ClearToolTutorial();
            int nextIndex=Mathf.Clamp(index,0,Levels.Length-1);var nextLevel=Levels[nextIndex];var nextRecord=Player.Level(nextLevel);var rawBoard=levelPreparation.Load(nextLevel);var savedProgress=ProgressStore.Load(nextLevel,rawBoard,nextRecord);
            LevelIndex=nextIndex;levelSave=nextRecord;
            completionSummary=null;levelSave.RestoreLegacyReceipt(Levels[LevelIndex],Config);
            hadSavedAttempt=!levelSave.completed&&!levelSave.lastAttemptReplayed&&(levelSave.attempted||levelSave.elapsed>0||levelSave.hintUses>0);if(gameplay){levelSave.attempted=true;levelSave.lastAttemptReplayed=false;}
            State=new GlitterState(rawBoard,savedProgress.Order);levelSave.order=State.Order.ToArray();BeginProgressContext(gameplay);
            loadedCompletionBitmap=State.Complete;CurrentArtworkJob=null;var completedStyle=State.Complete&&gameplay?artworkCache.ResolveStyle(Levels[LevelIndex],levelSave):new GlitterCompletedStyle(Player.skin,Player.gemVariant,false);
            groupNotified=(bool[])State.Hidden.Clone();judgmentComponents.Reset();combo=0;
            var savedOnePass=levelSave.onePass??new GlitterOnePassSnapshot();onePassColors.Restore(savedOnePass,Levels[LevelIndex].CacheFingerprint,State.Board.Pixels.Select(p=>p.Count).ToArray(),State.GroupCount);if(gameplay)StoreOnePassColors();
#if UNITY_EDITOR
            ObserveJudgment("load",restore:savedOnePass);
#endif
            board.Initialize(State,completedStyle.Skin);board.Highlight=Player.highlight;board.ToolArmed=false;board.Preview=false;
            activeGemVariant=State.Complete&&gameplay?completedStyle.Variant:Player.gemVariant;
            Selected=board.Selected=-1;board.MarkDirty();
            homePage.SetActive(false);completionPage.SetActive(false);galleryPage.SetActive(false);gamePage.SetActive(true);
            ResetNavigation(gameplay);SetupToolTutorial(gameplay);
            bool firstLesson=gameplay&&!Player.tutorialDone&&LevelIndex==0&&State.Count==0;
            if(!ToolTutorialDefersColor&&!firstLesson){Selected=board.Selected=onePassColors.ActiveGroup>=0?onePassColors.ActiveGroup:State.NextGroup(-1);board.MarkDirty();}
            if(gameplay)TrackColorSelection(Selected,false);
            SetupPalette();progressView.SetProgress(State.Progress,false);displayedProgress=progressView.Displayed;
            RefreshChrome();LastInteraction=Time.unscaledTime;lastCheckpoint=Time.unscaledTime;
            floatingController.Initialize(levelSave,gameplay);floatingHintAmount.text="+"+Mathf.Max(1,Config.RDTipBoosteramountB);
            PrepareInitialToolTutorialView();
            SetupIdleHint(gameplay);
            if(gameplay&&!Player.tutorialDone&&LevelIndex==0&&State.Count>0){Player.tutorialDone=true;Player.Save();}
            if(gameplay&&!Player.tutorialDone&&LevelIndex==0)BeginTutorial();
            TryPresentHardIntro(gameplay);
            if(State.Complete&&gameplay){Completing=true;FinalizeCompletionRecord();ShowResults(false);}
        }
        void Update()
        {
            artworkCache?.Tick();
            GalleryPreviews?.Tick();
            levelPreparation.Tick();
            TickProgressStorage();
            if(Player==null||State==null)return;
            if(applicationPaused)return;
            float now=Time.unscaledTime;
            TickEconomy(Time.unscaledDeltaTime);
            TickPreferences(Time.unscaledDeltaTime);
            if(doubleTime>=0&&(now-doubleTime>=.3f||Modal||board.Moving||Completing))ClearDoubleTap();
            float wheel=Input.mouseScrollDelta.y;
            if(wheel!=0&&!GesturesBlocked){board.RequestWheelZoom(Mathf.Pow(1.2f,wheel));OnManualZoom();}
            if(gamePage.activeSelf&&!Completing&&!Modal){if(applicationFocused&&!State.Complete)levelSave.elapsed+=Time.unscaledDeltaTime;TickFlights(now);}
            else if(gamePage.activeSelf){TickFlights(now);}
            floatingController.Tick(Time.unscaledDeltaTime);
            if(now-lastCheckpoint>=10){SaveProgress();lastCheckpoint=now;}
            progressView.SetProgress(State.Progress,true,.12f);progressView.Tick(Time.unscaledDeltaTime);displayedProgress=progressView.Displayed;progressRibbons.Tick(Time.unscaledDeltaTime);
            judgmentFeedback.Tick();RefreshInventory();RefreshMilestones();UpdateToolPose();TickToolTutorial(Time.unscaledDeltaTime);TickHardIntro();TickNavigation();UpdateGuide();TickIdleHint(Time.unscaledDeltaTime);
            if(Input.GetKeyDown(KeyCode.Escape)&&!ToolIntroCaptureInput)SystemBack();
        }
        void RefreshChrome()
        {
            UpdateCoins();RefreshInventory();RefreshMilestones();
            settingsEntry.SetActive(tutorialPhase==0&&LevelIndex!=0);zoomButton.SetActive(true);skinButton.SetActive(!FirstTutorialShowing);cycleButton.SetActive(!FirstTutorialShowing);
            foreach(var button in toolButtons)button.gameObject.SetActive(!FirstTutorialShowing);
        }
        public void PlaySound(string file,float volume=1)
        {
            if(Player==null||!Player.sound)return;var clip=GlitterAssets.Audio(file);if(clip!=null)soundSource.PlayOneShot(clip,volume);
        }
        public void Click()=>PlaySound("assets/audio/sfx/ui_tap",.7f);
        void PlayShine()
        {
            completionSource.Stop();if(!Player.sound)return;
            completionSource.clip=GlitterAssets.Audio("assets/audio/sfx/completion_sweep");completionSource.volume=.7f;completionSource.Play();
        }
        public void ClearDoubleTap()=>doubleTime=-1;
        public void OnManualZoom(){if(!Player.zoomTutorialDone){Player.zoomTutorialDone=true;Player.Save();}LastInteraction=Time.unscaledTime;ClearDoubleTap();NavigationZoomStarted();ResetIdleHint();}
        public Vector2 PaletteSource(int group)
        {
            if(group>=0&&group<paletteItems.Length&&paletteItems[group].gameObject.activeInHierarchy)return paletteItems[group].SourceScreen;
            return RectTransformUtility.WorldToScreenPoint(null,paletteContent.TransformPoint(new Vector3(72,-62,0)));
        }
        void SetupPalette(bool preserveScroll=false)
        {
            int slot=0;
            for(int g=0;g<paletteItems.Length;g++)
            {
                bool active=g<State.Board.Pixels.Length&&!State.Hidden[g];paletteItems[g].gameObject.SetActive(active);
                if(active){paletteItems[g].Configure(this,g,State.Board.GroupColors[g]);paletteItems[g].SetSlot(slot++);}
            }
            paletteContent.sizeDelta=new Vector2(Mathf.Max(720,144+110*Mathf.Max(0,slot-1)),182);paletteMotion.ResetMotion(preserveScroll);if(!preserveScroll)paletteMotion.RefreshLayout();
        }
        void PlacePalette()
        {
            paletteMotion.RefreshLayout();
        }
        void EnsurePaletteVisible(int group)
        {
            paletteMotion.EnsureSelectedVisible();
        }
        public void SelectGroup(int group,bool manual)=>SelectGroupCore(group,manual,false,false);
        void SelectGroupCore(int group,bool manual,bool fromDoubleTap,bool preserveHint)
        {
            if(manual&&!fromDoubleTap){ReserveDoubleHandoff(true);if(ForcedDoubleGuide)return;}
            if(group<0||group>=State.Board.Pixels.Length||(State.Hidden[group]&&!paletteItems[group].Removing)||Modal||Completing)return;
            if(tutorialPhase>0&&(tutorialPhase!=1||group!=guideGroup))return;
            selectionGeneration++;ClearDoubleTap();if(!preserveHint)board.ClearHint();
            if(manual)
            {
                if(board.IsHintMove){hintGeneration++;board.CancelMove();}
                CancelTool();DismissFirstNext();pendingAutoGroup=-1;Click();
            }
            TrackColorSelection(group,manual);Selected=group;board.Selected=group;board.MarkDirty();EnsurePaletteVisible(group);
            NavigationSelection(manual,fromDoubleTap);
            if(tutorialPhase==1&&manual)BeginTutorialFocus(group);
        }
        public void Tap(Vector2 screen,bool allowDoubleTap=true)
        {
            LastInteraction=Time.unscaledTime;if(InputBlocked)return;
            ReserveDoubleHandoff(true);if(ForcedDoubleGuide){HandleForcedDoubleTap(screen,allowDoubleTap);return;}
            var p=board.ScreenCell(screen);int rawIndex=State.Board.Index(p.x,p.y);
            if(tutorialPhase>0){ClearDoubleTap();if(tutorialPhase!=3)return;}
            if(Armed.Length>0)
            {
                int resolved=ResolveToolTutorialTarget(Armed,screen,rawIndex);if(resolved!=rawIndex&&resolved>=0)screen=board.ScreenCenter(resolved);
                if(State.CanFill(resolved))StartTool(Armed,resolved,screen);return;
            }
            if(p.x< -1||p.y< -1||p.x>State.Board.Width||p.y>State.Board.Height){ClearDoubleTap();return;}
            p.x=Mathf.Clamp(p.x,0,State.Board.Width-1);p.y=Mathf.Clamp(p.y,0,State.Board.Height-1);
            int i=State.Board.Index(p.x,p.y);
            if(Selected>=0)
            {
                int target=i;
                if(!State.CanFill(target)||State.Board.Groups[target]!=Selected)target=GlitterRules.Nearest(State,p,Selected,board.Zoom);
                if(State.CanFill(target)&&State.Board.Groups[target]==Selected)
                {
                    Fill(GlitterRules.Connected(State,target),target,"",screen);ClearDoubleTap();return;
                }
            }
            if(tutorialPhase==3)return;
            i=rawIndex;if(!State.CanFill(i)||!allowDoubleTap){ClearDoubleTap();return;}
            float now=Time.unscaledTime;
            if(doubleTime>=0&&now-doubleTime<.3f&&(screen-doublePosition).magnitude<=32*CanvasScale&&State.Board.Groups[i]!=Selected)
            {int group=State.Board.Groups[i];SelectGroupCore(group,true,true,true);if(Selected==group)NavigationDoubleSelected();ClearDoubleTap();return;}
            doubleTime=now;doublePosition=screen;
        }
        void Fill(List<int> targets,int seed,string tool,Vector2 source)
        {
            if(targets.Count==0)return;ClearDoubleTap();NavigationFill();if(!firstNextPending)DismissFirstNext();int group=State.Board.Groups[seed];
            targets=targets.GroupBy(i=>State.Board.Groups[i]).SelectMany(g=>g).ToList();
            var groupOrder=targets.Select(i=>(int)State.Board.Groups[i]).Distinct().ToArray();var coloredBefore=groupOrder.ToDictionary(g=>g,g=>State.GroupCount[g]);
#if UNITY_EDITOR
            int[] beforeCounts=(int[])State.GroupCount.Clone();
#endif
            foreach(int i in targets){pendingFillSources[i]=source;State.Commit(i);}
            foreach(int committedGroup in targets.Select(i=>(int)State.Board.Groups[i]).Distinct())NavigationGroupCommitted(committedGroup);
            if(tool.Length==0)
            {
                judgmentComponents.RecordBlock(group,State.IsComplete(group));
                if(LevelIndex>=1&&judgmentComponents.UnassignedCompletedCount(group)>=6){combo++;judgmentComponents.SetCompletedTier(group,combo);}
            }
            foreach(int g in groupOrder)
            {
                if(State.GroupCount[g]<=coloredBefore[g])continue;
                onePassColors.BeginFill(g,coloredBefore[g],tool.Length==0||g==Selected);onePassColors.FinishFill(g,State.IsComplete(g));
            }
            StoreOnePassColors();
#if UNITY_EDITOR
            ObserveJudgment("fill",group,tool:tool,before:beforeCounts,groups:groupOrder);
#endif
            board.MarkDirty();if(tutorialPhase==3)CompleteFirstTutorial();QueueProgressSave();
            if(tool=="magic")
            {
                if(Player.autoSwitch&&State.IsComplete(group)&&Selected!=group)SelectGroup(group,false);
                Arrive(targets,false,source);return;
            }
            if(tool=="bomb")
            {
                if(Player.autoSwitch)
                {var complete=targets.Select(i=>(int)State.Board.Groups[i]).Where(State.IsComplete).ToList();if(complete.Count>0&&Selected!=complete.Max())SelectGroup(complete.Max(),false);}
                Vector2Int origin=State.Board.Cell(seed);
                GlitterBombOrder.Sort(targets,State.Board,origin);bombWaves.Add(new GlitterBombWave{origin=origin,cells=targets,started=Time.unscaledTime,source=source});
                return;
            }
            if(Player.skin=="yarn"||(Player.skin=="gem"&&Player.gemVariant=="multiline"))ScheduleThreads(GlitterRules.OrderPath(State.Board,targets,seed),group);
            else ScheduleFlights(targets,group);
        }
        void ScheduleFlights(List<int> targets,int group)
        {
            int n=Math.Min(targets.Count,2000);float interval=GlitterRules.GemInterval(n);int batch=Mathf.Clamp(Mathf.CeilToInt(n*interval/2.7f),1,n);
            float start=Time.unscaledTime;Vector2 source=PaletteSource(group);Color color=State.Board.GroupColors[group];
            float size=paletteItems[group].iconRoot.rect.width*Mathf.Abs(paletteItems[group].iconRoot.localScale.x);
            if(Player.skin=="shimmer")
            {
                shimmerFill.Schedule(targets,n,group,start,interval,batch,source,size,color);ScheduleTail(targets,n,start+((n-1)/batch)*interval+.3f,group);return;
            }
            for(int j=0;j<n;j++)Flights.Add(new GlitterFlight{cell=targets[j],group=group,sequence=nextFlightSequence++,launch=start+(j/batch)*interval,source=source,size=size,color=color});
            ScheduleTail(targets,n,start+((n-1)/batch)*interval+.3f,group);
        }
        void ScheduleThreads(List<int> targets,int group)
        {
            int n=Math.Min(targets.Count,2000);bool yarn=Player.skin=="yarn";float interval=yarn?GlitterRules.PathInterval(n,true):GlitterRules.GemInterval(n);
            int capacity=Mathf.FloorToInt(2.7f/Mathf.Max(interval,.001f)+.000001f)+1;
            int threadCount=Mathf.CeilToInt((float)n/capacity),chunk=Mathf.CeilToInt((float)n/threadCount);float now=Time.unscaledTime;
            var request=new GlitterThreadRequest{group=group,remaining=n,overflow=targets.Skip(n).ToList()};
            float sourceSize=paletteItems[group].iconRoot.rect.width*Mathf.Abs(paletteItems[group].iconRoot.localScale.x);
            for(int start=0;start<n;start+=chunk)
                Threads.Add(new GlitterThread{group=group,cells=targets.GetRange(start,Math.Min(chunk,n-start)),started=now,interval=interval,
                    startSize=sourceSize,arcSign=(nextGemLane++%2==0)?-1:1,head=PaletteSource(group),source=PaletteSource(group),lastOrigin=PaletteSource(group),request=request});
            UpdateYarnAudio();
        }
        void UpdateYarnAudio()
        {
            if(Player.skin!="yarn"||Threads.Count==0||!Player.sound){loopSource.Stop();return;}
            if(!loopSource.isPlaying){loopSource.clip=GlitterAssets.Audio("assets/skins/yarn/audio/yarn_thread_loop");loopSource.volume=.7f;loopSource.loop=false;loopSource.Play();}
        }
        void ScheduleTail(List<int> targets,int visible,float at,int group)
        {
            int remaining=targets.Count-visible;if(remaining<=0)return;
            int batches=Math.Min(24,Math.Max(remaining>1?2:1,Mathf.CeilToInt(remaining/256f))),size=Mathf.CeilToInt((float)remaining/batches);
            bool limited=Player.skin!="gem"||Player.gemVariant=="multiline";
            for(int i=visible;i<targets.Count;i++)Flights.Add(new GlitterFlight{cell=targets[i],group=group,sequence=nextFlightSequence++,launch=at+.016f+((i-visible)/size)*.016f-.3f,visible=false,tailLimited=limited,shine=i==visible,effect=Player.skin!="shimmer"});
        }
        void TickFlights(float now)
        {
            TickBombWaves(now);
            var arrived=new List<int>();Vector2 source=Vector2.zero;
            if(Player.skin=="shimmer")shimmerFill.Tick(now,arrived,ref source);
            Flights.Sort(GlitterRules.CompareFlights);
            var remainingFlights=new List<GlitterFlight>();var dueTail=new List<GlitterFlight>();
            foreach(var f in Flights)
            {
                if(now<f.launch+.3f){remainingFlights.Add(f);continue;}
                if(f.tailLimited){dueTail.Add(f);continue;}
                if(f.shine)PlayShine();
                if(State.Arrive(f.cell)){arrived.Add(f.cell);board.OnArrival(f.cell,f.effect);source=f.source;}
            }
            Flights.Clear();Flights.AddRange(remainingFlights);
            var finishedThreads=new List<GlitterThread>();
            for(int i=0;i<Threads.Count;i++)
            {
                var a=Threads[i];float elapsed=now-a.started;
                if(elapsed<.3f)a.head=Vector2.Lerp(a.source,board.ScreenCenter(a.cells[0]),GlitterRules.FlyEase(elapsed/.3f));
                else
                {
                    float local=elapsed-.3f;int count=Math.Min(a.cells.Count,Mathf.FloorToInt(local/a.interval)+1);
                    int added=count-a.arrived;
                    while(a.arrived<count){int cell=a.cells[a.arrived++];if(State.Arrive(cell)){arrived.Add(cell);board.OnArrival(cell);source=a.source;}}
                    if(a.request!=null)
                    {
                        a.request.remaining-=added;
                        if(a.request.remaining==0&&!a.request.tailScheduled){a.request.tailScheduled=true;ScheduleTail(a.request.overflow,0,now,a.request.group);}
                    }
                    if(count<a.cells.Count)a.head=Vector2.Lerp(board.ScreenCenter(a.cells[Math.Max(0,count-1)]),board.ScreenCenter(a.cells[count]),GlitterRules.FlyEase((local%a.interval)/a.interval));
                    else {a.head=board.ScreenCenter(a.cells[a.cells.Count-1]);if(a.retractAt<0)a.retractAt=now;if(now-a.retractAt>=.15f)finishedThreads.Add(a);}
                }
            }
            foreach(var thread in finishedThreads)
            {
                Threads.Remove(thread);
                if(Player.skin=="yarn"&&(thread.request.overflow.Count==0||State.IsComplete(thread.group)))PlaySound("assets/skins/yarn/audio/yarn_thread_end",.7f);
            }
            for(int i=0;i<dueTail.Count;i++)
            {
                var f=dueTail[i];if(i>=256){Flights.Add(f);continue;}
                if(f.shine)PlayShine();
                if(State.Arrive(f.cell)){arrived.Add(f.cell);board.OnArrival(f.cell,f.effect);source=f.source;}
            }
            UpdateYarnAudio();
            if(arrived.Count>0)AfterArrivals(arrived,source);
        }
        void Arrive(List<int> cells,bool effect,Vector2 source)
        {
            var arrived=new List<int>();foreach(int i in cells)if(State.Arrive(i)){arrived.Add(i);board.OnArrival(i,effect);}
            AfterArrivals(arrived,source);
        }
        void TickBombWaves(float now)
        {
            var arrived=new List<int>();Vector2 source=Vector2.zero;var remaining=new List<GlitterBombWave>();
            foreach(var wave in bombWaves)
            {
                float radius=GlitterBombWave.RadiusAt(now-wave.started);
                while(wave.head<wave.cells.Count)
                {
                    int cell=wave.cells[wave.head];if((State.Board.Cell(cell)-wave.origin).sqrMagnitude>radius*radius+.0001f)break;wave.head++;
                    if(State.Arrive(cell)){arrived.Add(cell);board.OnArrival(cell,false);source=wave.source;}
                }
                if(wave.head<wave.cells.Count)remaining.Add(wave);
            }
            bombWaves.Clear();bombWaves.AddRange(remaining);AfterArrivals(arrived,source,false);
        }
        void AfterArrivals(List<int> arrived,Vector2 source,bool playArrivalAudio=true)
        {
            if(arrived.Count==0)return;float now=Time.unscaledTime;
            board.NotifyArrivals(arrived);
            floatingController.RefreshProgress();
#if UNITY_EDITOR
            FillArrivalObserved?.Invoke(arrived.ToArray());
#endif
            if(playArrivalAudio&&now-lastPlaced>=.04f){if(Player.skin!="yarn")PlaySound("assets/audio/sfx/gem_land",.7f);lastPlaced=now;}
            ProgressArrived(arrived);
            foreach(int g in arrived.Select(i=>(int)State.Board.Groups[i]).Distinct())
                if(!groupNotified[g]&&State.IsComplete(g)&&State.VisibleCount[g]>=State.Board.Pixels[g].Count)OnGroupCompleted(g);
            if(State.Complete&&State.Visible>=State.Board.Total&&!Completing){Completing=true;StartCoroutine(CompleteLevel(generation));}
        }
        void OnGroupCompleted(int group)
        {
            groupNotified[group]=true;State.Hidden[group]=true;paletteItems[group].BeginRemoval();
            if(Player.autoSwitch&&Selected==group)StartCoroutine(AutoSelect(group,selectionGeneration,generation));
            else if(Selected==group){Selected=board.Selected=-1;board.MarkDirty();}
            int completedBlocks=judgmentComponents.TakeCompletedCount(group),completedTier=judgmentComponents.TakeCompletedTier(group);
#if UNITY_EDITOR
            ObserveJudgment("arrive",group,count:completedBlocks,tier:completedTier);
#endif
            bool judged=LevelIndex>=1&&completedBlocks>=6&&completedTier>0;
            float wait=judged?judgmentFeedback.Play(completedTier):0;
            if(judged)PlaySound("assets/audio/sfx/judgment/fb_v0"+Mathf.Min(completedTier,6),.7f);
            if(wait<=0&&Player.skin=="gem")StartGroupFeedback(group);
            else {feedbacks++;StartCoroutine(GroupFeedbackSequence(group,wait,generation,feedbackGeneration));}
            StartCoroutine(RemovePaletteLater(generation));
        }
        float StartGroupFeedback(int group)
        {
            float duration=board.GroupComplete(group);
            if(Player.skin!="shimmer")PlaySound(Player.skin=="yarn"?"assets/skins/yarn/audio/yarn_group_complete":"assets/audio/sfx/color_complete",1.05f);
            return duration;
        }
        IEnumerator GroupFeedbackSequence(int group,float wait,int token,int feedbackToken)
        {
            float until=JudgmentClock+wait;while(JudgmentClock<until)yield return null;
            if(token!=generation||feedbackToken!=feedbackGeneration)yield break;
            string skin=Player.skin;float duration=StartGroupFeedback(group),at=Time.unscaledTime;int groupVersion=board.GroupFeedbackVersion;
            while(skin=="shimmer"?board.GroupFeedbackPending(group):Time.unscaledTime-at<duration&&(skin!="yarn"||board.GroupFeedbackVersion==groupVersion))
            {if(token!=generation||feedbackToken!=feedbackGeneration)yield break;yield return null;}
            if(token==generation&&feedbackToken==feedbackGeneration)feedbacks=Math.Max(0,feedbacks-1);
        }
        IEnumerator RemovePaletteLater(int token){yield return new WaitForSecondsRealtime(.3f);if(token==generation)PlacePalette();}
        IEnumerator AutoSelect(int from,int selectionToken,int token)
        {
            pendingAutoGroup=from;float at=Time.unscaledTime+.3f;while(Time.unscaledTime<at)yield return null;if(pendingAutoGroup==from)pendingAutoGroup=-1;
            if(token!=generation||selectionToken!=selectionGeneration||Selected!=from||!Player.autoSwitch||Completing)yield break;
            int next=State.NextGroup(from);if(next>=0){TrackColorSelection(next,false);Selected=board.Selected=next;board.ClearHint();board.MarkDirty();EnsurePaletteVisible(next);NavigationSelection(false,false);OnTutorialAutoColor();}
        }
        void TrackColorSelection(int group,bool manual)
        {
            if(onePassColors.SelectColor(group,manual)){if(manual)combo=0;StoreOnePassColors();Player.Save();}
            judgmentComponents.SelectColor(group);
#if UNITY_EDITOR
            ObserveJudgment("select",group,manual:manual);
#endif
        }
        void StoreOnePassColors()
        {levelSave.onePass=onePassColors.Snapshot(Levels[LevelIndex].CacheFingerprint);levelSave.onePassColors=onePassColors.CompletedCount;levelSave.maxCombo=onePassColors.MaxCombo;}
        public Vector2 DesignPoint(Vector2 screen)
        {
            var rt=(RectTransform)canvas.transform;RectTransformUtility.ScreenPointToLocalPointInRectangle(rt,screen,null,out var p);
            return new Vector2(p.x+rt.rect.width*.5f,rt.rect.height*.5f-p.y);
        }
        public void SaveProgress()
            =>SaveProgressNow();
        void OnApplicationPause(bool paused)
        {
            if(paused!=applicationPaused){if(paused)judgmentPausedAt=Time.realtimeSinceStartup;else judgmentPausedSeconds+=Time.realtimeSinceStartup-judgmentPausedAt;}
            applicationPaused=paused;board.SurfacePaused=paused;if(Player!=null){PauseHardIntro(paused);judgmentFeedback.Pause(paused);NavigationFocusChanged(!paused&&applicationFocused);ToolTutorialFocusChanged(!paused&&applicationFocused);IdleHintApplicationChanged(!paused&&applicationFocused);}if(!paused||Player==null)return;
            ClearProgressFlights();FinishReceipt(false);CancelTool();StopToolPresentation();effects.ClearToolImpacts();ClearDoubleTap();hintGeneration++;board.ClearHint();if(board.IsHintMove)board.CancelMove();InterruptTutorialFocus();SaveProgress();
        }
        void OnApplicationFocus(bool focused)
        {
            applicationFocused=focused;if(Player!=null){NavigationFocusChanged(focused&&!applicationPaused);ToolTutorialFocusChanged(focused&&!applicationPaused);IdleHintApplicationChanged(focused&&!applicationPaused);}if(focused||Player==null)return;
            ClearDoubleTap();hintGeneration++;board.ClearHint();if(board.IsHintMove)board.CancelMove();InterruptTutorialFocus();SaveProgress();
        }
        void OnApplicationQuit(){FinishReceipt(false);floatingController.LeaveLevel();CancelTool();SaveProgress();artworkCache?.Finish();levelPreparation.Finish();}
    }
}
