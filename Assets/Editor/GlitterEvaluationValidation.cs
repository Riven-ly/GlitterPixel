using System;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace GlitterPixel.Editor
{
    /// <summary>Checks the imported rating flow in disposable preview sessions and restores its shared preference.</summary>
    [InitializeOnLoad]
    public static class GlitterEvaluationValidation
    {
        const string Key = "GlitterPixel.EvaluationValidation.", Profile = "GlitterPixel17PreviewSave", Unset = "__UNSET__";
        const string ConsoleActive = "GlitterPixel.OwnedConsole.Active";
        const string ReportPath = "work/glitter-pixel/verification/evaluation-runtime.json";
        [Serializable] sealed class Report
        {
            public bool passed, prefabValid, languagesValid, designResolutionValid, firstFourSkipped,
                interstitialGate, fifthShown, markedOnOpen, blocksInput, starsWork, closeRestoresInput,
                repeatedFifthSkipped, sixthSkipped, reloadSkipped, profileRestored, preferenceRestored;
            public int stage, visit;
            public string profilePath = "", error = "";
        }
        static GlitterUIFlow flow;
        static int frame = -1;
        static bool Active => SessionState.GetBool(Key + "Active", false);
        static Report Read() => JsonUtility.FromJson<Report>(SessionState.GetString(Key + "Report", JsonUtility.ToJson(new Report())));
        static void Save(Report report) => SessionState.SetString(Key + "Report", JsonUtility.ToJson(report));
        static void Require(bool condition, string message) { if (!condition) throw new InvalidOperationException(message); }
        static EvaluationGamePanel Rating() => Object.FindObjectsOfType<EvaluationGamePanel>(true).FirstOrDefault();
        static bool RatingVisible() { var panel = Rating(); return panel && panel.isOpen && panel.isActiveAndEnabled; }

        static GlitterEvaluationValidation()
        {
            EditorApplication.update += Tick;
            EditorApplication.playModeStateChanged += OnPlayState;
            EditorApplication.delayCall += ResumeEdit;
        }

        [MenuItem("Glitter Pixel/Verification/Sync CSharp solution")]
        public static void SyncSolution()
        {
            Unity.CodeEditor.CodeEditor.CurrentEditor.SyncAll();
            Debug.Log("[Glitter Pixel] CSharp solution synchronized.");
        }

        [MenuItem("Glitter Pixel/Verification/Fifth-level rating (isolated profile)")]
        public static void Run()
        {
            Require(!EditorApplication.isPlayingOrWillChangePlaymode && !EditorApplication.isCompiling, "Start from stable Edit mode.");
            Require(!Active && !SessionState.GetBool(ConsoleActive, false) &&
                !SessionState.GetBool("GlitterPixel.DebugCompleteValidation.Active", false) &&
                !SessionState.GetBool("GlitterPixel.ToolStateValidation.Active", false) &&
                !SessionState.GetBool("GlitterPixel.UnifiedLevelValidation.Active", false) &&
                SessionState.GetString("GlitterPixel.PlayerInfoValidation.Setup", "").Length == 0 &&
                SessionState.GetString("GlitterPixel.OwnedUIValidation.Setup", "").Length == 0, "Another isolated preview is active.");
            var manager = Object.FindObjectOfType<GlitterGameManager>();
            Require(manager && manager.gameObject.scene.path == "Assets/GlitterPixel/Scenes/GlitterPixel.unity", "Open the GlitterPixel scene first; no scene was changed.");
            var report = new Report(); ValidatePrefab(report);
            SessionState.SetString(Key + "Profile", SessionState.GetString(Profile, Unset));
            SessionState.SetBool(Key + "Paused", EditorApplication.isPaused);
            SessionState.SetBool(Key + "HadPreference", PlayerPrefs.HasKey(EvaluationGamePanel.ShownPreferenceKey));
            SessionState.SetString(Key + "Preference", PlayerPrefs.GetString(EvaluationGamePanel.ShownPreferenceKey, ""));
            SessionState.SetString(Key + "Deadline", DateTime.UtcNow.AddSeconds(180).Ticks.ToString());
            SessionState.SetBool(Key + "Active", true); Save(report);
            try
            {
                PlayerPrefs.DeleteKey(EvaluationGamePanel.ShownPreferenceKey); PlayerPrefs.Save();
                // Start beyond tutorials, then explicitly enter levels one through six below.
                GlitterConsolePreview.Start(6, "gem");
            }
            catch (Exception error) { Finish(false, error.ToString()); if (!EditorApplication.isPlayingOrWillChangePlaymode) Restore(); }
        }

        static void ValidatePrefab(Report report)
        {
            var prefab = Resources.Load<GameObject>("UI/Panel/EvaluationGamePanel");
            Require(prefab, "The rating prefab is missing.");
            Require(prefab.GetComponentsInChildren<Component>(true).All(component => component), "The rating prefab has a missing script.");
            var panel = prefab.GetComponent<EvaluationGamePanel>();
            Require(panel && panel.bg1 && panel.bg2 && panel.starObj1 && panel.starObj2 && panel.starObj3 && panel.starObj4 && panel.starObj5,
                "The rating prefab has missing content references.");
            var buttons = new[] { panel.btn1, panel.btn2, panel.btn3, panel.btn4, panel.star1, panel.star2, panel.star3, panel.star4, panel.star5 };
            Require(buttons.All(button => button) && buttons.Distinct().Count() == 9, "The nine rating controls must have direct, distinct references.");
            Require(prefab.GetComponentsInChildren<Button>(true).All(button => button.onClick.GetPersistentEventCount() == 0), "The rating prefab has a persistent button action.");
            Require(panel.BlocksGameplayInput && (panel.uIPanelLayer == UIPanelLayer.Layer1 || panel.uIPanelLayer == UIPanelLayer.Layer2), "The rating prefab is not a blocking overlay.");
            var root = prefab.GetComponent<RectTransform>();
            Require(root && root.anchorMin == Vector2.zero && root.anchorMax == Vector2.one && root.sizeDelta == Vector2.zero,
                "The rating shade must stretch to the 1080 x 1920 UI canvas.");
            foreach (var label in prefab.GetComponentsInChildren<MultilingualText>(true))
                Require(!string.IsNullOrEmpty(label.key) && EnglishLanguageConfig.currentTexts.ContainsKey(label.key), "Missing English rating key: " + label.key);
            foreach (string key in new[] { "EvaluationGamePanel_btn4", "EvaluationGamePanel_title3", "EvaluationGamePanel_title3Ex" })
                Require(IndonesianLanguageConfig.currentTexts.ContainsKey(key) && PortugueseLanguageConfig.currentTexts.ContainsKey(key), "Missing visible rating translation: " + key);
            report.prefabValid = report.languagesValid = true;
        }

        static void OnPlayState(PlayModeStateChange state)
        {
            if (!Active) return;
            if (state == PlayModeStateChange.EnteredPlayMode) { flow = null; frame = -1; EditorApplication.isPaused = false; }
            if (state == PlayModeStateChange.ExitingPlayMode && Read().stage != 99 && Read().stage != 50)
                Finish(false, "Play exited before rating validation completed.");
            if (state == PlayModeStateChange.EnteredEditMode) EditorApplication.delayCall += ResumeEdit;
        }
        static void ResumeEdit()
        {
            if (!Active || EditorApplication.isPlayingOrWillChangePlaymode) return;
            if (Read().stage != 50) { Restore(); return; }
            try
            {
                Require(EvaluationGamePanel.HasBeenShown, "The shown preference did not survive the first preview exit.");
                var report = Read(); report.stage = 60; Save(report);
                GlitterConsolePreview.Start(6, "gem");
            }
            catch (Exception error) { Finish(false, error.ToString()); if (!EditorApplication.isPlayingOrWillChangePlaymode) Restore(); }
        }
        static void CheckIsolated(Report report)
        {
            Require(SessionState.GetBool(ConsoleActive, false) && flow.Session.Player.LoadedProfilePath == SessionState.GetString(Profile, Unset),
                "Session escaped the isolated preview profile; no actions were run.");
            report.profilePath = flow.Session.Player.LoadedProfilePath;
        }
        static void Tick()
        {
            if (!Active || !EditorApplication.isPlaying || Read().stage == 99) return;
            try
            {
                Require(DateTime.UtcNow.Ticks < long.Parse(SessionState.GetString(Key + "Deadline", "0")), "Rating validation timed out at stage " + Read().stage + ".");
                EditorApplication.QueuePlayerLoopUpdate(); if (frame == Time.frameCount) return; frame = Time.frameCount;
                var report = Read();
                if (report.stage == 0 || report.stage == 60)
                {
                    flow = Object.FindObjectOfType<GlitterUIFlow>(); if (!flow || !flow.IsInitialized || flow.Session?.State == null) return;
                    CheckIsolated(report);
                    var scaler = flow.Canvas.GetComponent<CanvasScaler>();
                    Require(scaler && scaler.referenceResolution == new Vector2(1080, 1920), "The UI canvas does not use the 1080 x 1920 design resolution.");
                    report.designResolutionValid = true;
                    if (report.stage == 60)
                    {
                        Require(EvaluationGamePanel.HasBeenShown, "The shown preference was lost after preview reload.");
                        flow.ShowGameplay(4);
                        Require(!RatingVisible(), "Level five reopened the rating after preview reload.");
                        report.reloadSkipped = true; Save(report); Finish(true, ""); return;
                    }
                    Require(!EvaluationGamePanel.HasBeenShown, "The empty rating fixture was not applied.");
                    report.stage = 1;
                }
                else if (report.stage == 1)
                {
                    flow.ShowGameplay(report.visit);
                    Require(!RatingVisible() && !EvaluationGamePanel.HasBeenShown, "Rating appeared before level five: " + (report.visit + 1));
                    CheckInterstitialGate();
                    if (++report.visit == 4) { report.firstFourSkipped = report.interstitialGate = true; report.stage = 2; }
                }
                else if (report.stage == 2)
                {
                    flow.ShowGameplay(4); var panel = Rating();
                    Require(RatingVisible() && flow.Session.LevelIndex == 4 && flow.CurrentPage == "Gameplay", "Rating did not appear at the start of level five.");
                    Require(EvaluationGamePanel.HasBeenShown && !string.IsNullOrEmpty(PlayerPrefs.GetString(EvaluationGamePanel.ShownPreferenceKey, "")), "The shown marker was not set immediately on display.");
                    Require(flow.BlocksGameplayInput && flow.Session.InputBlocked, "Rating did not block gameplay input.");
                    report.fifthShown = report.markedOnOpen = report.blocksInput = true;
                    var buttons = new[] { panel.star1, panel.star2, panel.star3, panel.star4, panel.star5 };
                    var stars = new[] { panel.starObj1, panel.starObj2, panel.starObj3, panel.starObj4, panel.starObj5 };
                    for (int i = 0; i < buttons.Length; i++)
                    {
                        buttons[i].onClick.Invoke();
                        Require(panel.SelectedStars == i + 1 && stars.Select((star, index) => star.activeSelf == (index <= i)).All(value => value), "Rating star button did not update its selection: " + (i + 1));
                    }
                    report.starsWork = true;
                    panel.btn3.onClick.Invoke(); report.stage = 3;
                }
                else if (report.stage == 3)
                {
                    if (RatingVisible()) return;
                    Require(!flow.BlocksGameplayInput && !flow.Session.InputBlocked, "Closing rating left gameplay blocked.");
                    Require(!UIManager.Instance.uiMask.gameObject.activeInHierarchy, "Closing rating left the UI mask active.");
                    Require(EvaluationGamePanel.HasBeenShown, "Closing rating cleared its shown marker.");
                    Require(AdManager.Instance && AdManager.Instance.insertClickCoolingTime == 0f && AdManager.Instance.insertTimer > 0f,
                        "Closing rating did not reset the interstitial timer.");
                    report.closeRestoresInput = true; flow.ShowGameplay(4);
                    Require(!RatingVisible(), "Reentering level five reopened rating.");
                    report.repeatedFifthSkipped = true; report.stage = 4;
                }
                else if (report.stage == 4)
                {
                    flow.ShowGameplay(5); Require(!RatingVisible() && EvaluationGamePanel.HasBeenShown, "Level six reopened rating.");
                    report.sixthSkipped = true; report.stage = 50; Save(report);
                    EditorApplication.isPlaying = false; return;
                }
                Save(report);
            }
            catch (Exception error) { Finish(false, error.ToString()); }
        }
        static void CheckInterstitialGate()
        {
            var ad = AdManager.Instance; Require(ad && AdManager.inter_enable, "The ad gate fixture requires an initialized, enabled AdManager.");
            var field = typeof(AdManager).GetField("interstitialTriggerCount", BindingFlags.Instance | BindingFlags.NonPublic);
            Require(field != null, "The interstitial request counter is missing.");
            int count = (int)field.GetValue(ad); float cooldown = ad.insertClickCoolingTime, timer = ad.insertTimer;
            for (int i = 0; i < 6; i++) ad.OnClickInterstitialAd("EvaluationValidation_BeforeRating", i % 2 == 0);
            Require((int)field.GetValue(ad) == count && ad.insertClickCoolingTime == cooldown && ad.insertTimer == timer,
                "Interstitial calls before rating changed the trigger count or timers.");
        }
        static void Finish(bool passed, string error)
        {
            var report = Read(); report.passed = passed; report.error = error; report.stage = 99; Save(report);
            if (EditorApplication.isPlayingOrWillChangePlaymode) EditorApplication.isPlaying = false;
        }
        static void Restore()
        {
            if (!Active || EditorApplication.isPlayingOrWillChangePlaymode) return;
            var report = Read();
            bool hadPreference = SessionState.GetBool(Key + "HadPreference", false);
            string previousPreference = SessionState.GetString(Key + "Preference", "");
            if (hadPreference) PlayerPrefs.SetString(EvaluationGamePanel.ShownPreferenceKey, previousPreference);
            else PlayerPrefs.DeleteKey(EvaluationGamePanel.ShownPreferenceKey);
            PlayerPrefs.Save();
            report.preferenceRestored = PlayerPrefs.HasKey(EvaluationGamePanel.ShownPreferenceKey) == hadPreference &&
                (!hadPreference || PlayerPrefs.GetString(EvaluationGamePanel.ShownPreferenceKey, "") == previousPreference);
            string previousProfile = SessionState.GetString(Key + "Profile", Unset);
            // Also recover a preview whose startup threw before a play-mode transition could restore it.
            if (SessionState.GetBool(ConsoleActive, false))
            {
                if (previousProfile == Unset) SessionState.EraseString(Profile); else SessionState.SetString(Profile, previousProfile);
                SessionState.EraseBool(ConsoleActive); SessionState.EraseString("GlitterPixel.OwnedConsole.PreviousProfile");
            }
            report.profileRestored = !SessionState.GetBool(ConsoleActive, false) && SessionState.GetString(Profile, Unset) == previousProfile;
            report.passed &= report.preferenceRestored && report.profileRestored;
            EditorApplication.isPaused = SessionState.GetBool(Key + "Paused", false);
            Directory.CreateDirectory(Path.GetDirectoryName(ReportPath)); File.WriteAllText(ReportPath, JsonUtility.ToJson(report, true));
            SessionState.EraseBool(Key + "Active"); SessionState.EraseBool(Key + "Paused"); SessionState.EraseBool(Key + "HadPreference");
            SessionState.EraseString(Key + "Report"); SessionState.EraseString(Key + "Deadline"); SessionState.EraseString(Key + "Profile"); SessionState.EraseString(Key + "Preference"); flow = null;
            if (report.passed) Debug.Log("[Evaluation] Passed: " + ReportPath); else Debug.LogError("[Evaluation] Failed: " + report.error + " " + ReportPath);
        }
    }
}
