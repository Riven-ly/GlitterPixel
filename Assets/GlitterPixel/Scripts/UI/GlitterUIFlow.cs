using System;
using System.Collections;
using System.Collections.Generic;
using System.Threading;
using GlitterPixel.Withdrawal;
using UnityEngine;

namespace GlitterPixel
{
    /// <summary>Routes UI intentions to business use cases. Pages own their controls; the session owns no view.</summary>
    [DisallowMultipleComponent]
    public sealed class GlitterUIFlow : MonoBehaviour
    {
        public GlitterGameManager GameManager;
        public GlitterAudioManager Audio;
        public GlitterGameSession Session => GameManager ? GameManager.Session : null;
        public bool IsInitialized { get; private set; }
        public string CurrentPage { get; private set; }
        public bool BlocksGameplayInput => GlitterUIPanel.AnyBlockingOverlay || withdrawalIntroRoute == routeVersion;
        public Canvas Canvas
        {
            get
            {
                var manager = UIManager.Instance;
                var layer = manager ? manager.LobbyScene : null;
                var canvas = layer ? layer.GetComponentInParent<Canvas>() : null;
                return canvas ? canvas.rootCanvas : null;
            }
        }
        readonly HashSet<GlitterUIPanel> pages = new HashSet<GlitterUIPanel>();
        readonly HashSet<int> wired = new HashSet<int>();
        readonly HashSet<string> colorRewardFlights = new HashSet<string>();
        GlitterGameSession subscribedSession;
        GlitterArtworkRepository artwork;
        WithdrawalRuntime withdrawal;
        GlitterToolGrant grant;
        string collectionId;
        Action pendingLuckyBonus;
        long pendingLuckyBonusSessionId;
        int gallerySourceLevel;
        int routeVersion;
        int withdrawalIntroRoute = -1;
        long withdrawalIntroSession;
        Coroutine withdrawalIntroDelay;
        bool withdrawalIntroReady;
        bool continuing, collectionMaskHeld;
        CancellationTokenSource completionExport;
        public void PrepareStartup()
        {
            if (!GameManager || !UIManager.Instance || !Audio || !NetworkChecker.Instance)
                throw new InvalidOperationException("UIFlow requires the scene game, UI, audio and network services.");
            GameManager.Initialize();
            NetworkChecker.Instance.Initialize((path, volume) =>
            {
                if (Session?.Sound == true) PlaySound(path, volume);
            });
        }

        public void Initialize()
        {
            if (IsInitialized) return;
            subscribedSession = Session ?? throw new InvalidOperationException("The game session must be prepared before opening gameplay.");
            artwork = new GlitterArtworkRepository(Session.Player, Session.Levels, Session.ProgressStore, Session.ArtworkCache, Session.ProfileDirectory);
            artwork.GalleryPreviewReady += OnPreviewReady; artwork.GalleryPreviewEvicted += OnPreviewEvicted;
            artwork.GalleryPreviewsInvalidated += OnPreviewsInvalidated; artwork.DetailChanged += OnDetailChanged;
            subscribedSession.PreferencesChanged += OnPreferencesChanged; subscribedSession.WalletChanged += OnWalletChanged;
            subscribedSession.FloatingOffered += OnFloatingOffer; subscribedSession.FloatingHidden += HideFloating;
            subscribedSession.LevelLoaded += SynchronizeGameplayState;
            subscribedSession.ColorRewardGranted += OnColorRewardGranted;
            GlitterUIPanel.Opening += OnPanelOpening;
            GlitterUIPanel.BlockingOverlaysChanged += SynchronizeGameplayState;
            withdrawal = gameObject.AddComponent<WithdrawalRuntime>();
            withdrawal.Initialize(Session, ShowWithdrawal, PlayFromWithdrawal, PlaySound, Session.GrantCashBonus);
            RegisterGuidePanel<GlitterTutorialGuidePanel>();
            RegisterGuidePanel<GlitterIdleZoomGuidePanel>();
            RegisterGuidePanel<GlitterHardLevelIntroductionPanel>();
            RegisterGuidePanel<GlitterJudgmentFeedbackPanel>();
            UIManager.Instance.OpenUI<PlayerInfoUI>(Session.Coins);
            withdrawal.Manager.AttachToPlayerInfo(FindPanel<PlayerInfoUI>());
            IsInitialized = true; OnPreferencesChanged();
            SynchronizeGameplayState();
            ShowGameplay(Session.Tutorials.Read(GlitterTutorialFlag.TutorialDone) ? Session.ResolveResumeIndex() : 0);
        }

        static void RegisterGuidePanel<T>() where T : GlitterGameplayGuidePanel
        {
            var prefab = Resources.Load<GameObject>("UI/Panel/" + typeof(T).Name);
            if (!prefab) throw new InvalidOperationException("Missing gameplay guide prefab: " + typeof(T).Name);
            UIManager.Instance.AddSpecialUI(prefab);
        }

        void OnPanelOpening(GlitterUIPanel panel)
        {
            if (panel.gameObject.scene != gameObject.scene) return;
            pages.Add(panel);
            if (wired.Add(panel.GetInstanceID())) Wire(panel);
        }
        T FindPanel<T>() where T : GlitterUIPanel
        {
            foreach (var page in pages) if (page is T panel && panel) return panel;
            return null;
        }
        void Wire(GlitterUIPanel panel)
        {
            if (panel is GlitterGameplayPanel gameplay)
            {
                gameplay.SettingsRequested += OpenSettings; gameplay.SkinRequested += OpenSkins;
                gameplay.GalleryRequested += ShowGallery;
                gameplay.SkinCycleRequested += CycleSkin;
                gameplay.PurchaseRequested += OpenPurchase; gameplay.CompletionReady += ShowCompletion;
                // Previous completion presentation: gameplay.FireworksRequested += ShowFireworks;
                gameplay.FireworksCancellationRequested += CancelFireworks;
                gameplay.CompletionStarted += OnCompletionStarted; gameplay.ToastRequested += Toast; gameplay.SoundRequested += PlaySound;
                gameplay.ColorCompleted += TryQueueLuckyBonus;
                gameplay.ToolTutorialVisibilityChanged += SynchronizeGameplayState;
                gameplay.PresentationLayoutChanged += OnGameplayLayoutChanged;
                gameplay.ColorRewardFlightRunning = HasColorRewardFlights;
            }
            else if (panel is GlitterGalleryPanelController gallery)
            {
                gallery.BackRequested += ReturnFromGallery; gallery.DetailRequested += OpenDetail;
                gallery.VisibleItemsRequested += artwork.SelectPreviews; gallery.Hidden += artwork.LeaveGallery;
            }
            else if (panel is GlitterArtworkDetailPanel detail)
            {
                detail.BackRequested += CloseDetail; detail.RetryRequested += RetryDetail;
                detail.SaveRequested += SaveDetail; detail.ShareRequested += ShareDetail; detail.Hidden += artwork.CloseDetail;
            }
            // Previous completion panel wiring retained for reference.
            // else if (panel is GlitterCompletionPanel completion)
            // { completion.Requested += OnCompletionRequest; completion.SoundRequested += PlaySound; completion.Closed += CancelCollection; completion.GoldSourceChanged += OnGoldSourceChanged; }
            else if (panel is LevelSuccessPanel success)
            { success.SoundRequested += PlaySound; success.Closed += OnLevelSuccessClosed; }
            else if (panel is GlitterLuckyBonusPanel luckyBonus)
            { luckyBonus.SoundRequested += PlaySound; luckyBonus.Closed += OnLuckyBonusClosed; }
            else if (panel is EvaluationGamePanel evaluation)
            { evaluation.SoundRequested += PlaySound; }
            else if (panel is PlayerInfoUI playerInfo)
            { playerInfo.CoinAnchorChanged += OnCoinAnchorChanged; }
            else if (panel is GlitterMoneyFlightPanel gold)
            { gold.Arrived += OnCoinArrived; gold.Finished += OnCoinsFinished; gold.Cancelled += OnCoinsCancelled; gold.SoundRequested += PlaySound; }
            else if (panel is GlitterColorMoneyFlightPanel colorMoney)
            { colorMoney.Arrived += OnColorMoneyArrived; colorMoney.Finished += OnColorMoneyFinished; colorMoney.Cancelled += OnColorMoneyCancelled; colorMoney.SoundRequested += PlaySound; }
            else if (panel is SettingPanel settings)
            { settings.Changed += ChangeSetting; settings.SoundRequested += PlaySound; }
            else if (panel is GlitterSkinPickerPanel skins)
            { skins.Selected += SelectSkin; skins.GemVariantSelected += SelectGemVariant; skins.SoundRequested += PlaySound; }
            else if (panel is GlitterToolPurchasePanel purchase)
            { purchase.FreeRequested += FreeTool; purchase.SoundRequested += PlaySound; }
            else if (panel is GlitterToolUnlockedPanel unlocked)
            { unlocked.SoundRequested += PlaySound; }
            else if (panel is GlitterToolReceiptPanel receipt)
            { receipt.Arrived += OnReceiptArrived; receipt.Finished += OnReceiptFinished; receipt.Cancelled += OnReceiptCancelled; receipt.SoundRequested += PlaySound; }
            else if (panel is GlitterFloatingHintPanel floating)
            { floating.ClaimRequested += ClaimFloating; floating.Expired += Session.ExpireFloating; floating.SoundRequested += PlaySound; SynchronizeGameplayState(); }
        }
        void SynchronizeGameplayState()
        {
            if (!IsInitialized || Session == null || !UIManager.Instance) return;
            var gameplay = FindPanel<GlitterGameplayPanel>();
            bool tutorialVisible = CurrentPage == "Gameplay" && gameplay && gameplay.isActiveAndEnabled && gameplay.ToolTutorialActive;
            bool blocked = BlocksGameplayInput;
            Session.SetInputBlocked(blocked);
            Session.SetFloatingSuppressed(tutorialVisible || withdrawalIntroRoute == routeVersion);
            var floating = FindPanel<GlitterFloatingHintPanel>();
            if (floating && floating.isOpen) floating.SetSuspended(blocked || tutorialVisible);
            TryShowWithdrawalIntro();
            TryShowPendingLuckyBonus();
        }
        void OnGameplayLayoutChanged()
        {
            if (!IsInitialized) return;
            var gameplay = FindPanel<GlitterGameplayPanel>();
            var floating = FindPanel<GlitterFloatingHintPanel>();
            if (gameplay && gameplay.isActiveAndEnabled && floating && floating.isOpen)
                floating.UpdateAnchor(FloatingAnchor(gameplay.ViewportScreenBounds));
        }
        void Update()
        {
            if (!IsInitialized) return;
            // Scene services can be destroyed before this component receives OnDestroy.
            var currentSession = Session;
            if (currentSession == null || !UIManager.Instance) return;
            artwork.Tick();
            var gameplay = FindPanel<GlitterGameplayPanel>();
            if (grant != null && gameplay && gameplay.isActiveAndEnabled)
            {
                var target = gameplay.GetToolTarget(grant.Tool);
                var receipt = FindPanel<GlitterToolReceiptPanel>(); if (receipt) receipt.UpdateTarget(target.Center, target.Size);
            }
            if (Input.GetKeyDown(KeyCode.Escape)) Back();
        }

        void ChangePage(string name, bool resumeGameplay = false)
        {
            routeVersion++; CurrentPage = name; continuing = false;
            pendingLuckyBonus = null;
            CancelLevelStart();
            CancelExport();
            if (name != "Completion") CancelColorRewards();
            CancelCollection(); CancelReceipt();
            foreach (var instance in new List<GlitterUIPanel>(pages))
            {
                // Previous completion kept its fireworks overlay alive here.
                // if (!instance || instance is PlayerInfoUI || (name == "Completion" && instance is GlitterCompletionFireworksPanel)) continue;
                if (!instance || instance is PlayerInfoUI || instance is NetworkCheckerPanel ||
                    (name == "Completion" && (instance is GlitterGameplayPanel || instance is GlitterColorMoneyFlightPanel))) continue;
                if (instance.gameObject.activeSelf || instance.isOpen) instance.Hide();
            }
            Session.SetGameplayActive(name == "Gameplay" && resumeGameplay);
            var playerInfo = FindPanel<PlayerInfoUI>();
            playerInfo.SetPage(false);
            if (name == "Gallery") playerInfo.Hide();
            else
            {
                if (!playerInfo.isOpen) UIManager.Instance.OpenUI<PlayerInfoUI>(Session.Coins);
            }
            SynchronizeGameplayState();
        }
        public void ShowGameplay(int index) => OpenGameplay(index, true);
        void OpenGameplay(int index, bool showLevelStart)
        {
            if (!IsInitialized) return;
            bool resumeGameplay = !showLevelStart && Session.State != null && Session.LevelIndex == index;
            ChangePage("Gameplay", resumeGameplay);
            int token = routeVersion;
            int levelIndex = Mathf.Clamp(index, 0, int.MaxValue - 1);
            bool showIntro = showLevelStart && withdrawal && levelIndex > 0 && levelIndex < 50;
            bool deferGuides = showLevelStart && (showIntro || EvaluationGamePanel.ShouldShowOnLevelStart(levelIndex));
            if (deferGuides)
            {
                withdrawalIntroRoute = token;
                // A cached panel also receives LevelLoaded before OpenUI/Refresh.
                FindPanel<GlitterGameplayPanel>()?.HoldLevelStartGuides();
            }
            // Gallery only suspends the session; resume its selection, attempt and progress in place.
            if (!resumeGameplay) Session.LoadLevel(levelIndex, true);
            if (token != routeVersion || CurrentPage != "Gameplay") return;
            withdrawalIntroSession = Session.SessionId;
            UIManager.Instance.OpenUI<GlitterGameplayPanel>(new GlitterGameplayPageData { Session = Session, Audio = Audio, Resume = !showLevelStart, DeferStartGuides = deferGuides });
            if (token != routeVersion || CurrentPage != "Gameplay") return;
            SynchronizeGameplayState();OnGameplayLayoutChanged();
            var gameplay = FindPanel<GlitterGameplayPanel>();
            if (!deferGuides)
            {
                if (showLevelStart) gameplay?.TryPresentDifficultyUp();
                return;
            }
            if (!IsCurrentLevelStart(token, withdrawalIntroSession, gameplay))
            { CancelLevelStart(); SynchronizeGameplayState(); return; }
            if (showIntro)
                withdrawalIntroDelay = StartCoroutine(DelayWithdrawalIntro(token, withdrawalIntroSession, gameplay));
            else
                ShowLevelStartRating(token, withdrawalIntroSession, gameplay);
        }
        bool IsCurrentLevelStart(int token, long sessionId, GlitterGameplayPanel gameplay) =>
            IsInitialized && Session != null && CurrentPage == "Gameplay" && token == routeVersion &&
            token == withdrawalIntroRoute && sessionId == Session.SessionId && gameplay &&
            gameplay == FindPanel<GlitterGameplayPanel>() && gameplay.isActiveAndEnabled &&
            Session.State != null && !Session.State.Complete && !gameplay.Completing;
        IEnumerator DelayWithdrawalIntro(int token, long sessionId, GlitterGameplayPanel gameplay)
        {
            yield return new WaitForSecondsRealtime(.5f);
            withdrawalIntroDelay = null;
            if (!IsCurrentLevelStart(token, sessionId, gameplay)) yield break;
            withdrawalIntroReady = true;
            TryShowWithdrawalIntro();
        }
        void TryShowWithdrawalIntro()
        {
            if (!withdrawalIntroReady || !withdrawal || GlitterUIPanel.AnyBlockingOverlay) return;
            var gameplay = FindPanel<GlitterGameplayPanel>();
            int token = withdrawalIntroRoute;
            long sessionId = withdrawalIntroSession;
            if (!IsCurrentLevelStart(token, sessionId, gameplay)) return;
            withdrawalIntroReady = false;
            withdrawal.ShowLevelStart(() => ShowLevelStartRating(token, sessionId, gameplay));
        }
        void ShowLevelStartRating(int token, long sessionId, GlitterGameplayPanel gameplay)
        {
            if (!IsCurrentLevelStart(token, sessionId, gameplay)) return;
            if (EvaluationGamePanel.ShouldShowOnLevelStart(Session.LevelIndex))
            {
                UIManager.Instance.OpenUI<EvaluationGamePanel>();
                UIManager.Instance.GetUI<EvaluationGamePanel>().AddCallback(() => FinishLevelStart(token, sessionId, gameplay));
            }
            else FinishLevelStart(token, sessionId, gameplay);
        }
        void FinishLevelStart(int token, long sessionId, GlitterGameplayPanel gameplay)
        {
            if (!IsCurrentLevelStart(token, sessionId, gameplay)) return;
            CancelLevelStart();
            gameplay.ReleaseLevelStartGuides();
            SynchronizeGameplayState();
            gameplay.TryPresentDifficultyUp();
        }
        void CancelLevelStart()
        {
            if (withdrawalIntroDelay != null) StopCoroutine(withdrawalIntroDelay);
            withdrawalIntroDelay = null;
            withdrawalIntroReady = false;
            withdrawalIntroRoute = -1;
            withdrawalIntroSession = 0;
        }
        public void OpenWithdrawal()
        {
            if (!IsInitialized || !withdrawal) return;
            withdrawal.Manager.PlayClickSound();
            withdrawal.Manager.OpenMain();
        }
        void ShowWithdrawal()
        {
            if (!IsInitialized || !withdrawal || BlocksGameplayInput || CurrentPage != "Gameplay") return;
            var gameplay = FindPanel<GlitterGameplayPanel>();
            if (!gameplay || gameplay.Completing) return;
            withdrawal.ShowMain();
        }
        void PlayFromWithdrawal() { if (IsInitialized && CurrentPage == "Gameplay") SynchronizeGameplayState(); }
        public void ShowGallery()
        {
            if (!IsInitialized || BlocksGameplayInput || CurrentPage != "Gameplay") return;
            var gameplay = FindPanel<GlitterGameplayPanel>();
            if (!gameplay || !gameplay.CanOpenGallery) return;
            gallerySourceLevel = Session.LevelIndex;
            PlaySound("assets/audio/sfx/ui_tap", .7f); ChangePage("Gallery");
            UIManager.Instance.OpenUI<GlitterGalleryPanelController>(artwork.BuildGallerySnapshot());
        }
        void ReturnFromGallery()
        {
            if (!IsInitialized || CurrentPage != "Gallery") return;
            PlaySound("assets/audio/sfx/ui_tap", .7f);
            OpenGameplay(gallerySourceLevel, false);
        }
        void OpenDetail(int index) { PlaySound("assets/audio/sfx/ui_tap", .7f); UIManager.Instance.OpenUI<GlitterArtworkDetailPanel>(artwork.OpenDetail(index)); }
        void CloseDetail() { PlaySound("assets/audio/sfx/ui_tap", .7f); UIManager.Instance.HideUI<GlitterArtworkDetailPanel>(); }
        void RetryDetail() { PlaySound("assets/audio/sfx/ui_tap", .7f); artwork.RetryDetail(); }
        void SaveDetail() { PlaySound("assets/audio/sfx/ui_tap", .7f); ExportDetail(true); }
        void ShareDetail() { PlaySound("assets/audio/sfx/ui_tap", .7f); ExportDetail(false); }
        async void ExportDetail(bool saving)
        {
            try { await artwork.ExportDetailAsync(saving); }
            catch (Exception error) { if (this) Toast(error.Message); }
        }
        void OnPreviewReady(int index, Texture2D texture, string status) { var page = FindPanel<GlitterGalleryPanelController>(); if (page) page.ApplyPreview(index, texture, status); }
        void OnPreviewEvicted(int index) { var page = FindPanel<GlitterGalleryPanelController>(); if (page) page.EvictPreview(index); }
        void OnPreviewsInvalidated() { var page = FindPanel<GlitterGalleryPanelController>(); if (page) page.SchedulePreviews(); }
        void OnDetailChanged(GlitterArtworkDetailSnapshot data) { var page = FindPanel<GlitterArtworkDetailPanel>(); if (page && page.isOpen) page.Refresh(data); }

        public void OpenSettings()
        {
            if (!IsInitialized || BlocksGameplayInput || CurrentPage != "Gameplay") return;
            var gameplay = FindPanel<GlitterGameplayPanel>();
            if (!gameplay || !gameplay.CanOpenSettings) return;
            PlaySound("assets/audio/sfx/ui_tap", .7f); UIManager.Instance.OpenUI<SettingPanel>(SettingsSnapshot());
        }
        GlitterSettingsPanelData SettingsSnapshot() => new GlitterSettingsPanelData
        { Music = Session.Music, Sound = Session.Sound, Vibration = Session.Vibration, Highlight = Session.Highlight, AutoSwitch = Session.AutoSwitch };
        void ChangeSetting(GlitterSettingId setting, bool value)
        {
            string key = setting == GlitterSettingId.Music ? "music" : setting == GlitterSettingId.Sound ? "sound" : setting == GlitterSettingId.Vibration ? "vibration" : setting == GlitterSettingId.Highlight ? "highlight" : "autoSwitch";
            Session.SetPreference(key, value);
        }
        public void OpenSkins()
        {
            if (CurrentPage != "Gameplay" || BlocksGameplayInput) return;
            var gameplay = FindPanel<GlitterGameplayPanel>();
            if (!gameplay || !gameplay.StyleSelectionEnabled) return;
            UIManager.Instance.OpenUI<GlitterSkinPickerPanel>(new GlitterSkinPanelData { SelectedSkin = Session.Skin, GemVariant = Session.GemVariant, UnavailableReason = gameplay.SkinUnavailableReason });
        }
        void SelectSkin(string skin)
        {
            var gameplay = FindPanel<GlitterGameplayPanel>();
            if (!gameplay || gameplay.SkinUnavailableReason.Length > 0) return;
            gameplay.PrepareForStyleChange(); Session.SelectSkin(skin); UIManager.Instance.HideUI<GlitterSkinPickerPanel>();
        }
        void SelectGemVariant(string variant)
        {
            var gameplay = FindPanel<GlitterGameplayPanel>();
            if (!gameplay || gameplay.SkinUnavailableReason.Length > 0) return;
            gameplay.PrepareForStyleChange(); Session.SelectSkin("gem", variant); UIManager.Instance.HideUI<GlitterSkinPickerPanel>();
        }
        void CycleSkin()
        {
            string[] choices = { "gem", "yarn", "shimmer" };
            SelectSkin(choices[(Array.IndexOf(choices, Session.Skin) + 1) % choices.Length]);
        }
        void OnPreferencesChanged()
        {
            Audio.SetPreferences(Session.Music, Session.Sound, Session.Vibration);
            var settings = FindPanel<SettingPanel>(); if (settings && settings.isOpen) settings.ApplySnapshot(SettingsSnapshot());
        }
        void OnWalletChanged(int coins)
        {
            var playerInfo = FindPanel<PlayerInfoUI>(); if (playerInfo) playerInfo.WalletChanged(coins);
        }
        bool HasColorRewardFlights() => colorRewardFlights.Count > 0;
        bool CanShowLuckyBonus => IsInitialized && Session != null && CurrentPage == "Gameplay" &&
            !BlocksGameplayInput && UIManager.Instance;

        void TryQueueLuckyBonus()
        {
            if (!CanShowLuckyBonus || !Session.IsTimedLuckyBonusReady) return;
            QueueLuckyBonus(() =>
            {
                if (Session.TryOfferLuckyBonus(out int normalReward, out int fullReward))
                    ShowLuckyBonus(normalReward, fullReward);
            });
        }

#if UNITY_EDITOR
        public bool CanDebugShowLuckyBonus => pendingLuckyBonus == null && CanShowLuckyBonus && Session.CanDebugOfferLuckyBonus;

        public void DebugShowLuckyBonus()
        {
            if (!CanDebugShowLuckyBonus) return;
            QueueLuckyBonus(() =>
            {
                if (Session.TryDebugOfferLuckyBonus(out int normalReward, out int fullReward))
                    ShowLuckyBonus(normalReward, fullReward);
            });
        }
#endif

        void QueueLuckyBonus(Action show)
        {
            if (pendingLuckyBonus != null) return;
            pendingLuckyBonus = show;
            pendingLuckyBonusSessionId = Session.SessionId;
            TryShowPendingLuckyBonus();
        }

        void TryShowPendingLuckyBonus()
        {
            var show = pendingLuckyBonus;
            if (show == null) return;
            if (Session == null || Session.SessionId != pendingLuckyBonusSessionId || Session.HasCompletedBoard)
            {
                pendingLuckyBonus = null;
                return;
            }
            if (HasColorRewardFlights() || !CanShowLuckyBonus) return;

            pendingLuckyBonus = null;
            show();
        }

        void ShowLuckyBonus(int normalReward, int fullReward)
        {
            int token = routeVersion;
            long sessionId = Session.SessionId;
            UIManager.Instance.OpenUI<GlitterLuckyBonusPanel>(new GlitterLuckyBonusPanelData
            {
                NormalRewardAmount = normalReward,
                FullRewardAmount = fullReward,
                UseRewardedAd = Session.UsesRewardedAds,
                OnClaim = (amount, normalClaim) => ClaimLuckyBonus(token, sessionId, amount, normalClaim)
            });
        }

        void ClaimLuckyBonus(int token, long sessionId, int amount, bool normalClaim)
        {
            if (!IsInitialized || Session == null || token != routeVersion || CurrentPage != "Gameplay" ||
                sessionId != Session.SessionId || collectionId != null || collectionMaskHeld) return;

            var luckyBonus = FindPanel<GlitterLuckyBonusPanel>();
            var playerInfo = FindPanel<PlayerInfoUI>();
            if (playerInfo && luckyBonus) playerInfo.HoldWallet();
            Session.GrantCashBonus(amount);
            if (normalClaim && AdManager.Instance)
                AdManager.Instance.OnClickInterstitialAd("GlitterLuckyBonusPanel_ClaimNormal");
            if (playerInfo && luckyBonus)
                StartCollection("lucky:" + sessionId, amount, luckyBonus.MoneySourceScreenCenter, playerInfo);
            else if (luckyBonus)
                luckyBonus.Hide();
        }

        void OnLuckyBonusClosed()
        {
            if (CurrentPage == "Gameplay" && collectionId != null) CancelCollection();
        }

        void OnColorRewardGranted(GlitterColorRewardGranted reward)
        {
            if (!IsInitialized || Session == null || reward.SessionId != Session.SessionId || CurrentPage != "Gameplay") return;
            var gameplay = FindPanel<GlitterGameplayPanel>();
            var playerInfo = FindPanel<PlayerInfoUI>();
            if (!gameplay || !playerInfo || !gameplay.TryTakeColorRewardSource(reward.Group, out var source)) return;
            string id = "color:" + reward.LevelId + ":" + reward.SessionId + ":" + reward.Group;
            if (!colorRewardFlights.Add(id)) return;
            playerInfo.BeginColorReward(id, reward.Amount, reward.WalletAfter);
            UIManager.Instance.OpenUI<GlitterColorMoneyFlightPanel>(new GlitterColorMoneyFlightData
            {
                ReceiptId = id, Amount = reward.Amount,
                ScreenFrom = source, ScreenTo = playerInfo.CoinScreenCenter
            });
        }
        void OnColorMoneyArrived(string id, int amount)
        {
            if (Session == null || !colorRewardFlights.Contains(id)) return;
            var playerInfo = FindPanel<PlayerInfoUI>();
            if (playerInfo) playerInfo.ReceiveColorReward(id, amount, Session.Coins);
            Audio.VibrateCoin();
        }
        void OnColorMoneyFinished(string id)
        {
            FinishColorMoney(id);
            TryShowPendingLuckyBonus();
        }
        void OnColorMoneyCancelled(string id)
        {
            pendingLuckyBonus = null;
            FinishColorMoney(id);
        }
        void FinishColorMoney(string id)
        {
            if (!colorRewardFlights.Remove(id)) return;
            var playerInfo = FindPanel<PlayerInfoUI>();
            if (playerInfo && Session != null) playerInfo.FinishColorReward(id, Session.Coins);
        }
        void CancelColorRewards()
        {
            var ids = new List<string>(colorRewardFlights);
            colorRewardFlights.Clear();
            var playerInfo = FindPanel<PlayerInfoUI>();
            if (playerInfo && Session != null)
                foreach (string id in ids) playerInfo.FinishColorReward(id, Session.Coins);
            var effect = FindPanel<GlitterColorMoneyFlightPanel>();
            if (effect) effect.CancelAll();
        }

        void OpenPurchase(string tool)
        {
            if (CurrentPage != "Gameplay" || Session == null || Session.LevelIndex < 2 || BlocksGameplayInput || !Session.ToolUnlocked(tool)) return;
            string descriptionKey = tool == "hint" ? "BoosterHint" : tool == "bomb" ? "BoosterBomb" : "BoosterWand";
            UIManager.Instance.OpenUI<GlitterToolPurchasePanel>(new GlitterPurchasePanelData
            {
                ToolId = tool,
                Title = LanguageManager.Instance.GetText("Booster"),
                Description = LanguageManager.Instance.GetText(descriptionKey),
                Icon = GlitterAssets.Sprite("assets/ui/gameplay/tool_purchase/" + (tool == "magic" ? "wand" : tool)),
                Quantity = Session.Config.Reward(tool),
                Price = Session.Config.Price(tool),
                Coins = Session.Coins,
                UseRewardedAd = Session.UsesRewardedAds
            });
        }
        void BuyTool(string tool) => GrantTool(tool, true);
        void FreeTool(string tool) => GrantTool(tool, false);
        void GrantTool(string tool, bool bought)
        {
            if (!Session.TryGrantTool(tool, bought, out var receipt)) { Toast("Not enough coins."); return; }
            BeginReceipt(receipt);
        }
        void BeginReceipt(GlitterToolGrant receipt)
        {
            CancelReceipt(); grant = receipt;
            var gameplay = FindPanel<GlitterGameplayPanel>();
            gameplay.ToolReceiptPresented(receipt.Tool, true, receipt.PreviousCount);
            var purchase = FindPanel<GlitterToolPurchasePanel>();
            if (purchase && purchase.isOpen) { if (receipt.Purchased) purchase.SetReceiving(true); else purchase.Hide(); }
            if (receipt.Purchased) FindPanel<PlayerInfoUI>().BeginSpend();
            var target = gameplay.GetToolTarget(receipt.Tool);
            UIManager.Instance.OpenUI<GlitterToolReceiptPanel>(new GlitterReceiptPanelData { GrantId = receipt.Id, ToolId = receipt.Tool, Amount = receipt.Amount, Icon = GlitterAssets.Sprite("assets/ui/gameplay/tools/" + (receipt.Tool == "magic" ? "wand" : receipt.Tool)), TargetScreen = target.Center, TargetSizePixels = target.Size });
        }
        void OnReceiptArrived(string id)
        { if (grant != null && grant.Id == id) FindPanel<GlitterGameplayPanel>().ToolReceiptPresented(grant.Tool, false, grant.PreviousCount); }
        void OnReceiptFinished(string id)
        {
            if (grant == null || grant.Id != id) return;
            var finished = grant; grant = null;
            FindPanel<PlayerInfoUI>().FinishSpend();
            var receipt = FindPanel<GlitterToolReceiptPanel>(); if (receipt) receipt.Hide();
            var purchase = FindPanel<GlitterToolPurchasePanel>(); if (purchase) purchase.Hide();
            FindPanel<GlitterGameplayPanel>().ReceiptFinished(finished.Tool, CurrentPage == "Gameplay");
        }
        void CancelReceipt()
        {
            var playerInfo = FindPanel<PlayerInfoUI>(); if (playerInfo) playerInfo.FinishSpend();
            if (grant == null) return;
            var gameplay = FindPanel<GlitterGameplayPanel>(); if (gameplay) gameplay.ReceiptFinished(grant.Tool, false);
            grant = null;
            var receipt = FindPanel<GlitterToolReceiptPanel>(); if (receipt) receipt.Hide();
        }
        void OnReceiptCancelled(string id)
        {
            if (grant == null || grant.Id != id) return;
            CancelReceipt();
            var purchase = FindPanel<GlitterToolPurchasePanel>(); if (purchase) purchase.Hide();
        }
        static Vector2 FloatingAnchor(Rect viewport) => new Vector2(0, viewport.yMax);
        void OnFloatingOffer(GlitterFloatingOffer offer)
        {
            var gameplay = FindPanel<GlitterGameplayPanel>(); if (CurrentPage != "Gameplay" || !gameplay) return;
            UIManager.Instance.OpenUI<GlitterFloatingHintPanel>(new GlitterFloatingPanelData
            {
                OfferId = offer.Id,
                Amount = offer.Amount,
                Duration = offer.Duration,
                ScreenAnchor = FloatingAnchor(gameplay.ViewportScreenBounds),
                UseRewardedAd = Session.UsesRewardedAds
            });
            SynchronizeGameplayState();OnGameplayLayoutChanged();
        }
        void ClaimFloating(string id, float age) { var reward = Session.ClaimFloating(id, age); if (reward != null) BeginReceipt(reward); }
        void HideFloating() { var panel = FindPanel<GlitterFloatingHintPanel>(); if (panel) panel.Hide(); }
        void OnCompletionStarted()
        {
            pendingLuckyBonus = null;
            HideFloating();
            var playerInfo = FindPanel<PlayerInfoUI>();
            playerInfo.HoldWallet();
        }

        void ShowCompletion(GlitterCompletionData data)
        {
            if (data == null || data.SessionId != Session.SessionId) return;
            Audio.StopCompletion();
            ChangePage("Completion");
            if (!Session.BeginCompletionReward(data)) return;
            FindPanel<PlayerInfoUI>().PrepareCompletion(data.Receipt, data.Wallet);
            var receipt = data.Receipt;
            int amount = receipt.@base;
            bool offerBonus = data.OfferBonus && receipt.ad_multiplier > 1;
            int token = routeVersion;
            UIManager.Instance.OpenUI<LevelSuccessPanel>(new LevelSuccessPanelData
            {
                LevelNumber = data.LevelIndex + 1,
                NormalRewardAmount = amount,
                FullRewardAmount = offerBonus ? amount * Math.Max(1, receipt.ad_multiplier) : amount,
                UseRewardedAd = Session.UsesRewardedAds,
                ShowNormalClaim = Session.UsesRewardedAds,
                Pending = true,
                OnClaim = claim => OnLevelSuccessClaim(claim, data, token)
            });

            /* Previous completion panel retained for reference.
            if (!Audio.CompletionPlaying || Audio.CompletionResource != "assets/audio/sfx/completion_reveal") Audio.PlayCompletion("assets/audio/sfx/completion_reveal", .7f);
            float remainingCue = Audio.CompletionRevealRemaining;
            ChangePage("Completion");
            FindPanel<PlayerInfoUI>().PrepareCompletion(data.Receipt, data.Wallet);
            UIManager.Instance.OpenUI<GlitterCompletionPanel>(new GlitterCompletionPanelData { Summary = data.Summary, Receipt = data.Receipt, Board = data.Board, Order = data.Order, Skin = data.Skin, GemVariant = data.GemVariant, OfferBonus = data.OfferBonus, Wallet = data.Wallet, RevealCueRemainingSeconds = remainingCue });
            */
        }
        void OnLevelSuccessClaim(LevelSuccessClaim claim, GlitterCompletionData data, int token)
        {
            if (!IsInitialized || Session == null || continuing || collectionId != null || collectionMaskHeld || CurrentPage != "Completion" || token != routeVersion || data.SessionId != Session.SessionId) return;
            if (!Session.CollectCompletion(claim.FullReward, out int amount)) return;
            if (claim.FullReward && Session.UsesRewardedAds)
                OtherSdkManager.Instance.CustomEvent("level_ad", "level_id", data.LevelIndex + 1);
            if (withdrawal)
            {
                int before = Session.Coins;
                withdrawal.Manager.RecordClaimedLevel(data.LevelIndex + 1, Session.CurrentArtworkLevelId);
                amount += Math.Max(0, Session.Coins - before);
            }
            if (!claim.FullReward && AdManager.Instance)
                AdManager.Instance.OnClickInterstitialAd("LevelSuccessPanel_ClaimNormal");
            var success = FindPanel<LevelSuccessPanel>();
            var playerInfo = FindPanel<PlayerInfoUI>();
            StartCollection(Session.CurrentLevel.level_id + ":" + Session.SessionId, amount, success.MoneySourceScreenCenter, playerInfo);
        }
        void StartCollection(string id, int amount, Vector2 source, PlayerInfoUI playerInfo)
        {
            collectionId = id;
            collectionMaskHeld = true;
            UIManager.Instance.OpenUIMask();
            playerInfo.BeginCollection(collectionId);
            UIManager.Instance.OpenUI<GlitterMoneyFlightPanel>(new GlitterMoneyFlightData
            {
                ReceiptId = collectionId, Amount = amount,
                ScreenFrom = source,
                ScreenTo = playerInfo.CoinScreenCenter
            });
        }
        void ReleaseCollectionMask()
        {
            if (!collectionMaskHeld) return;
            collectionMaskHeld = false;
            if (UIManager.Instance) UIManager.Instance.HideUIMask();
        }
        void OnLevelSuccessClosed()
        {
            if (collectionId != null) CancelCollection();
            else ReleaseCollectionMask();
        }
        void CloseLevelSuccessAndPlay(int next, int token)
        {
            var success = FindPanel<LevelSuccessPanel>();
            if (success && success.isOpen)
            {
                success.AddCallback(() =>
                {
                    ReleaseCollectionMask();
                    if (this && IsInitialized && token == routeVersion) ShowGameplay(next);
                });
                success.Hide();
            }
            else
            {
                ReleaseCollectionMask();
                if (IsInitialized && token == routeVersion) ShowGameplay(next);
            }
        }
        void ShowFireworks(Vector2 center) => UIManager.Instance.OpenUI<GlitterCompletionFireworksPanel>(center);
        void CancelFireworks() { if (!UIManager.Instance) return; var effect = FindPanel<GlitterCompletionFireworksPanel>(); if (effect) effect.Hide(); }
        void OnCompletionRequest(GlitterCompletionIntent intent)
        {
            /* Previous completion actions and coin flight retained for reference.
            if (continuing || CurrentPage != "Completion") return;
            PlaySound("assets/audio/sfx/ui_tap", .7f);
            if (intent == GlitterCompletionIntent.Replay) { FindPanel<GlitterCompletionPanel>().ReplayNow(); return; }
            if (intent == GlitterCompletionIntent.Save || intent == GlitterCompletionIntent.Share) { ExportCompletion(intent == GlitterCompletionIntent.Save); return; }
            if (Session.CollectCompletion(intent == GlitterCompletionIntent.Bonus, out int amount))
            {
                collectionId = Session.CurrentLevel.level_id + ":" + Session.SessionId;
                UIManager.Instance.OpenUI<PlayerInfoUI>();
                var playerInfo = FindPanel<PlayerInfoUI>(); playerInfo.BeginCollection(collectionId);
                UIManager.Instance.OpenUI<GlitterMoneyFlightPanel>(FindPanel<GlitterCompletionPanel>().CreateCoinFlight(collectionId, amount, playerInfo.CoinScreenCenter));
            }
            else if (intent == GlitterCompletionIntent.Continue) ContinueCompletion();
            */
        }
        async void ExportCompletion(bool saving)
        {
            int token = routeVersion;
            CancelExport(); completionExport = new CancellationTokenSource(); var cancellation = completionExport.Token;
            try
            {
                var result = await Session.ExportCompletionAsync(saving, cancellation);
                if (!this || token != routeVersion) return;
                var panel = FindPanel<GlitterCompletionPanel>();
                if (panel && panel.isOpen) panel.CompleteAction(saving, result.Success, result.Success ? saving ? "Saved to Artwork" : "Choose an app to share with." : "Couldn't save. Try again.");
            }
            catch (OperationCanceledException) { }
            catch (Exception error) { if (this && token == routeVersion) Toast(error.Message); }
        }
        void OnCoinArrived(string id, int amount)
        {
            if (collectionId != id) return;
            FindPanel<PlayerInfoUI>().ReceiveCoin(id, amount);
            Audio.VibrateCoin();
        }
        void OnGoldSourceChanged(string id, Vector2 from)
        {
            if (id != collectionId) return;
            var gold = FindPanel<GlitterMoneyFlightPanel>();
            if (gold) gold.UpdateAnchors(id, from, FindPanel<PlayerInfoUI>().CoinScreenCenter);
        }
        void OnCoinAnchorChanged()
        {
            var playerInfo = FindPanel<PlayerInfoUI>();
            var colorMoney = FindPanel<GlitterColorMoneyFlightPanel>();
            if (colorRewardFlights.Count > 0 && playerInfo && colorMoney)
                colorMoney.UpdateDestination(playerInfo.CoinScreenCenter);
            if (collectionId == null) return;
            if (CurrentPage == "Gameplay")
            {
                var luckyBonus = FindPanel<GlitterLuckyBonusPanel>();
                if (luckyBonus) OnGoldSourceChanged(collectionId, luckyBonus.MoneySourceScreenCenter);
                return;
            }
            var success = FindPanel<LevelSuccessPanel>();
            if (success) OnGoldSourceChanged(collectionId, success.MoneySourceScreenCenter);
        }
        void OnCoinsFinished(string id)
        {
            if (id == null || collectionId != id) return;
            collectionId = null;
            bool luckyBonus = CurrentPage == "Gameplay";
            FindPanel<PlayerInfoUI>().FinishCollection(id, Session.Coins, keepLayerRaised: !luckyBonus);
            // Previous completion panel: FindPanel<GlitterCompletionPanel>().FinishCollection(id);
            UIManager.Instance.HideUI<GlitterMoneyFlightPanel>();
            if (luckyBonus) CloseLuckyBonusAfterCollection();
            else ContinueCompletion();
        }
        void CloseLuckyBonusAfterCollection()
        {
            ReleaseCollectionMask();
            FindPanel<GlitterLuckyBonusPanel>()?.Hide();
        }
        void ContinueCompletion()
        {
            if (!IsInitialized || Session == null || continuing || CurrentPage != "Completion") return;
            continuing = true;
            Session.Save();
            int next = Session.LevelIndex + 1;
            if (next == int.MaxValue)
            {
                FindPanel<LevelSuccessPanel>()?.Hide();
                return;
            }
            StartCoroutine(PrepareContinuation(next, routeVersion));
        }
        IEnumerator PrepareContinuation(int next, int token)
        {
            var job = Session.PrepareLevel(next);
            while (!job.Completed) yield return null;
            if (!IsInitialized || token != routeVersion || CurrentPage != "Completion") yield break;
            if (!job.Success)
            {
                OfferContinuationRetry(next, job.Error);
                yield break;
            }
            CloseLevelSuccessAndPlay(next, token);
        }
        void OfferContinuationRetry(int next, string error)
        {
            continuing = false;
            CancelCollection();
            var success = FindPanel<LevelSuccessPanel>();
            if (success && success.isOpen) success.ShowContinueRetry(ContinueCompletion);
            Debug.LogWarning($"Unable to open level {next + 1}: {error}", this);
            Toast("Couldn't open the next level. Try again.");
        }
        void CancelCollection()
        {
            ReleaseCollectionMask();
            var playerInfo = FindPanel<PlayerInfoUI>();
            if (playerInfo && Session != null) playerInfo.CancelCollection(Session.Coins);
            if (collectionId == null) return;
            var id = collectionId; collectionId = null;
            // Previous completion panel: FindPanel<GlitterCompletionPanel>()?.FinishCollection(id);
            var gold = FindPanel<GlitterMoneyFlightPanel>(); if (gold) gold.Cancel(id);
        }
        void OnCoinsCancelled(string id)
        {
            if (id == null || collectionId != id) return;
            CancelCollection();
            if (CurrentPage == "Gameplay") CloseLuckyBonusAfterCollection();
        }
        void Back()
        {
            if (NetworkChecker.Instance && NetworkChecker.Instance.IsBlocking) return;
            if (FindPanel<GlitterLuckyBonusPanel>()?.isOpen == true) return;
            if (withdrawal)
            {
                var account = UIManager.Instance.GetUI<TxElementTypeSelectPanel>();
                if (account && account.isOpen) { account.Hide(); return; }
                var finalStep = UIManager.Instance.GetUI<TxElementFinalStepPanel>();
                if (finalStep && finalStep.isOpen) { finalStep.Hide(); return; }
                var intro = UIManager.Instance.GetUI<TxElementGameStartPanel>();
                if (intro && intro.isOpen) { intro.Hide(); return; }
                var main = UIManager.Instance.GetUI<TxElementPanel>();
                if (main && main.isOpen) { main.Hide(); return; }
            }
            if (FindPanel<EvaluationGamePanel>()?.isOpen == true) { FindPanel<EvaluationGamePanel>().Close(); return; }
            if (grant != null) { if (grant.Purchased) { CancelReceipt(); UIManager.Instance.HideUI<GlitterToolPurchasePanel>(); } return; }
            if (FindPanel<GlitterArtworkDetailPanel>()?.isOpen == true) { CloseDetail(); return; }
            if (FindPanel<SettingPanel>()?.isOpen == true) { UIManager.Instance.HideUI<SettingPanel>(); return; }
            if (FindPanel<GlitterSkinPickerPanel>()?.isOpen == true) { UIManager.Instance.HideUI<GlitterSkinPickerPanel>(); return; }
            if (FindPanel<GlitterToolPurchasePanel>()?.isOpen == true) { UIManager.Instance.HideUI<GlitterToolPurchasePanel>(); return; }
            if (CurrentPage == "Gallery") ReturnFromGallery();
            else if (CurrentPage == "Gameplay") FindPanel<GlitterGameplayPanel>()?.SystemBack();
        }
        void Toast(string message) => UIManager.Instance.OpenUI<GlitterToastPanel>(message);
        void CancelExport() { completionExport?.Cancel(); completionExport?.Dispose(); completionExport = null; }
        void PlaySound(string path, float volume) => Audio.Play(path, volume);
        void OnDestroy()
        {
            IsInitialized = false; routeVersion++;
            CancelLevelStart();
            GlitterUIPanel.Opening -= OnPanelOpening;
            GlitterUIPanel.BlockingOverlaysChanged -= SynchronizeGameplayState;
            foreach (var panel in pages)
                if (panel is GlitterGameplayPanel gameplay && gameplay)
                {
                    gameplay.ToolTutorialVisibilityChanged -= SynchronizeGameplayState;
                    gameplay.PresentationLayoutChanged -= OnGameplayLayoutChanged;
                    gameplay.ColorCompleted -= TryQueueLuckyBonus;
                    gameplay.ColorRewardFlightRunning = null;
                }
                else if (panel is LevelSuccessPanel success && success)
                { success.SoundRequested -= PlaySound; success.Closed -= OnLevelSuccessClosed; }
                else if (panel is GlitterLuckyBonusPanel luckyBonus && luckyBonus)
                { luckyBonus.SoundRequested -= PlaySound; luckyBonus.Closed -= OnLuckyBonusClosed; }
                else if (panel is EvaluationGamePanel evaluation && evaluation)
                { evaluation.SoundRequested -= PlaySound; }
                else if (panel is SettingPanel settings && settings)
                { settings.Changed -= ChangeSetting; settings.SoundRequested -= PlaySound; }
                else if (panel is GlitterColorMoneyFlightPanel colorMoney && colorMoney)
                { colorMoney.Arrived -= OnColorMoneyArrived; colorMoney.Finished -= OnColorMoneyFinished; colorMoney.Cancelled -= OnColorMoneyCancelled; colorMoney.SoundRequested -= PlaySound; }
                else if (panel is PlayerInfoUI playerInfo && playerInfo)
                { playerInfo.CoinAnchorChanged -= OnCoinAnchorChanged; }
            CancelColorRewards();
            CancelCollection();
            CancelExport();
            StopAllCoroutines(); grant = null; collectionId = null;
            // Use the publisher we subscribed to; GameManager may already have cleared Session.
            var publisher = subscribedSession; subscribedSession = null;
            if (publisher != null) { publisher.PreferencesChanged -= OnPreferencesChanged; publisher.WalletChanged -= OnWalletChanged; publisher.FloatingOffered -= OnFloatingOffer; publisher.FloatingHidden -= HideFloating; publisher.LevelLoaded -= SynchronizeGameplayState; publisher.ColorRewardGranted -= OnColorRewardGranted; }
            if (artwork != null)
            {
                artwork.GalleryPreviewReady -= OnPreviewReady; artwork.GalleryPreviewEvicted -= OnPreviewEvicted;
                artwork.GalleryPreviewsInvalidated -= OnPreviewsInvalidated; artwork.DetailChanged -= OnDetailChanged;
                artwork.Dispose(); artwork = null;
            }
        }
    }
}
