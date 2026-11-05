using System;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace GlitterPixel.Editor
{
    [InitializeOnLoad]
    public static class GlitterDebugCompleteValidation
    {
        const string Key = "GlitterPixel.DebugCompleteValidation.", Profile = "GlitterPixel17PreviewSave", Campaign = "GlitterPixel18PreviewGroup", Unset = "__UNSET__";
        const string ReportPath = "work/glitter-pixel/verification/debug-complete-runtime.json";
        static readonly string[] Skins = { "gem", "yarn", "shimmer" };
        [Serializable] sealed class Report
        {
            public bool passed, tutorialEntry, pendingEntry, transitionHudHidden, completionHudHidden, profileRestored;
            public int stage, caseIndex, completedCases, walletBefore, hintsBefore, bombsBefore, magicBefore;
            public string profilePath = "", error = "";
        }
        static GlitterUIFlow flow;
        static GlitterGameplayPanel panel;
        static int frame = -1;
        static bool Active => SessionState.GetBool(Key + "Active", false);
        static Report Read() => JsonUtility.FromJson<Report>(SessionState.GetString(Key + "Report", JsonUtility.ToJson(new Report())));
        static void Save(Report report) => SessionState.SetString(Key + "Report", JsonUtility.ToJson(report));
        static void Require(bool condition, string message) { if (!condition) throw new InvalidOperationException(message); }

        static GlitterDebugCompleteValidation()
        {
            EditorApplication.update += Tick; EditorApplication.playModeStateChanged += OnPlayState;
            EditorApplication.delayCall += () => { if (Active && !EditorApplication.isPlayingOrWillChangePlaymode) Restore(); };
        }
        [MenuItem("Glitter Pixel/Verification/Editor complete current level (isolated profile)")]
        public static void Run()
        {
            Require(!EditorApplication.isPlayingOrWillChangePlaymode && !EditorApplication.isCompiling, "Start from stable Edit mode.");
            Require(!Active && !SessionState.GetBool("GlitterPixel.OwnedConsole.Active", false) &&
                !SessionState.GetBool("GlitterPixel.ToolStateValidation.Active", false) &&
                SessionState.GetString("GlitterPixel.PlayerInfoValidation.Setup", "").Length == 0 &&
                SessionState.GetString("GlitterPixel.OwnedUIValidation.Setup", "").Length == 0, "Another isolated preview is active.");
            SessionState.SetString(Key + "Profile", SessionState.GetString(Profile, Unset));
            SessionState.SetInt(Key + "Campaign", SessionState.GetInt(Campaign, int.MinValue));
            SessionState.SetBool(Key + "Paused", EditorApplication.isPaused);
            SessionState.SetString(Key + "Deadline", DateTime.UtcNow.AddSeconds(150).Ticks.ToString());
            SessionState.SetBool(Key + "Active", true); Save(new Report());
            try { GlitterConsolePreview.Start(1, 1, "gem"); }
            catch (Exception error) { Finish(false, error.ToString()); if (!EditorApplication.isPlayingOrWillChangePlaymode) Restore(); }
        }
        static void OnPlayState(PlayModeStateChange state)
        {
            if (!Active) return;
            if (state == PlayModeStateChange.EnteredPlayMode) { frame = -1; EditorApplication.isPaused = false; }
            if (state == PlayModeStateChange.ExitingPlayMode && Read().stage != 99) Finish(false, "Play exited before validation completed.");
            if (state == PlayModeStateChange.EnteredEditMode) EditorApplication.delayCall += Restore;
        }
        static void Tick()
        {
            if (!Active || !EditorApplication.isPlaying || Read().stage == 99) return;
            try
            {
                Require(DateTime.UtcNow.Ticks < long.Parse(SessionState.GetString(Key + "Deadline", "0")), "Debug-complete validation timed out at stage " + Read().stage + ".");
                EditorApplication.QueuePlayerLoopUpdate(); if (frame == Time.frameCount) return; frame = Time.frameCount;
                var report = Read();
                if (report.stage == 0)
                {
                    flow = UnityEngine.Object.FindObjectOfType<GlitterUIFlow>(); if (!flow || !flow.IsInitialized || flow.Session?.State == null) return;
                    Require(SessionState.GetBool("GlitterPixel.OwnedConsole.Active", false), "The isolated preview is not active.");
                    report.profilePath = flow.Session.Player.LoadedProfilePath;
                    Require(report.profilePath == SessionState.GetString(Profile, Unset), "Session is not using the isolated profile; no actions were run.");
                    Require(flow.CurrentPage == "Gameplay" && flow.Session.LevelIndex == 0, "The first tutorial did not open Gameplay level 1."); report.stage = 1;
                }
                else if (report.stage == 1)
                {
                    panel = UIManager.Instance.GetUI<GlitterGameplayPanel>();
                    if (!panel || !panel.isOpen || panel.State == null || !panel.CanDebugCompleteLevel) return;
                    Require(flow.Session.Skin == Skins[report.caseIndex] && panel.LevelIndex == report.caseIndex, "Wrong skin or level for the debug-complete fixture.");
                    if (report.caseIndex == 0)
                    {
                        Require(!flow.Session.Tutorials.Read(GlitterTutorialFlag.TutorialDone) && panel.GesturesBlocked, "The gem fixture is not inside the first-level tutorial."); report.tutorialEntry = true;
                    }
                    else
                    {
                        int seed = Array.FindIndex(flow.Session.State.Board.Groups, group => group >= 0);
                        GlitterFillCommitted pending = null; Action<GlitterFillCommitted> capture = value => pending = value;
                        flow.Session.FillCommitted += capture;
                        bool paused = flow.Session.Paused;
                        try
                        {
                            flow.Session.SetPaused(false);
                            flow.Session.SelectGroup(flow.Session.State.Board.Groups[seed], true);
                            Require(flow.Session.TryFill(seed, "", 9190 + report.caseIndex), "Cannot create a real pending fill: blocked=" + flow.Session.InputBlocked + ", canFill=" + panel.State.CanFill(seed) + ", selected=" + flow.Session.Selected);
                        }
                        finally { flow.Session.SetPaused(paused); flow.Session.FillCommitted -= capture; }
                        Require(pending != null && pending.Targets.Length > 0 && panel.State.Count > panel.State.Visible && !panel.State.Complete, "The fill fixture has no pending visual arrivals."); report.pendingEntry = true;
                    }
                    report.walletBefore = flow.Session.Coins; report.hintsBefore = flow.Session.CountTool("hint");
                    report.bombsBefore = flow.Session.CountTool("bomb"); report.magicBefore = flow.Session.CountTool("magic");
                    Require(panel.DebugCompleteLevel(), "The public debug-complete action was rejected.");
                    Require(panel.State.Complete && panel.State.Count == panel.State.Board.Total && panel.State.Visible == panel.State.Board.Total && panel.Completing, "Debug completion did not settle every cell and start normal completion.");
                    Require(!panel.CanDebugCompleteLevel && !panel.DebugCompleteLevel(), "A repeated debug-complete click was accepted.");
                    var info = UIManager.Instance.GetUI<PlayerInfoUI>();
                    Require(info && !info.isOpen && !info.gameObject.activeInHierarchy && info.HoldingCoins,
                        "The completed-board transition did not hide and hold PlayerInfoUI."); report.transitionHudHidden = true;
                    CheckStock(report); report.stage = 2;
                }
                else if (report.stage == 2)
                {
                    var info = UIManager.Instance.GetUI<PlayerInfoUI>();
                    Require(info && !info.isOpen && !info.gameObject.activeInHierarchy && info.HoldingCoins,
                        "PlayerInfoUI became visible before completion coin collection.");
                    if (flow.CurrentPage != "Completion") return;
                    var completion = UIManager.Instance.GetUI<GlitterCompletionPanel>(); if (!completion || !completion.isOpen) return;
                    int reward = flow.Session.CurrentLevel.IsHard ? flow.Session.Config.HardLevelCoinReward : flow.Session.Config.NormalLevelCoinReward;
                    Require(flow.Session.Coins == report.walletBefore + reward, "Normal completion did not award exactly one level reward."); CheckStock(report);
                    var data = flow.Session.FinalizeCompletion(); int wallet = flow.Session.Coins;
                    Require(data != null && data.Receipt != null && !data.Receipt.settled && data.Receipt.@base == reward &&
                        ReferenceEquals(data, flow.Session.FinalizeCompletion()) && flow.Session.Coins == wallet, "Finalization replayed its completion reward.");
                    Require(info.HoldingCoins && info.DisplayedCoins == report.walletBefore && !info.GoldRaised,
                        "The real completion route did not prepare the hidden, held PlayerInfo balance."); report.completionHudHidden = true;
                    Require(flow.Session.Tutorials.Read(GlitterTutorialFlag.TutorialDone), "Debug completion did not finish the first tutorial.");
                    report.completedCases++;
                    if (++report.caseIndex == Skins.Length) { Save(report); Finish(true, ""); return; }
                    Require(flow.Session.SelectSkin(Skins[report.caseIndex]), "Cannot select the next fixture skin.");
                    flow.ShowGameplay(report.caseIndex); report.stage = 1;
                }
                Save(report);
            }
            catch (Exception error) { Finish(false, error.ToString()); }
        }
        static void CheckStock(Report report) => Require(flow.Session.CountTool("hint") == report.hintsBefore && flow.Session.CountTool("bomb") == report.bombsBefore && flow.Session.CountTool("magic") == report.magicBefore, "Debug completion consumed tool inventory.");
        static void Finish(bool passed, string error)
        {
            var report = Read(); report.passed = passed; report.error = error; report.stage = 99; Save(report);
            if (EditorApplication.isPlayingOrWillChangePlaymode) EditorApplication.isPlaying = false;
        }
        static void Restore()
        {
            if (!Active || EditorApplication.isPlayingOrWillChangePlaymode) return;
            var report = Read(); report.profileRestored = !SessionState.GetBool("GlitterPixel.OwnedConsole.Active", false) &&
                SessionState.GetString(Profile, Unset) == SessionState.GetString(Key + "Profile", Unset) && SessionState.GetInt(Campaign, int.MinValue) == SessionState.GetInt(Key + "Campaign", int.MinValue);
            report.passed &= report.profileRestored; EditorApplication.isPaused = SessionState.GetBool(Key + "Paused", false);
            Directory.CreateDirectory(Path.GetDirectoryName(ReportPath)); File.WriteAllText(ReportPath, JsonUtility.ToJson(report, true));
            SessionState.EraseBool(Key + "Active"); SessionState.EraseBool(Key + "Paused"); SessionState.EraseString(Key + "Report");
            SessionState.EraseString(Key + "Deadline"); SessionState.EraseString(Key + "Profile"); SessionState.EraseInt(Key + "Campaign"); flow = null; panel = null;
            if (report.passed) Debug.Log("[Debug Complete] Passed: " + ReportPath); else Debug.LogError("[Debug Complete] Failed: " + report.error + " " + ReportPath);
        }
    }
}
