using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace GlitterPixel.Editor
{
    [InitializeOnLoad]
    public static class GlitterUnifiedLevelValidation
    {
        const string Key = "GlitterPixel.UnifiedLevelValidation.", Profile = "GlitterPixel17PreviewSave", Unset = "__UNSET__";
        const string ReportPath = "work/glitter-pixel/verification/unified-level-runtime.json";
        static int[] Indices = Array.Empty<int>();
        static string[] Ids = Array.Empty<string>();
        [Serializable] sealed class Report
        {
            public bool passed, catalogUnique, boundaryLoads, independentRecords, firstCompleted, firstRewardOnce,
                lastCompleted, lastRewardOnce, lastReturnedHome, profileRestored;
            public int stage, visit, boundaryVisits, firstWallet, lastWallet, actualCount;
            public string profilePath = "", error = "";
        }
        static GlitterUIFlow flow;
        static GlitterLevelSave[] records = new GlitterLevelSave[Indices.Length];
        static int frame = -1;
        static bool Active => SessionState.GetBool(Key + "Active", false);
        static Report Read() => JsonUtility.FromJson<Report>(SessionState.GetString(Key + "Report", JsonUtility.ToJson(new Report())));
        static void Save(Report report) => SessionState.SetString(Key + "Report", JsonUtility.ToJson(report));
        static void Require(bool condition, string message) { if (!condition) throw new InvalidOperationException(message); }
        static GlitterUnifiedLevelValidation()
        {
            EditorApplication.update += Tick; EditorApplication.playModeStateChanged += OnPlayState;
            EditorApplication.delayCall += () => { if (Active && !EditorApplication.isPlayingOrWillChangePlaymode) Restore(); };
        }
        [MenuItem("Glitter Pixel/Verification/Unified levels (isolated profile)")]
        public static void Run()
        {
            Require(!EditorApplication.isPlayingOrWillChangePlaymode && !EditorApplication.isCompiling, "Start from stable Edit mode.");
            Require(!Active && !SessionState.GetBool("GlitterPixel.OwnedConsole.Active", false) &&
                !SessionState.GetBool("GlitterPixel.DebugCompleteValidation.Active", false) && !SessionState.GetBool("GlitterPixel.ToolStateValidation.Active", false) &&
                SessionState.GetString("GlitterPixel.PlayerInfoValidation.Setup", "").Length == 0 && SessionState.GetString("GlitterPixel.OwnedUIValidation.Setup", "").Length == 0,
                "Another isolated preview is active.");
            SessionState.SetString(Key + "Profile", SessionState.GetString(Profile, Unset)); SessionState.SetBool(Key + "Paused", EditorApplication.isPaused);
            SessionState.SetString(Key + "Deadline", DateTime.UtcNow.AddSeconds(180).Ticks.ToString()); SessionState.SetBool(Key + "Active", true); Save(new Report());
            try { GlitterConsolePreview.Start(1, "gem"); }
            catch (Exception error) { Finish(false, error.ToString()); if (!EditorApplication.isPlayingOrWillChangePlaymode) Restore(); }
        }
        static void OnPlayState(PlayModeStateChange state)
        {
            if (!Active) return;
            if (state == PlayModeStateChange.EnteredPlayMode) { frame = -1; Indices = Array.Empty<int>(); Ids = Array.Empty<string>(); records = Array.Empty<GlitterLevelSave>(); EditorApplication.isPaused = false; }
            if (state == PlayModeStateChange.ExitingPlayMode && Read().stage != 99) Finish(false, "Play exited before validation completed.");
            if (state == PlayModeStateChange.EnteredEditMode) EditorApplication.delayCall += Restore;
        }
        static void Tick()
        {
            if (!Active || !EditorApplication.isPlaying || Read().stage == 99) return;
            try
            {
                Require(DateTime.UtcNow.Ticks < long.Parse(SessionState.GetString(Key + "Deadline", "0")), "Unified-level validation timed out at stage " + Read().stage + ".");
                EditorApplication.QueuePlayerLoopUpdate(); if (frame == Time.frameCount) return; frame = Time.frameCount;
                var report = Read();
                if (report.stage == 0)
                {
                    flow = UnityEngine.Object.FindObjectOfType<GlitterUIFlow>(); if (!flow || !flow.IsInitialized || flow.Session?.State == null) return;
                    report.profilePath = flow.Session.Player.LoadedProfilePath;
                    Require(SessionState.GetBool("GlitterPixel.OwnedConsole.Active", false) && report.profilePath == SessionState.GetString(Profile, Unset), "Session is not using the isolated preview profile; no actions were run.");
                    var levels = GlitterLevel.Load();
                    GlitterRegressionChecks.ValidateLevelCatalog(levels);
                    Require(flow.Session.Levels.Select(level => level.level_id).SequenceEqual(levels.Select(level => level.level_id)), "Session levels differ from the unique catalog.");
                    Indices = new[] { 0, levels.Length / 2, levels.Length - 1 }.Distinct().ToArray();
                    Ids = Indices.Select(index => levels[index].level_id).ToArray(); records = new GlitterLevelSave[Indices.Length];
                    Require(Indices.All(index => index >= 0) && Indices.Distinct().Count() == Indices.Length, "Representative levels are missing or share a retained record.");
                    report.actualCount = levels.Length;
                    report.catalogUnique = true; report.stage = 1;
                }
                else if (report.stage == 1 || report.stage == 2)
                {
                    int position = report.visit, index = Indices[position]; flow.ShowGameplay(index);
                    var panel = UIManager.Instance.GetUI<GlitterGameplayPanel>(); var level = flow.Session.CurrentLevel;
                    Require(flow.CurrentPage == "Gameplay" && panel && panel.isOpen && panel.LevelIndex == index && flow.Session.LevelIndex == index && level.level_id == Ids[position], "Flow loaded the wrong merged level: " + (index + 1));
                    Require(panel.State.Board.Width == level.grid_width && panel.State.Board.Height == level.grid_height, "The loaded board does not match its merged catalog dimensions.");
                    var record = flow.Session.Player.Level(level);
                    Require(record.id == Ids[position] && record.artwork == level.artwork_id && record.attempted && !record.completed, "A boundary level lost its independent fresh record.");
                    if (report.stage == 1)
                    {
                        Require(!records.Take(position).Any(previous => ReferenceEquals(previous, record)), "Two merged levels share one player record."); records[position] = record;
                    }
                    else Require(ReferenceEquals(records[position], record), "Revisiting a merged level replaced or confused its record.");
                    report.boundaryVisits++;
                    if (++report.visit == Indices.Length)
                    {
                        report.visit = 0;
                        if (report.stage++ == 2) { report.boundaryLoads = true; flow.ShowGameplay(0); }
                    }
                }
                else if (report.stage == 3 || report.stage == 5)
                {
                    var panel = UIManager.Instance.GetUI<GlitterGameplayPanel>(); if (!panel || !panel.CanDebugCompleteLevel) return;
                    int index = report.stage == 3 ? 0 : flow.Session.Levels.Length - 1; Require(panel.LevelIndex == index, "Debug completion targeted the wrong endpoint.");
                    if (report.stage == 3) report.firstWallet = flow.Session.Coins; else report.lastWallet = flow.Session.Coins;
                    Require(panel.DebugCompleteLevel() && panel.Completing && panel.State.Complete && panel.State.Visible == panel.State.Board.Total && !panel.DebugCompleteLevel(), "The public endpoint quick-complete did not settle once and start normal completion."); report.stage++;
                }
                else if (report.stage == 4)
                {
                    if (flow.CurrentPage != "Completion") return;
                    CheckReward(report.firstWallet); report.firstCompleted = report.firstRewardOnce = true;
                    CheckRecords(false); report.independentRecords = true;
                    flow.ShowGameplay(flow.Session.Levels.Length - 1); report.stage = 5;
                }
                else if (report.stage == 6)
                {
                    if (flow.CurrentPage != "Completion") return;
                    CheckReward(report.lastWallet); report.lastCompleted = report.lastRewardOnce = true;
                    var completion = UIManager.Instance.GetUI<GlitterCompletionPanel>(); if (!completion || !completion.GetComponentInChildren<GlitterCompletionView>(true).Ready) return;
                    CheckRecords(true); completion.OnContinue(); report.stage = 7;
                }
                else if (report.stage == 7)
                {
                    if (flow.CurrentPage != "Home") return;
                    var home = UIManager.Instance.GetUI<GlitterHomePanel>(); if (!home || !home.isOpen || !home.view.Ready) return;
                    int last = flow.Session.Levels.Length - 1;
                    Require(flow.Session.LevelIndex == last && flow.Session.Player.currentLevel == last && flow.Session.CurrentLevel.level_id == flow.Session.Levels[last].level_id && home.view.LevelIndex == last, "Completing the final catalog level overflowed the home level.");
                    int reward = flow.Session.CurrentLevel.IsHard ? flow.Session.Config.HardLevelCoinReward : flow.Session.Config.NormalLevelCoinReward;
                    Require(flow.Session.Coins == report.lastWallet + reward, "Final-level collection awarded the reward a second time.");
                    CheckRecords(true); report.lastReturnedHome = true; Save(report); Finish(true, ""); return;
                }
                Save(report);
            }
            catch (Exception error) { Finish(false, error.ToString()); }
        }
        static void CheckReward(int before)
        {
            int reward = flow.Session.CurrentLevel.IsHard ? flow.Session.Config.HardLevelCoinReward : flow.Session.Config.NormalLevelCoinReward;
            var data = flow.Session.FinalizeCompletion();
            Require(flow.Session.Coins == before + reward && data != null && data.Receipt != null && !data.Receipt.settled && ReferenceEquals(data, flow.Session.FinalizeCompletion()) && flow.Session.Coins == before + reward, "Endpoint completion did not award exactly once.");
            var info = UIManager.Instance.GetUI<PlayerInfoUI>(); Require(info && info.HoldingCoins && info.DisplayedCoins == before, "The normal completion route did not hold the pre-reward wallet.");
        }
        static void CheckRecords(bool lastComplete)
        {
            flow.Session.Player.Save(); var persisted = GlitterPlayer.Load(flow.Session.Config);
            for (int i = 0; i < Indices.Length; i++)
            {
                var level = flow.Session.Levels[Indices[i]]; var matches = persisted.levels.Where(record => record.id == Ids[i] && record.artwork == level.artwork_id).ToArray();
                bool completed = Indices[i] == 0 || Indices[i] == flow.Session.Levels.Length - 1 && lastComplete;
                Require(matches.Length == 1 && matches[0].attempted && matches[0].completed == completed && records[i].completed == completed && ReferenceEquals(records[i], flow.Session.Player.Level(level)), "Saved merged records collided or lost state: " + Ids[i]);
            }
        }
        static void Finish(bool passed, string error)
        {
            var report = Read(); report.passed = passed; report.error = error; report.stage = 99; Save(report); if (EditorApplication.isPlayingOrWillChangePlaymode) EditorApplication.isPlaying = false;
        }
        static void Restore()
        {
            if (!Active || EditorApplication.isPlayingOrWillChangePlaymode) return;
            var report = Read(); report.profileRestored = !SessionState.GetBool("GlitterPixel.OwnedConsole.Active", false) && SessionState.GetString(Profile, Unset) == SessionState.GetString(Key + "Profile", Unset);
            report.passed &= report.profileRestored; EditorApplication.isPaused = SessionState.GetBool(Key + "Paused", false);
            Directory.CreateDirectory(Path.GetDirectoryName(ReportPath)); File.WriteAllText(ReportPath, JsonUtility.ToJson(report, true));
            SessionState.EraseBool(Key + "Active"); SessionState.EraseBool(Key + "Paused"); SessionState.EraseString(Key + "Report"); SessionState.EraseString(Key + "Deadline"); SessionState.EraseString(Key + "Profile"); flow = null; records = new GlitterLevelSave[Indices.Length];
            if (report.passed) Debug.Log("[Unified Levels] Passed: " + ReportPath); else Debug.LogError("[Unified Levels] Failed: " + report.error + " " + ReportPath);
        }
    }
}
