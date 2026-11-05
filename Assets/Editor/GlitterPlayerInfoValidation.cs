using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace GlitterPixel.Editor
{
    /// <summary>Exercises the routed wallet presentation with a disposable profile, then restores the Editor.</summary>
    [InitializeOnLoad]
    public static class GlitterPlayerInfoValidation
    {
        const string Key = "GlitterPixel.PlayerInfoValidation.";
        const string ProfileKey = "GlitterPixel17PreviewSave", CampaignKey = "GlitterPixel18PreviewGroup";
        const string Unset = "__GlitterPlayerInfoValidation_Unset__";
        const string ScenePath = "Assets/GlitterPixel/Scenes/GlitterPixel.unity";
        const string ReportPath = "work/glitter-pixel/verification/player-info-runtime.json";

        [Serializable] sealed class SceneRow { public string path; public bool isLoaded, isActive; }
        [Serializable] sealed class Setup
        {
            public SceneRow[] scenes;
            public string profile, directory, previousProfile, playStartScene;
            public int previousCampaign;
            public bool paused;
        }
        [Serializable] sealed class Report
        {
            public bool passed, completed, sharedHomeGameplay, noLegacyHeaders, walletEventImmediate,
                purchaseRaised, purchaseFinished, freeStayedNormal, failedStayedNormal,
                receiptDirectHideReleased, receiptReopenReady, frozenBeforeFinalize, preparedCompletion,
                arrivalDrivenBalance, collectionFinished, collectionLayerPersisted, nextGameplayNormal, completionHudHidden,
                goldDirectHideReleased, navigationNormal, profileRestored;
            public int stage, arrivals, arrivedAmount, walletEvents, raisedFramesAfterCollection;
            public string profilePath = "", error = "", restorationError = "";
            public List<string> loggedErrors = new List<string>();
        }

        static GlitterUIFlow flow;
        static PlayerInfoUI info;
        static GlitterToolReceiptPanel watchedReceipt;
        static GlitterGoldFlightPanel watchedGold;
        static int infoId, arrivalStart, arrivedAmount, arrivalCount, cancelledReceipts, cancelledFlights, collectionWallet;
        static int finishedFrame, lastObservedFrame, raisedFrames;
        static bool flightFinished, restoring;
        static double waitUntil;
        static bool Active => SessionState.GetString(Key + "Setup", "").Length > 0;
        static Report Read() => JsonUtility.FromJson<Report>(SessionState.GetString(Key + "Report", JsonUtility.ToJson(new Report())));
        static void Save(Report report) => SessionState.SetString(Key + "Report", JsonUtility.ToJson(report));
        static Setup ReadSetup() => JsonUtility.FromJson<Setup>(SessionState.GetString(Key + "Setup", ""));
        static void Require(bool condition, string message) { if (!condition) throw new InvalidOperationException(message); }

        static GlitterPlayerInfoValidation()
        {
            EditorApplication.update += Tick;
            EditorApplication.playModeStateChanged += OnPlayState;
            Application.logMessageReceived += CaptureLog;
            EditorApplication.delayCall += () => { if (Active && !EditorApplication.isPlayingOrWillChangePlaymode) Restore(); };
        }

        [MenuItem("Glitter Pixel/Verification/Shared PlayerInfo wallet and gold sorting (isolated profile)")]
        public static void Run()
        {
            Require(!EditorApplication.isPlayingOrWillChangePlaymode && !EditorApplication.isCompiling, "Start from stable Edit mode.");
            Require(!Active && !SessionState.GetBool("GlitterPixel.OwnedConsole.Active", false) &&
                !SessionState.GetBool("GlitterPixel.ToolStateValidation.Active", false) &&
                SessionState.GetString("GlitterPixel.OwnedUIValidation.Setup", "").Length == 0, "Another isolated preview is active.");
            var scenes = EditorSceneManager.GetSceneManagerSetup();
            Require(scenes.All(scene => !string.IsNullOrEmpty(scene.path)), "An untitled scene cannot be restored; no scene was changed.");
            for (int i = 0; i < SceneManager.sceneCount; i++)
                Require(!SceneManager.GetSceneAt(i).isDirty, "Save or discard scene changes before validation; no scene was changed.");
            string directory = Path.Combine(TemporaryRoot(), Guid.NewGuid().ToString("N"));
            string profile = Path.Combine(directory, "player.json");
            Directory.CreateDirectory(directory);
            var player = new GlitterPlayer
            {
                version = GlitterProfileStorage.FormatVersion, currentLevel = 8, coins = 5000, hints = 0, bombs = 0, magic = 0,
                skin = "gem", tutorialDone = true, zoomTutorialDone = true, navigationDone = true, navigationVersion = 5,
                navigationSuppressedOnUpgrade = true, styleTipShown = true, autoColorExplained = true,
                doubleTapHandled = true, doubleTapLearned = true, zoomHintShown = true, zoomButtonsShown = true, zoomButtonUsed = true
            };
            try { File.WriteAllText(profile, JsonUtility.ToJson(player, true)); }
            catch { DeleteFixture(directory); throw; }
            var setup = new Setup
            {
                scenes = scenes.Select(scene => new SceneRow { path = scene.path, isLoaded = scene.isLoaded, isActive = scene.isActive }).ToArray(),
                directory = directory, profile = profile, previousProfile = SessionState.GetString(ProfileKey, Unset),
                previousCampaign = SessionState.GetInt(CampaignKey, int.MinValue), paused = EditorApplication.isPaused,
                playStartScene = AssetDatabase.GetAssetPath(EditorSceneManager.playModeStartScene)
            };
            SessionState.SetString(Key + "Setup", JsonUtility.ToJson(setup));
            SessionState.SetString(Key + "Deadline", DateTime.UtcNow.AddSeconds(120).Ticks.ToString());
            Save(new Report { profilePath = profile });
            try
            {
                SessionState.SetString(ProfileKey, profile); SessionState.SetInt(CampaignKey, 1);
                EditorSceneManager.playModeStartScene = AssetDatabase.LoadAssetAtPath<SceneAsset>(ScenePath);
                EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
                EditorApplication.isPaused = false; EditorApplication.isPlaying = true;
            }
            catch (Exception error) { Finish(false, error.ToString()); if (!EditorApplication.isPlayingOrWillChangePlaymode) Restore(); }
        }

        static void OnPlayState(PlayModeStateChange state)
        {
            if (!Active) return;
            if (state == PlayModeStateChange.EnteredPlayMode) EditorApplication.isPaused = false;
            else if (state == PlayModeStateChange.ExitingPlayMode && Read().stage != 99) Finish(false, "Play exited before validation completed.");
            else if (state == PlayModeStateChange.EnteredEditMode) EditorApplication.delayCall += Restore;
        }

        static void Tick()
        {
            if (!Active || !EditorApplication.isPlaying || Read().stage == 99) return;
            try
            {
                Require(DateTime.UtcNow.Ticks < long.Parse(SessionState.GetString(Key + "Deadline", "0")), "PlayerInfo validation timed out at stage " + Read().stage + ".");
                EditorApplication.QueuePlayerLoopUpdate();
                var report = Read();
                if (report.stage == 0)
                {
                    flow = Object.FindObjectOfType<GlitterUIFlow>();
                    if (!flow || !flow.IsInitialized || flow.Session?.State == null) return;
                    var setup = ReadSetup();
                    Require(SamePath(flow.Session.Player.LoadedProfilePath, setup.profile) && SamePath(flow.Session.ProfileDirectory, setup.directory), "Session escaped the isolated profile; no actions were run.");
                    info = UIManager.Instance.GetUI<PlayerInfoUI>(); Require(info, "Flow did not open PlayerInfoUI."); infoId = info.GetInstanceID();
                    flow.Session.WalletChanged += WatchWallet;
                    flow.ShowHome(); report.stage = 1;
                }
                else if (report.stage == 1)
                {
                    var home = UIManager.Instance.GetUI<GlitterHomePanel>(); if (!home || !home.isOpen || !home.view.Ready) return;
                    CheckShared(); CheckNoHeader(home); CheckNormal();
                    flow.ShowGameplay(0); report.stage = 2;
                }
                else if (report.stage == 2)
                {
                    var gameplay = UIManager.Instance.GetUI<GlitterGameplayPanel>(); if (!gameplay || !gameplay.isOpen || gameplay.State == null) return;
                    CheckShared(); CheckNoHeader(gameplay); CheckNormal(); report.sharedHomeGameplay = true;
                    foreach (string key in new[] { "GlitterHomePanel", "GlitterGameplayPanel", "GlitterCompletionPanel" })
                    {
                        var prefab = Resources.Load<GameObject>("UI/Panel/" + key); Require(prefab, "Missing page prefab: " + key);
                        CheckNoHeader(prefab.GetComponent<GlitterUIPanel>());
                    }
                    report.noLegacyHeaders = true;
                    CheckToolFlows(report, gameplay);
                    report.stage = 3; waitUntil = EditorApplication.timeSinceStartup + .4;
                }
                else if (report.stage == 3)
                {
                    if (EditorApplication.timeSinceStartup < waitUntil) return;
                    CheckNormal(); Require(cancelledReceipts == 1, "Direct receipt Hide did not emit exactly one cancellation.");
                    var gameplay = UIManager.Instance.GetUI<GlitterGameplayPanel>();
                    Require(gameplay.InventoryMarker("magic") == flow.Session.CountTool("magic").ToString(), "Receipt cancellation left the gameplay inventory in its pending state.");
                    Require(!watchedReceipt.GetComponentInChildren<GlitterToolReceiptView>(true).Running, "The hidden receipt kept running.");
                    report.receiptDirectHideReleased = true;
                    watchedReceipt.Cancelled -= WatchReceiptCancelled; watchedReceipt = null;
                    CallFlow("OpenPurchase", "magic");
                    var purchase = UIManager.Instance.GetUI<GlitterToolPurchasePanel>();
                    Require(purchase && purchase.isOpen && purchase.GetComponentInChildren<GlitterEconomyView>(true).purchaseCard.gameObject.activeSelf,
                        "Reopening purchase left its card in receiving state.");
                    report.receiptReopenReady = true;
                    flow.ShowHome(); CheckShared(); CheckNormal(); flow.ShowGameplay(0);
                    PrepareCompletion(report); report.stage = 4;
                }
                else if (report.stage == 4)
                {
                    var completion = UIManager.Instance.GetUI<GlitterCompletionPanel>();
                    if (!completion || !completion.GetComponentInChildren<GlitterCompletionView>(true).Ready) return;
                    StartGoldCollection(completion); report.stage = 40;
                }
                else if (report.stage == 40)
                {
                    // Arrival particles intentionally advance once per real player frame.
                    if (!flightFinished) return;
                    CheckCollected();
                    if (lastObservedFrame != Time.frameCount) { lastObservedFrame = Time.frameCount; raisedFrames++; }
                    if (Time.frameCount - finishedFrame < 3 || raisedFrames < 3) return;
                    CheckGoldCollection(report);
                    report.collectionLayerPersisted = true; report.raisedFramesAfterCollection = raisedFrames;
                    flow.ShowGameplay(1); CheckShared(); CheckNormal(); report.nextGameplayNormal = true;
                    PrepareCompletion(report); report.stage = 5;
                }
                else if (report.stage == 5)
                {
                    var completion = UIManager.Instance.GetUI<GlitterCompletionPanel>();
                    if (!completion || !completion.GetComponentInChildren<GlitterCompletionView>(true).Ready) return;
                    BeginGold(completion); var flight = watchedGold.GetComponentInChildren<GlitterCompletionCoinFlight>(true);
                    flight.Tick(.84f);
                    Require(arrivedAmount > 0 && info.DisplayedCoins < flow.Session.Coins, "Cancellation fixture did not stop during partial collection.");
                    watchedGold.Hide(); report.stage = 6; waitUntil = EditorApplication.timeSinceStartup + .4;
                }
                else if (report.stage == 6)
                {
                    if (EditorApplication.timeSinceStartup < waitUntil) return;
                    CheckNormal(); Require(cancelledFlights == 1 && !flightFinished, "Direct gold Hide did not cancel exactly once without finishing.");
                    var flight = watchedGold.GetComponentInChildren<GlitterCompletionCoinFlight>(true);
                    int wallet = flow.Session.Coins; flight.Tick(10);
                    Require(!flight.Running && flight.AliveParticles == 0 && info.DisplayedCoins == wallet && flow.Session.Coins == wallet,
                        "Cancelled gold kept particles alive or changed the released wallet.");
                    Require(UIManager.Instance.GetUI<GlitterCompletionPanel>().GetComponentInChildren<GlitterCompletionView>(true).next.interactable,
                        "Cancelled gold left Completion controls collecting.");
                    report.goldDirectHideReleased = true; UnwatchGold();
                    flow.ShowHome(); CheckShared(); CheckNormal(); report.navigationNormal = true;
                    SaveProgress(report); Finish(true, ""); return;
                }
                SaveProgress(report);
            }
            catch (Exception error) { Finish(false, error.ToString()); }
        }

        static void CheckToolFlows(Report report, GlitterGameplayPanel gameplay)
        {
            int wallet = flow.Session.Coins;
            Require(flow.Session.GrantTool("hint", 1, true, flow.Session.Config.Price("hint")) != null, "Cannot create a real wallet event.");
            Require(info.DisplayedCoins == flow.Session.Coins && flow.Session.Coins < wallet && Read().walletEvents > 0, "WalletChanged did not update the shared display synchronously.");
            report.walletEventImmediate = true; CheckNormal();

            // Only this disposable session's offer price is changed, to exercise the real insufficient-funds gate.
            int price = flow.Session.Config.MagicWandCoinPrice; wallet = flow.Session.Coins;
            try
            {
                flow.Session.Config.MagicWandCoinPrice = wallet + 1; CallFlow("BuyTool", "magic");
                Require(flow.Session.Coins == wallet && flow.Session.CountTool("magic") == 0, "A failed purchase changed the wallet or inventory.");
                CheckNormal(); var failedReceipt = UIManager.Instance.GetUI<GlitterToolReceiptPanel>();
                Require(!failedReceipt || !failedReceipt.isOpen, "A failed purchase opened a receipt."); report.failedStayedNormal = true;
            }
            finally { flow.Session.Config.MagicWandCoinPrice = price; }

            wallet = flow.Session.Coins; CallFlow("BuyTool", "bomb");
            var receipt = UIManager.Instance.GetUI<GlitterToolReceiptPanel>(); var view = receipt.GetComponentInChildren<GlitterToolReceiptView>(true);
            Require(flow.Session.Coins == wallet - flow.Session.Config.Price("bomb") && flow.Session.CountTool("bomb") == flow.Session.Config.Reward("bomb"), "BuyTool did not use the real purchase rules.");
            CheckRaised(); report.purchaseRaised = true; view.Tick(1.29f); CheckRaised(); view.Tick(.2f); CheckNormal();
            Require(!view.Running && !receipt.isOpen, "Receipt completion did not close its animation."); report.purchaseFinished = true;

            int seed = Array.FindIndex(flow.Session.State.Board.Groups, group => group >= 0);
            long token = flow.Session.BeginHint(seed); Require(token != 0 && flow.Session.CommitHint(token), "Cannot consume the fixture hint through the normal use case.");
            wallet = flow.Session.Coins; CallFlow("FreeTool", "hint"); receipt = UIManager.Instance.GetUI<GlitterToolReceiptPanel>(); view = receipt.GetComponentInChildren<GlitterToolReceiptView>(true);
            Require(view.Running && flow.Session.Coins == wallet && flow.Session.CountTool("hint") == flow.Session.Config.Reward("hint"), "FreeTool did not create a real free grant.");
            CheckNormal(); view.Tick(2); CheckNormal(); report.freeStayedNormal = true;

            CallFlow("OpenPurchase", "magic"); var purchase = UIManager.Instance.GetUI<GlitterToolPurchasePanel>();
            Require(purchase && purchase.isOpen, "The real purchase route did not open."); purchase.OnBuy();
            receipt = UIManager.Instance.GetUI<GlitterToolReceiptPanel>(); view = receipt.GetComponentInChildren<GlitterToolReceiptView>(true);
            CheckRaised(); Require(!purchase.GetComponentInChildren<GlitterEconomyView>(true).purchaseCard.gameObject.activeSelf, "Purchased receipt did not enter receiving state.");
            watchedReceipt = receipt; cancelledReceipts = 0; receipt.Cancelled += WatchReceiptCancelled;
            view.Tick(.6f); receipt.Hide();
        }

        static void PrepareCompletion(Report report)
        {
            int before = flow.Session.Coins; CallFlow("OnCompletionStarted");
            Require(!info.isOpen && !info.gameObject.activeInHierarchy && info.HoldingCoins && info.DisplayedCoins == before,
                "Completion start did not hide the HUD and freeze the displayed wallet.");
            var state = flow.Session.State;
            for (int i = 0; i < state.Board.Groups.Length; i++) if (state.CanFill(i)) { state.Commit(i); state.Arrive(i); }
            var data = flow.Session.FinalizeCompletion();
            Require(data != null && data.Receipt != null && !data.Receipt.settled && flow.Session.Coins == before + data.Receipt.@base,
                "The completion fixture did not award a real unsettled receipt.");
            Require(info.HoldingCoins && info.DisplayedCoins == before, "Finalization WalletChanged exposed the reward before its flight."); report.frozenBeforeFinalize = true;
            CallFlow("ShowCompletion", data); CheckShared(); CheckNoHeader(UIManager.Instance.GetUI<GlitterCompletionPanel>());
            Require(!info.isOpen && !info.gameObject.activeInHierarchy && info.HoldingCoins && info.DisplayedCoins == before && info.goldCanvas.sortingOrder == 610,
                "Completion did not keep its held HUD hidden before collection.");
            report.preparedCompletion = report.completionHudHidden = true;
        }

        static void BeginGold(GlitterCompletionPanel completion)
        {
            arrivalStart = info.DisplayedCoins; arrivedAmount = arrivalCount = cancelledFlights = 0; flightFinished = false;
            completion.OnContinue(); watchedGold = UIManager.Instance.GetUI<GlitterGoldFlightPanel>();
            Require(watchedGold && watchedGold.isOpen, "Completion Continue did not collect its real reward.");
            watchedGold.Arrived += WatchGoldArrived; watchedGold.Finished += WatchGoldFinished; watchedGold.Cancelled += WatchGoldCancelled;
            CheckRaised(); Require(info.HoldingCoins, "Beginning collection released the held balance early.");
        }
        static void StartGoldCollection(GlitterCompletionPanel completion)
        {
            collectionWallet = flow.Session.Coins; BeginGold(completion); var flight = watchedGold.GetComponentInChildren<GlitterCompletionCoinFlight>(true);
            flight.Tick(.81f); Require(arrivedAmount == 0 && info.DisplayedCoins == arrivalStart, "Coins changed before the first visual arrival.");
            flight.Tick(.03f); Require(arrivedAmount > 0 && info.DisplayedCoins == arrivalStart + arrivedAmount, "The first arrival did not update the held display.");
            CheckRaised();
        }
        static void CheckGoldCollection(Report report)
        {
            Require(flightFinished && cancelledFlights == 0 && arrivalCount == Math.Min(10, collectionWallet - arrivalStart) && arrivedAmount == collectionWallet - arrivalStart,
                "Collection did not finish with exactly the visual arrivals' total.");
            Require(flow.Session.Coins == collectionWallet, "The visual collection awarded wallet coins a second time."); CheckCollected();
            report.arrivals = arrivalCount; report.arrivedAmount = arrivedAmount; report.arrivalDrivenBalance = report.collectionFinished = true; UnwatchGold();
        }
        static void WatchGoldArrived(string id, int amount)
        {
            arrivalCount++; arrivedAmount += amount;
            Require(info.HoldingCoins && info.DisplayedCoins == arrivalStart + arrivedAmount, "An arrival did not add exactly its amount to the held display.");
        }
        static void WatchGoldFinished(string id)
        {
            flightFinished = true; finishedFrame = Time.frameCount; lastObservedFrame = -1; raisedFrames = 0;
            // Keep the real finished state visible for several frames before explicitly leaving Completion.
            flow.StopAllCoroutines();
        }
        static void WatchGoldCancelled(string id) => cancelledFlights++;
        static void WatchReceiptCancelled(string id) => cancelledReceipts++;
        static void WatchWallet(int wallet) { var report = Read(); report.walletEvents++; Save(report); }
        static void SaveProgress(Report report)
        {
            var live = Read(); report.walletEvents = live.walletEvents; report.loggedErrors = live.loggedErrors; Save(report);
        }
        static void UnwatchGold()
        {
            if (watchedGold) { watchedGold.Arrived -= WatchGoldArrived; watchedGold.Finished -= WatchGoldFinished; watchedGold.Cancelled -= WatchGoldCancelled; }
            watchedGold = null;
        }
        static void CheckShared()
        {
            var instances = Object.FindObjectsOfType<PlayerInfoUI>(true).Where(panel => panel.gameObject.scene == flow.gameObject.scene).ToArray();
            Require(instances.Length == 1 && instances[0].GetInstanceID() == infoId && UIManager.Instance.GetUI<PlayerInfoUI>() == info,
                "Page navigation created another PlayerInfoUI.");
            Require(info.uIPanelLayer == UIPanelLayer.PlayerInfoUI && info.transform.parent == UIManager.Instance.PlayerInfoUI,
                "The shared wallet is not on PlayerInfoUI's framework layer.");
            bool beforeCollection = flow.CurrentPage == "Completion" && info.HoldingCoins && !info.GoldRaised;
            Require(beforeCollection ? !info.isOpen && !info.gameObject.activeInHierarchy : info.isOpen && info.gameObject.activeInHierarchy,
                "The shared wallet visibility does not match the page's collection state: " + flow.CurrentPage);
            var point = flow.CurrentPage == "Home" ? info.point1 : info.point2;
            Require(point && info.balance.transform.parent == point,
                "The shared wallet is not under the page's configured point: " + flow.CurrentPage);
            Require(info.balance.transform.localPosition == Vector3.zero,
                "The shared wallet did not reset its local position at the configured point: " + flow.CurrentPage);
        }
        static void CheckNoHeader(GlitterUIPanel panel)
        {
            Require(panel && panel.GetComponentsInChildren<GlitterCompletionCoinBalance>(true).Length == 0,
                "A page still owns a local coin balance: " + (panel ? panel.name : "missing prefab"));
            Require(!panel.GetComponentsInChildren<Transform>(true).Any(node => node.name == "CoinBalance" || node.name == "CoinBalanceDisplay" || node.name == "CompletionCoinBalance"),
                "A page still contains an old coin header: " + panel.name);
        }
        static void CheckRaised() => Require(info.isOpen && info.gameObject.activeInHierarchy && info.GoldRaised && info.goldCanvas && info.goldCanvas.overrideSorting && info.goldCanvas.sortingOrder == 750,
            "Active coin use/collection did not show the HUD with its wallet canvas at 750.");
        static void CheckCollected()
        {
            Require(flow.CurrentPage == "Completion", "Completion navigated before its finished HUD could be observed.");
            CheckRaised(); Require(!info.HoldingCoins && info.DisplayedCoins == flow.Session.Coins,
                "Finished collection did not release its hold and retain the real wallet at 750.");
        }
        static void CheckNormal() => Require(!info.GoldRaised && !info.HoldingCoins && info.goldCanvas && info.goldCanvas.overrideSorting && info.goldCanvas.sortingOrder == 610 && info.DisplayedCoins == flow.Session.Coins,
            "The shared wallet did not release its hold and restore 610 with the real balance.");
        static void CallFlow(string name, params object[] arguments)
        {
            // Fixture access to business routes; button binding remains ordinary explicit C# listeners.
            var method = typeof(GlitterUIFlow).GetMethod(name, BindingFlags.Instance | BindingFlags.NonPublic);
            Require(method != null, "Missing flow route: " + name);
            try { method.Invoke(flow, arguments); }
            catch (TargetInvocationException error) { throw error.InnerException ?? error; }
        }

        static void Finish(bool passed, string error)
        {
            if (!Active) return;
            var report = Read(); report.completed = passed; report.error = error; report.stage = 99; Save(report);
            UnwatchGold(); if (watchedReceipt) watchedReceipt.Cancelled -= WatchReceiptCancelled; watchedReceipt = null;
            if (flow && flow.Session != null) flow.Session.WalletChanged -= WatchWallet;
            if (EditorApplication.isPlayingOrWillChangePlaymode) EditorApplication.isPlaying = false;
        }
        static void CaptureLog(string message, string stack, LogType type)
        {
            if (!Active || (type != LogType.Error && type != LogType.Exception && type != LogType.Assert)) return;
            var report = Read(); report.loggedErrors.Add(message); Save(report);
        }
        static void Restore()
        {
            if (!Active || restoring || EditorApplication.isPlayingOrWillChangePlaymode) return;
            restoring = true; var setup = ReadSetup(); var report = Read();
            try { EditorSceneManager.RestoreSceneManagerSetup(setup.scenes.Select(scene => new SceneSetup { path = scene.path, isLoaded = scene.isLoaded, isActive = scene.isActive }).ToArray()); }
            catch (Exception error) { report.restorationError += "Scenes: " + error; }
            try { if (setup.previousProfile == Unset) SessionState.EraseString(ProfileKey); else SessionState.SetString(ProfileKey, setup.previousProfile); }
            catch (Exception error) { report.restorationError += "\nProfile: " + error; }
            try { if (setup.previousCampaign == int.MinValue) SessionState.EraseInt(CampaignKey); else SessionState.SetInt(CampaignKey, setup.previousCampaign); }
            catch (Exception error) { report.restorationError += "\nCampaign: " + error; }
            try { EditorSceneManager.playModeStartScene = string.IsNullOrEmpty(setup.playStartScene) ? null : AssetDatabase.LoadAssetAtPath<SceneAsset>(setup.playStartScene); EditorApplication.isPaused = setup.paused; }
            catch (Exception error) { report.restorationError += "\nEditor state: " + error; }
            try { DeleteFixture(setup.directory); }
            catch (Exception error) { report.restorationError += "\nFixture cleanup: " + error; }
            report.profileRestored = SessionState.GetString(ProfileKey, Unset) == setup.previousProfile && SessionState.GetInt(CampaignKey, int.MinValue) == setup.previousCampaign;
            report.loggedErrors = Read().loggedErrors;
            report.passed = report.completed && report.profileRestored && report.restorationError.Length == 0 && report.loggedErrors.Count == 0;
            try { Directory.CreateDirectory(Path.GetDirectoryName(ReportPath)); File.WriteAllText(ReportPath, JsonUtility.ToJson(report, true)); }
            finally
            {
                SessionState.EraseString(Key + "Setup"); SessionState.EraseString(Key + "Report"); SessionState.EraseString(Key + "Deadline");
                restoring = false; flow = null; info = null; watchedReceipt = null; watchedGold = null;
            }
            if (report.passed) Debug.Log("[PlayerInfo] Passed: " + ReportPath);
            else Debug.LogError("[PlayerInfo] Failed: " + report.error + " " + report.restorationError + " " + ReportPath);
        }
        static string TemporaryRoot() => Path.GetFullPath(Path.Combine(Path.GetTempPath(), "GlitterPlayerInfoValidation"));
        static bool SamePath(string a, string b) => !string.IsNullOrEmpty(a) && !string.IsNullOrEmpty(b) && string.Equals(Path.GetFullPath(a), Path.GetFullPath(b), StringComparison.OrdinalIgnoreCase);
        static void DeleteFixture(string path)
        {
            string directory = Path.GetFullPath(path);
            Require(SamePath(Path.GetDirectoryName(directory), TemporaryRoot()) && Guid.TryParseExact(Path.GetFileName(directory), "N", out _), "Temporary cleanup escaped the validation GUID directory.");
            if (Directory.Exists(directory)) Directory.Delete(directory, true);
        }
    }
}
