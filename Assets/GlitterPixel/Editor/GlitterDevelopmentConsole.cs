using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;

namespace GlitterPixel.Editor
{
    public sealed class GlitterDevelopmentConsole : EditorWindow
    {
        const string LayoutPath = "Assets/GlitterPixel/Editor/Console/GlitterDevelopmentConsole.uxml";
        const string StylePath = "Assets/GlitterPixel/Editor/Console/GlitterDevelopmentConsole.uss";
        [SerializeField] int level = 1, campaign = 1, skin;
        static readonly string[] SkinIds = { "gem", "yarn", "shimmer" };
        IntegerField levelField;
        Label status, guide, session, range;
        VisualElement commands;

        [MenuItem("Glitter Pixel/开发控制台", false, 0)]
        public static void Open()
        {
            bool alreadyOpen = HasOpenInstances<GlitterDevelopmentConsole>();
            var window = GetWindow<GlitterDevelopmentConsole>();
            window.titleContent = new GUIContent("Glitter 开发控制台");
            window.minSize = new Vector2(410, 540);
            if (!alreadyOpen) window.position = new Rect(70, 100, 480, 1000);
            window.Show();
            window.Focus();
        }

        public void CreateGUI()
        {
            rootVisualElement.Clear();
            var layout = AssetDatabase.LoadAssetAtPath<VisualTreeAsset>(LayoutPath);
            var stylesheet = AssetDatabase.LoadAssetAtPath<StyleSheet>(StylePath);
            if (layout == null || stylesheet == null)
            {
                rootVisualElement.Add(new HelpBox("控制台的 UXML / USS 资源缺失。", HelpBoxMessageType.Error));
                return;
            }
            layout.CloneTree(rootVisualElement);
            rootVisualElement.styleSheets.Add(stylesheet);
            levelField = rootVisualElement.Q<IntegerField>("level");
            levelField.SetValueWithoutNotify(level);
            levelField.RegisterValueChangedCallback(e => level = e.newValue);
            var catalog = rootVisualElement.Q<DropdownField>("campaign");
            catalog.choices = new List<string> { "A", "B", "C" };
            catalog.index = campaign;
            catalog.RegisterValueChangedCallback(e => { campaign = catalog.index; RefreshRange(); });
            var styles = rootVisualElement.Q<DropdownField>("skin");
            styles.choices = new List<string> { "Gem · 宝石", "Yarn · 毛线", "Shimmer · 闪光" };
            styles.index = skin;
            styles.RegisterValueChangedCallback(e => skin = styles.index);
            status = rootVisualElement.Q<Label>("status");
            guide = rootVisualElement.Q<Label>("guide-status");
            session = rootVisualElement.Q<Label>("session");
            range = rootVisualElement.Q<Label>("range");
            commands = rootVisualElement.Q("commands");
            Bind("jump", () => GlitterConsoleSession.Launch("jump", level, campaign, SkinIds[skin]));
            Bind("previous", () => JumpRelative(-1));
            Bind("next", () => JumpRelative(1));
            Bind("reload", () => JumpRelative(0));
            Bind("stop", GlitterConsoleSession.Stop);
            Bind("game-view", GlitterConsoleSession.FocusGame);
            foreach (string scenario in GlitterConsoleSession.Scenarios)
            {
                string id = scenario;
                Bind(id, () => GlitterConsoleSession.Launch(id, level, campaign, SkinIds[skin]));
            }
            RefreshRange();
            RefreshStatus();
            rootVisualElement.schedule.Execute(RefreshStatus).Every(250);
        }

        void Bind(string name, Action action)
        {
            rootVisualElement.Q<Button>(name).clicked += () =>
            {
                try { action(); }
                catch (Exception e) { GlitterConsoleSession.Message = e.Message; }
                RefreshStatus();
            };
        }

        void JumpRelative(int delta)
        {
            var app = GlitterConsoleSession.App;
            int current = EditorApplication.isPlaying && app != null && app.Player != null ? app.LevelIndex + 1 : level;
            int target = current + delta;
            GlitterConsoleSession.Launch("jump", target, campaign, SkinIds[skin]);
            levelField.value = target;
        }

        void RefreshRange()
        {
            range.text = "关卡编号：1–" + GlitterLevel.Load(campaign).Length + "（显示编号从 1 开始）";
        }

        void RefreshStatus()
        {
            var state = GlitterConsoleSession.State();
            status.text = GlitterConsoleSession.Message;
            session.text = state.active ? "独立调试存档 · " + (state.playing ? "运行中" : "启动中") : "当前未使用控制台调试存档";
            guide.text = state.playing && state.level > 0
                ? "当前：" + "ABC"[state.campaign] + " / 第 " + state.level + " 关 / " + state.skin + "\n" +
                  (state.guideVisible ? "引导：" + state.guideText : state.idleVisible ? "引导：闲置缩放提示" : "引导：等待触发或已完成")
                : "选择关卡或引导，即可启动复现。";
            commands.SetEnabled(!EditorApplication.isCompiling && !state.transitioning);
            rootVisualElement.Q<Button>("stop").SetEnabled(state.active || state.playing || state.transitioning);
        }
    }

    // Editor-only controller. Every guide uses its normal LoadLevel / Update / input path.
    [InitializeOnLoad]
    public static class GlitterConsoleSession
    {
        const string Prefix = "GlitterPixel.Console.";
        const string ProfileKey = "GlitterPixel17PreviewSave", CampaignKey = "GlitterPixel18PreviewGroup";
        const string Unset = "__GLITTER_CONSOLE_UNSET__";
        public static readonly string[] Scenarios = { "first", "double", "pinch", "zoom", "zoom-reset", "hint", "bomb", "magic", "style", "style-chain", "idle" };
        static readonly string[] Tools = { "hint", "bomb", "magic" };
        [Serializable] sealed class Request { public string scenario, skin; public int level, campaign; }
        [Serializable] public sealed class Snapshot
        {
            public bool active, playing, transitioning, guideVisible, idleVisible;
            public int level, total, campaign, filled;
            public string scenario, skin, guideText, profile;
        }

        static GlitterConsoleSession()
        {
            EditorApplication.update += Pump;
            EditorApplication.playModeStateChanged += OnPlayState;
        }

        public static GlitterApp App => UnityEngine.Object.FindObjectOfType<GlitterApp>();
        public static string Message
        {
            get => SessionState.GetString(Prefix + "Message", "准备就绪。");
            set => SessionState.SetString(Prefix + "Message", value);
        }

        public static Snapshot State()
        {
            var app = App;
            bool ready = EditorApplication.isPlaying && app != null && app.Player != null && app.State != null;
            var request = Current();
            return new Snapshot
            {
                active = SessionState.GetBool(Prefix + "Active", false), playing = EditorApplication.isPlaying,
                transitioning = EditorApplication.isPlayingOrWillChangePlaymode != EditorApplication.isPlaying ||
                    SessionState.GetBool(Prefix + "Apply", false) || SessionState.GetString(Prefix + "Pending", "").Length > 0,
                level = ready ? app.LevelIndex + 1 : 0, total = ready ? app.Levels.Length : 0,
                campaign = ready ? app.campaignGroup : request?.campaign ?? 1,
                filled = ready ? app.State.Count : 0, skin = ready ? app.Player.skin : request?.skin ?? "",
                scenario = request?.scenario ?? "", profile = GlitterPlayer.SavePath,
                guideVisible = ready && app.referenceGuide.VisualVisible,
                idleVisible = ready && app.idleZoomGuide.VisualVisible,
                guideText = ready && app.referenceGuide.VisualVisible
                    ? (app.referenceGuide.actionRows.gameObject.activeInHierarchy ? "缩放 / 还原按钮说明" : app.referenceGuide.label.text) : ""
            };
        }

        public static string GetState() => JsonUtility.ToJson(State());

        public static void Launch(string scenario, int level, int campaign, string skin)
        {
            if (EditorApplication.isCompiling) throw new InvalidOperationException("请等待脚本编译完成。");
            if (campaign < 0 || campaign > 2) throw new ArgumentOutOfRangeException(nameof(campaign), "关卡组必须为 A、B 或 C。");
            if (skin != "gem" && skin != "yarn" && skin != "shimmer") throw new ArgumentException("未知皮肤：" + skin);
            if (scenario != "jump" && Array.IndexOf(Scenarios, scenario) < 0) throw new ArgumentException("未知引导：" + scenario);
            if (App == null) throw new InvalidOperationException("请先打开 Assets/GlitterPixel/Scenes/GlitterPixel.unity。");
            var levels = GlitterLevel.Load(campaign);
            var config = GlitterConfig.Load();
            int index = ResolveLevel(scenario, level, config, levels);
            if (index < 0 || index >= levels.Length) throw new ArgumentOutOfRangeException(nameof(level), "关卡范围为 1–" + levels.Length + "。");
            var request = new Request { scenario = scenario, level = index, campaign = campaign, skin = skin };
            var app = App;
            if (scenario == "jump" && SessionState.GetBool(Prefix + "Active", false) && EditorApplication.isPlaying &&
                !State().transitioning && app.Player != null && app.State != null && app.campaignGroup == campaign && app.Player.skin == skin)
            {
                CompleteGuideFlags(app.Player);
                app.Player.currentLevel = index;
                app.Player.Save();
                app.LoadLevel(index);
                SessionState.SetString(Prefix + "Current", JsonUtility.ToJson(request));
                Message = "已跳转到第 " + (index + 1) + " 关。";
                EditorApplication.isPaused = false;
                FocusGame();
                return;
            }
            SessionState.SetString(Prefix + "Pending", JsonUtility.ToJson(request));
            Message = "正在准备独立调试存档…";
            if (EditorApplication.isPlayingOrWillChangePlaymode) EditorApplication.isPlaying = false;
        }

        static int ResolveLevel(string scenario, int level, GlitterConfig config, GlitterLevel[] levels)
        {
            switch (scenario)
            {
                case "first": case "double": return 0;
                case "pinch": case "zoom": case "zoom-reset": return 1;
                case "hint": case "bomb": case "magic": return config.Unlock(scenario) - 1;
                case "style": case "style-chain": return 2;
                case "idle":
                    for (int i = 3; i < levels.Length; i++) if (!levels[i].IsHard) return i;
                    throw new InvalidOperationException("当前关卡组没有可用于闲置提示的普通关。");
                default: return level - 1;
            }
        }

        static void CompleteGuideFlags(GlitterPlayer player)
        {
            player.tutorialDone = player.zoomTutorialDone = player.navigationDone = true;
            player.navigationVersion = 5;
            player.navigationSuppressedOnUpgrade = false;
            player.autoSwitch = true;
            player.autoColorExplained = player.doubleTapHandled = player.doubleTapLearned = true;
            player.doubleTapPending = false;
            player.zoomHintShown = player.pinchZoomed = player.zoomButtonsShown = player.zoomButtonUsed = player.styleTipShown = true;
            foreach (string tool in Tools)
                foreach (string kind in new[] { "offered", "learned" })
                {
                    string record = "context_" + kind + "_" + tool;
                    if (!player.toolTutorials.Contains(record)) player.toolTutorials.Add(record);
                }
        }

        static void PrepareProfile(Request request, string path)
        {
            var config = GlitterConfig.Load();
            var player = GlitterPlayer.Load(config, path);
            player.currentLevel = request.level;
            player.skin = request.skin;
            if (request.scenario != "first") CompleteGuideFlags(player);
            switch (request.scenario)
            {
                case "double":
                    player.doubleTapPending = true;
                    player.doubleTapHandled = player.doubleTapLearned = false;
                    break;
                case "pinch":
                    player.zoomTutorialDone = player.zoomHintShown = player.pinchZoomed = player.zoomButtonsShown = player.zoomButtonUsed = false;
                    break;
                case "zoom": case "zoom-reset":
                    player.zoomButtonsShown = player.zoomButtonUsed = false;
                    break;
                case "style": case "style-chain": player.styleTipShown = false; break;
            }
            string tool = request.scenario == "style-chain" ? "hint" : request.scenario;
            if (Array.IndexOf(Tools, tool) >= 0)
            {
                player.toolTutorials.Remove("context_offered_" + tool);
                player.toolTutorials.Remove("context_learned_" + tool);
                if (player.Count(tool) < 1) player.Change(tool, 1);
            }
            player.Save();
        }

        static Request Current()
        {
            string json = SessionState.GetString(Prefix + "Current", "");
            return json.Length == 0 ? null : JsonUtility.FromJson<Request>(json);
        }

        static void Pump()
        {
            if (EditorApplication.isCompiling || EditorApplication.isUpdating) return;
            string pending = SessionState.GetString(Prefix + "Pending", "");
            if (!EditorApplication.isPlayingOrWillChangePlaymode && pending.Length > 0)
            {
                SessionState.EraseString(Prefix + "Pending");
                try
                {
                    var request = JsonUtility.FromJson<Request>(pending);
                    string path = Path.GetFullPath("Library/GlitterPixelConsole/" + DateTime.UtcNow.ToString("yyyyMMdd-HHmmssfff") + "-" + Guid.NewGuid().ToString("N") + "/player.json");
                    PrepareProfile(request, path);
                    SessionState.SetString(Prefix + "PreviousProfile", SessionState.GetString(ProfileKey, Unset));
                    SessionState.SetInt(Prefix + "PreviousCampaign", SessionState.GetInt(CampaignKey, int.MinValue));
                    SessionState.SetBool(Prefix + "Active", true);
                    SessionState.SetString(ProfileKey, path);
                    SessionState.SetInt(CampaignKey, request.campaign);
                    SessionState.SetString(Prefix + "Current", pending);
                    SessionState.SetBool(Prefix + "Apply", true);
                    SessionState.SetString(Prefix + "Deadline", DateTime.UtcNow.AddSeconds(30).Ticks.ToString());
                    EditorApplication.isPaused = false;
                    EditorApplication.isPlaying = true;
                }
                catch (Exception e) { Restore(); Message = "启动失败：" + e.Message; Debug.LogException(e); }
                return;
            }
            if (!EditorApplication.isPlaying || !SessionState.GetBool(Prefix + "Apply", false)) return;
            var app = App;
            if (app == null || app.Player == null || app.State == null)
            {
                if (long.TryParse(SessionState.GetString(Prefix + "Deadline", ""), out long deadline) && DateTime.UtcNow.Ticks > deadline)
                { Message = "启动超时，请检查 Unity Console 中的初始化错误。"; Stop(); }
                return;
            }
            SessionState.SetBool(Prefix + "Apply", false);
            try
            {
                var request = Current();
                app.LoadLevel(request.level);
                if (request.scenario == "zoom-reset") { app.board.RequestWheelZoom(1.6f); app.OnManualZoom(); }
                Message = request.scenario == "jump" ? "已跳转到第 " + (request.level + 1) + " 关。" :
                    request.scenario == "idle" ? "复现已启动。请在游戏画面保持 " + app.Config.IdleZoomHintDelaySeconds + " 秒无操作。" :
                    request.scenario == "style-chain" ? "请使用 Hint，再填完第一个颜色组，随后会出现换肤提示。" : "复现已启动，请在 Game 窗口按引导操作。";
                FocusGame();
            }
            catch (Exception e) { Message = "复现失败：" + e.Message; Debug.LogException(e); Stop(); }
        }

        static void OnPlayState(PlayModeStateChange state)
        {
            if (state != PlayModeStateChange.EnteredEditMode) return;
            bool active = SessionState.GetBool(Prefix + "Active", false);
            Restore();
            if (active && SessionState.GetString(Prefix + "Pending", "").Length == 0 &&
                !Message.Contains("失败") && !Message.Contains("超时"))
                Message = "调试已结束，已恢复之前的存档入口。";
        }

        static void Restore()
        {
            if (!SessionState.GetBool(Prefix + "Active", false)) return;
            string previous = SessionState.GetString(Prefix + "PreviousProfile", Unset);
            if (previous == Unset) SessionState.EraseString(ProfileKey); else SessionState.SetString(ProfileKey, previous);
            int campaign = SessionState.GetInt(Prefix + "PreviousCampaign", int.MinValue);
            if (campaign == int.MinValue) SessionState.EraseInt(CampaignKey); else SessionState.SetInt(CampaignKey, campaign);
            SessionState.EraseBool(Prefix + "Active");
            SessionState.EraseBool(Prefix + "Apply");
            SessionState.EraseString(Prefix + "Current");
            SessionState.EraseString(Prefix + "PreviousProfile");
            SessionState.EraseInt(Prefix + "PreviousCampaign");
            SessionState.EraseString(Prefix + "Deadline");
        }

        public static void Stop()
        {
            SessionState.EraseString(Prefix + "Pending");
            if (EditorApplication.isPlayingOrWillChangePlaymode) EditorApplication.isPlaying = false;
            else Restore();
        }

        public static void FocusGame() => EditorApplication.ExecuteMenuItem("Window/General/Game");
    }
}
