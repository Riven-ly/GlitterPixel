using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

namespace GlitterPixel
{
    /// <summary>Owns gameplay presentation and its prefab-local controls. Rules and persistence belong to Session.</summary>
    public sealed partial class GlitterGameplayPanel : GlitterUIPanel
    {
        [Header("Prefab-local gameplay references")]
        public Transform root;
        public GlitterBoardView board;
        public GlitterBoardInput boardInput;
        public GlitterShimmerFill shimmerFill;
        public GameObject settingsEntry,zoomButton,skinButton,cycleButton;
        [NonSerialized] public GameObject guidePanel;
        public RectTransform galleryEntry;
        public Button galleryButton;
        [SerializeField] Sprite resetZoomSprite;
        public Text levelLabel,galleryLabel;
        public Text progressLabel;
        public Image progressFill;
        public Image[] milestoneImages;
        public ScrollRect paletteScroll;
        public GlitterPaletteScroll paletteMotion;
        public RectTransform paletteContent;
        public GlitterPaletteItem[] paletteItems;
        public Func<bool> ColorRewardFlightRunning;
        public Button[] toolButtons;
        public Image[] toolIcons,toolLocks,toolBadges;
        public Text[] toolCounts,toolLockLabels;
        [SerializeField] Sprite toolPlusBadgeSprite, toolCountBadgeSprite;
        public Image toolEffectIcon;
        public Sprite magicToolEffectSprite;
        public GlitterEffectsGraphic effects;
        [NonSerialized] public GlitterJudgmentFeedback judgmentFeedback;
        public ShaderVariantCollection gameplayShaders;
        public GlitterFlightGraphic[] flightGraphics;
        public GlitterGuideInput guideInput;
        [NonSerialized] public GlitterGuideCaptureFilter guideCapture;
        [SerializeField] bool styleSelectionEnabled;

        public event Action SettingsRequested,SkinRequested,SkinCycleRequested,GalleryRequested,ClaimFloatingHintRequested,CompletionStarted;
        public event Action<string> PurchaseRequested;
        public event Action<string> ToastRequested;
        public event Action<GlitterCompletionData> CompletionReady;
        public event Action<Vector2> FireworksRequested;
        public event Action FireworksCancellationRequested;
        public event Action<string,float> SoundRequested;
        public event Action PresentationLayoutChanged;
        IGlitterGameplaySession session;
        IGlitterAudioFeedback audioFeedback;
        Button settingsClick,zoomClick,skinClick,cycleClick,hintClick,bombClick,magicClick;
        Image zoomButtonImage;
        Sprite zoomInSprite;
        RectTransform headerPlate;
        float headerPlateTopOffset;
        IGlitterTutorialProgress Tutorials=>session.Tutorials;
        public GlitterState State=>session?.State;
        public GlitterConfig Config=>session?.Config;
        public int LevelIndex=>session?.LevelIndex??0;
        public int Selected {get;private set;}=-1;
        public string Armed {get;private set;}="";
        public bool Completing {get;private set;}
        public float LastInteraction;
        public Rect ViewportScreenBounds=>board!=null?ScreenRect(board.viewport):default;
        public bool Modal=>GlitterUIPanel.AnyBlockingOverlay;
        public bool CanOpenSettings=>!levelStartGuidesHeld&&session!=null&&isActiveAndEnabled&&LevelIndex!=0&&tutorialPhase==0&&!ToolIntroCaptureInput&&!Completing&&!Modal&&!skinSwitching;
        public bool CanOpenGallery=>!levelStartGuidesHeld&&session!=null&&State!=null&&isActiveAndEnabled&&applicationFocused&&!applicationPaused&&!Modal&&!Completing&&!FirstTutorialShowing&&!ForcedDoubleGuide&&!ToolIntroCaptureInput&&!skinSwitching&&!hardIntroActive;
        public bool StyleSelectionEnabled=>styleSelectionEnabled;
        public string SkinUnavailableReason=>!styleSelectionEnabled?"Style selection is unavailable.":skinSwitching?"Finishing the switch…":Completing?"Skin changes are unavailable during completion.":FirstTutorialShowing?"Finish the tutorial first.":"";
        public bool ToolTutorialActive=>toolIntroVisible;
        public bool InputBlocked=>levelStartGuidesHeld||applicationPaused||skinSwitching||State==null||!isActiveAndEnabled||Completing||Modal||board.Moving||presenting;
        public bool GesturesBlocked=>InputBlocked||tutorialPhase>0||ForcedDoubleGuide||ToolIntroCaptureInput;
        public bool LevelStartGuidesHeld=>levelStartGuidesHeld;
        public readonly List<GlitterFlight> Flights=new List<GlitterFlight>();
        public readonly List<GlitterThread> Threads=new List<GlitterThread>();
        readonly List<GlitterBombWave> bombWaves=new List<GlitterBombWave>();
        int generation,selectionGeneration,toolGeneration,feedbackGeneration,feedbacks,tutorialPhase,guideTarget=-1,guideGroup;
        long nextFlightSequence,nextRequestId;
        int nextGemLane;
        bool presenting,applicationPaused,applicationFocused=true,skinSwitching,silentPresentation,connected;
        bool levelStartGuidesHeld,levelStartGuidesPending;
        int levelStartGuidesGeneration;
        bool hadSavedAttempt=>session.WasSavedAttempt;
        string presentingId="";
        int toolCell=-1;
        float toolStarted,doubleTime=-1,lastPlaced=-100,lastCheckpoint,displayedProgress;
        const float DoubleTapInterval=1f;
        bool DoubleTapPressPending=>doubleTime>=0&&boardInput.PointerActive&&boardInput.PointerDownTime>=doubleTime&&boardInput.PointerDownTime-doubleTime<DoubleTapInterval;
        Vector2 doublePosition,toolSourceScreen;
        public string PresentingTool=>presentingId;
        public float ToolAge=>presentingId.Length==0?-1:Time.unscaledTime-toolStarted;
        public int ToolCell=>toolCell;
        float judgmentPausedAt,judgmentPausedSeconds;
        float JudgmentClock=>(applicationPaused?judgmentPausedAt:Time.realtimeSinceStartup)-judgmentPausedSeconds;
        int scaleFrame=-1,scaleWidth,scaleHeight;
        Vector2 scaleSize;
        float cachedScale=1;
        public float CanvasScale
        {
            get
            {
                var rect=(RectTransform)transform;
                if(scaleFrame!=Time.frameCount||scaleWidth!=Screen.width||scaleHeight!=Screen.height||scaleSize!=rect.rect.size)
                {scaleFrame=Time.frameCount;scaleWidth=Screen.width;scaleHeight=Screen.height;scaleSize=rect.rect.size;cachedScale=GlitterUICoordinates.PixelsPerUnit(rect);}
                return cachedScale;
            }
        }

        void Awake()
        {
            settingsClick=settingsEntry.GetComponent<Button>();zoomClick=zoomButton.GetComponent<Button>();
            skinClick=skinButton.GetComponent<Button>();cycleClick=cycleButton.GetComponent<Button>();
            hintClick=toolButtons[0];bombClick=toolButtons[1];magicClick=toolButtons[2];
            settingsClick.onClick.AddListener(OpenSettings);
            zoomClick.onClick.AddListener(ToggleZoom);
            zoomButtonImage = zoomClick.targetGraphic as Image;
            if(zoomButtonImage && resetZoomSprite)
            {
                zoomInSprite = zoomButtonImage.sprite;
                board.ZoomButtonStateChanged += RefreshZoomButtonIcon;
                RefreshZoomButtonIcon(board.ShouldResetZoom);
            }
            skinClick.onClick.AddListener(OpenSkins);cycleClick.onClick.AddListener(CycleSkin);
            if(galleryButton)galleryButton.onClick.AddListener(OpenGallery);
            hintClick.onClick.AddListener(Hint);bombClick.onClick.AddListener(Bomb);magicClick.onClick.AddListener(Magic);

            RectTransform rect = root.GetComponent<RectTransform>();
            float topBlockHeight = Screen.height - Screen.safeArea.yMax;
            rect.offsetMax = new Vector2(0, topBlockHeight > 0f ? 50f - topBlockHeight : 0f);

            headerPlate = root.Find("HeaderPlate") as RectTransform;
            if (headerPlate) headerPlateTopOffset = headerPlate.offsetMax.y;
            StretchHeaderForNotch();
        }
        void StretchHeaderForNotch()
        {
            if (!headerPlate) return;

            float top = headerPlateTopOffset;
            var parent = (RectTransform)root;
            if (Screen.safeArea.yMax < Screen.height &&
                GlitterUICoordinates.ScreenPointToLocalPointInRectangle(
                    parent, new Vector2(Screen.width * .5f, Screen.height), out var screenTop))
            {
                float anchorTop = Mathf.Lerp(parent.rect.yMin, parent.rect.yMax, headerPlate.anchorMax.y);
                top = Mathf.Max(top, screenTop.y - anchorTop);
            }

            Vector2 offsetMax = headerPlate.offsetMax;
            if (Mathf.Approximately(offsetMax.y, top)) return;
            offsetMax.y = top;
            headerPlate.offsetMax = offsetMax;
        }
        void RefreshZoomButtonIcon(bool shouldReset)
        {
            zoomButtonImage.sprite = shouldReset ? resetZoomSprite : zoomInSprite;
        }

        void DisconnectButtons()
        {
            if(settingsClick)settingsClick.onClick.RemoveListener(OpenSettings);
            if(zoomClick)zoomClick.onClick.RemoveListener(ToggleZoom);
            if(board)board.ZoomButtonStateChanged -= RefreshZoomButtonIcon;
            if(skinClick)skinClick.onClick.RemoveListener(OpenSkins);
            if(cycleClick)cycleClick.onClick.RemoveListener(CycleSkin);
            if(galleryButton)galleryButton.onClick.RemoveListener(OpenGallery);
            if(hintClick)hintClick.onClick.RemoveListener(Hint);
            if(bombClick)bombClick.onClick.RemoveListener(Bomb);
            if(magicClick)magicClick.onClick.RemoveListener(Magic);
        }

        public override void Refresh(object data)
        {
            base.Refresh(data);
            StretchHeaderForNotch();
            var page=data as GlitterGameplayPageData;
            var incoming=page?.Session;
            if(incoming==null)throw new ArgumentException("Gameplay requires a business session.",nameof(data));
            ConnectGuidePanels();
            levelStartGuidesHeld=page.DeferStartGuides&&!page.Resume;levelStartGuidesPending=false;
            if(session!=null)
            {
                CancelTool();CancelHint();silentPresentation=true;
                try{session.SettlePending();}finally{silentPresentation=false;}
            }
            DisconnectSession();session=incoming;audioFeedback=page.Audio;ConnectLocal();ConnectSession();PresentLevel(page.Resume);
        }
        void ConnectLocal()
        {
            if(connected)return;connected=true;
            boardInput.Tapped+=Tap;boardInput.Interacted+=OnInteraction;boardInput.ManualZoomed+=OnManualZoom;boardInput.TapSequenceResetRequested+=ClearDoubleTap;
            paletteMotion.GroupSelected+=OnPaletteSelected;
            progressView.MilestoneReached+=OnProgressMilestone;
            progressRibbons.MilestoneArrived+=progressView.CompleteFlight;progressRibbons.ClearedForLayout+=ClearProgressFlights;progressRibbons.SoundRequested+=PlaySound;
            board.ShimmerGroupStarted+=OnShimmerGroupStarted;
            if(guideInput!=null){guideInput.InputTick+=ReadGuideInput;guideInput.KeyboardInput+=IdleKeyboardInput;}
            if(guideCapture!=null)guideCapture.Filter=GuideBlocksPoint;
            if(gameplayShaders!=null)gameplayShaders.WarmUp();
        }
        void ConnectSession()
        {
            session.FillCommitted+=OnFillCommitted;session.FillArrived+=OnFillArrived;session.ColorCompleted+=OnColorCompleted;
            session.SelectionChanged+=OnSelectionChanged;session.LevelLoaded+=PresentLevel;session.BoardFilled+=OnBoardFilled;
            session.InventoryChanged+=RefreshInventory;session.PreferencesChanged+=OnPreferencesChanged;
        }
        void DisconnectSession()
        {
            if(session==null)return;
            session.FillCommitted-=OnFillCommitted;session.FillArrived-=OnFillArrived;session.ColorCompleted-=OnColorCompleted;
            session.SelectionChanged-=OnSelectionChanged;session.LevelLoaded-=PresentLevel;session.BoardFilled-=OnBoardFilled;
            session.InventoryChanged-=RefreshInventory;session.PreferencesChanged-=OnPreferencesChanged;
        }
        void PresentLevel()=>PresentLevel(false);
        void PresentLevel(bool resume)
        {
            if(resume)levelStartGuidesHeld=false;levelStartGuidesPending=false;
            toolAccessLevel=Math.Max(session.UnlockedLevel,LevelIndex+1);
            var language=LanguageManager.Instance;
            if(levelLabel)
            {
                string levelCaption=language?language.GetText("Level"):"Level";
                levelLabel.text=$"{levelCaption} {LevelIndex+1}";
            }
            if(galleryLabel)galleryLabel.text=language?language.GetText("Gallery"):"Gallery";
            generation++;toolGeneration++;selectionGeneration++;feedbackGeneration++;StopAllCoroutines();feedbacks=0;
            ClearVisualFlights();ClearProgressFlights();pendingFillSources.Clear();operationByCell.Clear();requestSources.Clear();
            Completing=presenting=false;presentingId=Armed="";toolToken=hintToken=0;toolEffectIcon.gameObject.SetActive(false);
            board.enabled=true;board.Initialize(State,session.Skin);board.Highlight=session.Highlight;board.ToolArmed=board.Preview=false;
            navigationInput=boardInput;ResetFirstTutorial();ClearToolTutorial();CloseHardIntro();judgmentFeedback.Stop();ResetCompletionPresentation();
            Selected=board.Selected=-1;board.MarkDirty();ResetNavigation(true);SetupToolTutorial(true);
            bool firstLesson=!Tutorials.Read(GlitterTutorialFlag.TutorialDone)&&LevelIndex==0&&State.Count==0;
            if(!ToolTutorialDefersColor&&!firstLesson)
            {
                int selected=session.Selected;
                if(selected>=0&&State.Hidden[selected])selected=session.AutoSwitch?State.NextGroup(selected):-1;
                else if(selected<0&&!resume)selected=State.NextGroup(-1);
                session.SelectGroup(selected,false);
            }
            else session.SelectGroup(-1,false);
            Selected=board.Selected=session.Selected;
            SetupPalette();progressView.SetProgress(State.Progress,false);displayedProgress=progressView.Displayed;
            receiptPending=receiptPresentation=false;receiptTool="";
            RefreshChrome();LastInteraction=lastCheckpoint=Time.unscaledTime;
            if(levelStartGuidesHeld)
            {
                levelStartGuidesPending=true;levelStartGuidesGeneration=generation;SetupIdleHint(false);
                SetLocalActive(guidePanel,false);referenceGuide.SetVisualVisible(false);SetGuideCapture(false);
            }
            else StartLevelGuides(resume);
            ApplyLevelStartInputGate();UpdateVisualFrames();
            if(State.Complete&&State.Visible>=State.Board.Total){Completing=true;CompletionReady?.Invoke(session.FinalizeCompletion());}
        }
        public void HoldLevelStartGuides()
        {
            levelStartGuidesHeld=true;ApplyLevelStartInputGate();
            if(boardInput!=null)boardInput.CancelForStyle();
            if(paletteMotion!=null)paletteMotion.ResetMotion(true);
            if(!connected||session==null)return;
            ClearDoubleTap();ResetForcedPointer();ResetToolGuideInput();SetGuideCapture(false);
            HideNavigationForBlock();SetToolTutorialVisible(false);SetLocalActive(guidePanel,false);
            referenceGuide.SetVisualVisible(false);ResetIdleHint();CloseHardIntro();
        }
        public void ReleaseLevelStartGuides()
        {
            if(!levelStartGuidesHeld)return;
            levelStartGuidesHeld=false;
            bool start=levelStartGuidesPending&&levelStartGuidesGeneration==generation;
            levelStartGuidesPending=false;
            if(start&&session!=null&&State!=null&&isActiveAndEnabled&&!Completing&&!State.Complete)
            {
                ResetNavigation(true);LastInteraction=Time.unscaledTime;StartLevelGuides(false);
            }
            ApplyLevelStartInputGate();
            if(session!=null&&State!=null&&isActiveAndEnabled)UpdateGuide();
        }
        void StartLevelGuides(bool resume)
        {
            PrepareInitialToolTutorialView();SetupIdleHint(true);
            if(!Tutorials.Read(GlitterTutorialFlag.TutorialDone)&&LevelIndex==0&&State.Count>0){Tutorials.Mark(GlitterTutorialFlag.TutorialDone);session.Save();}
            if(!Tutorials.Read(GlitterTutorialFlag.TutorialDone)&&LevelIndex==0)BeginTutorial();
            TryPresentHardIntro(!resume);
        }
        void ApplyLevelStartInputGate()
        {
            if(boardInput!=null){boardInput.InputBlocked=InputBlocked;boardInput.GesturesBlocked=GesturesBlocked;}
            if(paletteMotion!=null)paletteMotion.Blocked=session==null||State==null||levelStartGuidesHeld||Modal||Completing||TutorialCapturesPointer;
        }
        void Update()
        {
            if(session==null||State==null||applicationPaused)return;
            float now=Time.unscaledTime;
            boardInput.InputBlocked=InputBlocked;boardInput.GesturesBlocked=GesturesBlocked;
            paletteMotion.Blocked=levelStartGuidesHeld||Modal||Completing||TutorialCapturesPointer;
            if(guideInput==null)ReadGuideInput();
            if(doubleTime>=0&&(GlitterTouchInput.UnscaledTime-doubleTime>=DoubleTapInterval&&!DoubleTapPressPending||Modal||board.Moving||Completing))ClearDoubleTap();
            float wheel=Input.mouseScrollDelta.y;if(wheel!=0&&!GesturesBlocked){board.RequestWheelZoom(Mathf.Pow(1.2f,wheel));OnManualZoom();}
            TickFlights(now);
            if(now-lastCheckpoint>=10){session.Save();lastCheckpoint=now;}
            progressView.Tick(Time.unscaledDeltaTime);displayedProgress=progressView.Displayed;progressRibbons.Tick(Time.unscaledDeltaTime);
            judgmentFeedback.Tick();UpdateToolPose();TickToolTutorial(Time.unscaledDeltaTime);TickHardIntro();TickNavigation();UpdateGuide();TickIdleHint(Time.unscaledDeltaTime);
        }
        void LateUpdate(){if(session!=null&&State!=null)UpdateVisualFrames();}
        void OnRectTransformDimensionsChange()
        {
            StretchHeaderForNotch();
            if(session==null||State==null)return;
            progressView.Render();PresentationLayoutChanged?.Invoke();
        }
        void ReadGuideInput(){if(levelStartGuidesHeld||session==null||State==null)return;TrackIdleHintInput();CaptureGuideInput();}
        void OnInteraction(){LastInteraction=Time.unscaledTime;ResetIdleHint();}
        void OnPaletteSelected(int group)=>SelectGroup(group,true);
        void OnShimmerGroupStarted()=>PlaySound("assets/audio/sfx/color_complete",1.05f);
        void RefreshChrome()
        {
            RefreshInventory();progressView.Render();settingsEntry.SetActive(tutorialPhase==0&&LevelIndex!=0);zoomButton.SetActive(true);
            skinButton.SetActive(styleSelectionEnabled&&!FirstTutorialShowing);cycleButton.SetActive(styleSelectionEnabled&&!FirstTutorialShowing);foreach(var button in toolButtons)button.gameObject.SetActive(!FirstTutorialShowing);
            if(galleryEntry)galleryEntry.gameObject.SetActive(!FirstTutorialShowing);
        }
        public void PlaySound(string file,float volume=1){if(session!=null&&session.Sound){if(SoundRequested!=null)SoundRequested.Invoke(file,volume);else audioFeedback?.Play(file,volume);}}
        public void Click()=>PlaySound("assets/audio/sfx/ui_tap",.7f);
        static void SetLocalActive(GameObject view,bool visible)=>GlitterGameplayGuidePanel.SetVisible(view,visible);
        void PlayShine(){audioFeedback?.StopCompletion();if(session.Sound)audioFeedback?.PlayCompletion("assets/audio/sfx/completion_sweep",.7f);}
        public void ClearDoubleTap()=>doubleTime=-1;
        public void OnManualZoom(){if(!Tutorials.Read(GlitterTutorialFlag.ZoomTutorialDone)){Tutorials.Mark(GlitterTutorialFlag.ZoomTutorialDone);session.Save();}LastInteraction=Time.unscaledTime;ClearDoubleTap();NavigationZoomStarted();ResetIdleHint();}
        public Vector2 PaletteSource(int group)
        {if(group>=0&&group<paletteItems.Length&&paletteItems[group].gameObject.activeInHierarchy)return paletteItems[group].SourceScreen;return GlitterUICoordinates.WorldToScreenPoint(paletteContent,paletteContent.TransformPoint(new Vector3(108,-93,0)));}
        void SetupPalette(bool preserveScroll=false)
        {
            int slot=0;
            for(int g=0;g<paletteItems.Length;g++)
            {bool active=g<State.Board.Pixels.Length&&!State.Hidden[g];if(active){paletteItems[g].Configure(g,State.Board.GroupColors[g],session.Skin,Selected==g);paletteItems[g].SetSlot(slot++);}else paletteItems[g].ResetHidden();}
            paletteMotion.items=paletteItems;UpdatePaletteState();paletteContent.sizeDelta=new Vector2(Mathf.Max(1080,216+165*Mathf.Max(0,slot-1)),273);paletteMotion.ResetMotion(preserveScroll);if(!preserveScroll)paletteMotion.RefreshLayout();
        }
        void UpdatePaletteState()
        {
            paletteMotion.Selected=Selected;
            for(int g=0;g<Math.Min(paletteItems.Length,State.Board.Pixels.Length);g++)paletteItems[g].SetState(State.Board.Pixels[g].Count,State.Board.Pixels[g].Count-State.VisibleCount[g],Selected==g,session.Skin,State.Hidden[g]);
            paletteMotion.RefreshLayout();
        }
        void PlacePalette()=>paletteMotion.RefreshLayout();
        void EnsurePaletteVisible(int group)=>paletteMotion.EnsureSelectedVisible();
        void OnSelectionChanged(int group){Selected=board.Selected=group;board.MarkDirty();UpdatePaletteState();EnsurePaletteVisible(group);}
        public Vector2 DesignPoint(Vector2 screen)
        {var rt=(RectTransform)transform;GlitterUICoordinates.ScreenPointToLocalPointInRectangle(rt,screen,out var p);return new Vector2(p.x-rt.rect.xMin,rt.rect.yMax-p.y);}
        public GlitterScreenTarget GetToolTarget(string id)
        {int i=Array.IndexOf(toolIds,id);if(i<0)return default;var r=ScreenRect(toolButtons[i].transform);return new GlitterScreenTarget(r.center,r.size);}
        public void OpenSettings(){if(!CanOpenSettings)return;CancelTool();HideNavigationForBlock();ResetIdleHint();SettingsRequested?.Invoke();}
        public void OpenGallery(){if(!CanOpenGallery)return;CancelTool();CancelHint();ClearDoubleTap();HideNavigationForBlock();ResetIdleHint();session.Save();GalleryRequested?.Invoke();}
        public void OpenSkins(){if(levelStartGuidesHeld||!styleSelectionEnabled||Modal||Completing||FirstTutorialShowing||skinSwitching)return;Click();CancelTool();NavigationStyleEntryPressed();HideNavigationForBlock();ResetIdleHint();SkinRequested?.Invoke();}
        public void CycleSkin(){if(levelStartGuidesHeld||!styleSelectionEnabled||Modal||Completing||FirstTutorialShowing||skinSwitching)return;Click();NavigationStyleEntryPressed();SkinCycleRequested?.Invoke();}
        public void SystemBack(){if(!Modal)OpenSettings();}
        public void ClaimFloatingHint()=>ClaimFloatingHintRequested?.Invoke();
        public void Toast(string message)=>ToastRequested?.Invoke(message);
        public void PrepareForStyleChange()
        {
            if(session==null)return;skinSwitching=silentPresentation=true;feedbackGeneration++;feedbacks=0;
            CancelTool();StopToolPresentation();hintGeneration++;CancelHint();boardInput.CancelForStyle();board.ClearHint();if(board.IsHintMove)board.CancelMove();
            judgmentFeedback.Stop();effects.ClearToolImpacts();ClearVisualFlights();ClearProgressFlights();session.SettlePending();pendingFillSources.Clear();
            board.MarkDirty();UpdatePaletteState();progressView.SetProgress(State.Progress,false);
            if(Selected>=0&&State.Hidden[Selected])
            {
                if(session.AutoSwitch&&!State.Complete)StartCoroutine(AutoSelect(Selected,selectionGeneration,generation));
                else session.SelectGroup(-1,false);
            }
        }
        void OnPreferencesChanged()
        {
            if(session==null)return;
            if(board.Skin!=session.Skin||visualVariant!=session.GemVariant)
            {
                if(!skinSwitching)PrepareForStyleChange();board.ChangeSkin(session.Skin);SetupPalette(true);board.Selected=Selected;
            }
            board.Highlight=session.Highlight;board.MarkDirty();skinSwitching=silentPresentation=false;UpdateVisualFrames();
            if(State.Complete&&State.Visible>=State.Board.Total&&!Completing)OnBoardFilled();
        }
        protected override void OnDisable()
        {
            try
            {
                if(session!=null){generation++;CancelTool();ClearToolTutorial();CancelHint();ClearDoubleTap();silentPresentation=true;session.SettlePending();session.Save();}
            }
            finally
            {
                silentPresentation=false;DisconnectSession();session=null;levelStartGuidesHeld=levelStartGuidesPending=false;receiptPending=receiptPresentation=false;receiptTool="";
                try{StopAllCoroutines();if(connected){ClearVisualFlights();ClearProgressFlights();}HideGuidePanels();}
                finally{base.OnDisable();}
            }
        }
        protected override void OnDestroy(){DisconnectButtons();DisconnectSession();HideGuidePanels();base.OnDestroy();}
        void OnApplicationPause(bool paused)
        {
            if(paused!=applicationPaused){if(paused)judgmentPausedAt=Time.realtimeSinceStartup;else judgmentPausedSeconds+=Time.realtimeSinceStartup-judgmentPausedAt;}
            applicationPaused=paused;if(board!=null)board.SurfacePaused=paused;if(session==null)return;
            PauseHardIntro(paused);judgmentFeedback.Pause(paused);NavigationFocusChanged(!paused&&applicationFocused);ToolTutorialFocusChanged(!paused&&applicationFocused);IdleHintApplicationChanged(!paused&&applicationFocused);
            if(paused){ClearProgressFlights();CancelTool();StopToolPresentation();effects.ClearToolImpacts();ClearDoubleTap();hintGeneration++;CancelHint();board.ClearHint();if(board.IsHintMove)board.CancelMove();InterruptTutorialFocus();session.Save();}
        }
        void OnApplicationFocus(bool focused)
        {applicationFocused=focused;if(session==null)return;NavigationFocusChanged(focused&&!applicationPaused);ToolTutorialFocusChanged(focused&&!applicationPaused);IdleHintApplicationChanged(focused&&!applicationPaused);if(!focused){ClearDoubleTap();hintGeneration++;CancelHint();board.ClearHint();if(board.IsHintMove)board.CancelMove();InterruptTutorialFocus();session.Save();}}
    }
}
