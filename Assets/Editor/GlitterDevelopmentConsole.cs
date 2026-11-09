using System;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace GlitterPixel.Editor
{
    public sealed class GlitterDevelopmentConsole : EditorWindow
    {
        int level = 1, skin;
        static readonly string[] Skins = { "gem", "yarn", "shimmer" };
        [MenuItem("Glitter Pixel/开发控制台", false, 0)]
        static void Open() => GetWindow<GlitterDevelopmentConsole>("Glitter Pixel");

        void OnInspectorUpdate()
        {
            if (EditorApplication.isPlaying) Repaint();
        }

        void OnGUI()
        {
            level = Math.Max(1, EditorGUILayout.IntField("关卡", level));
            skin = EditorGUILayout.Popup("皮肤", skin, Skins);
            if (GUILayout.Button("独立存档运行")) GlitterConsolePreview.Start(level, Skins[skin]);
            var flow = UnityEngine.Object.FindObjectOfType<GlitterUIFlow>();
            var panel = EditorApplication.isPlaying && flow && flow.IsInitialized && flow.CurrentPage == "Gameplay"
                ? UnityEngine.Object.FindObjectOfType<GlitterGameplayPanel>() : null;
            using (new EditorGUI.DisabledScope(!EditorApplication.isPlaying || !flow || !flow.IsInitialized))
            {
                if (GUILayout.Button("跳转关卡")) flow.ShowGameplay(level - 1);
                using (new EditorGUI.DisabledScope(!panel || !panel.CanDebugCompleteLevel))
                {
                    if (GUILayout.Button("快速过关")) panel.DebugCompleteLevel();
                }
                using (new EditorGUI.DisabledScope(!panel || !panel.CanDebugCompleteColor))
                {
                    if (GUILayout.Button("快速完成一个颜色")) panel.DebugCompleteColor();
                }
                using (new EditorGUI.DisabledScope(!panel || !flow.Session.CanDebugOfferFloating))
                {
                    if (GUILayout.Button("触发悬浮提示")) flow.Session.DebugOfferFloating();
                }
                DrawLuckyBonusControls(flow, panel ? flow.Session : null);
                if (GUILayout.Button("打开图库")) flow.ShowGallery();
            }
            EditorGUILayout.HelpBox("界面控件在各预制体内管理。独立运行使用临时档案；退出后恢复原存档入口。", MessageType.Info);
        }

        static void DrawLuckyBonusControls(GlitterUIFlow flow, GlitterGameSession session)
        {
            string status = "运行中显示";
            if (session != null)
            {
                int remaining = session.DebugLuckyBonusOffersRemaining;
                float seconds = session.DebugLuckyBonusSecondsRemaining;
                if (session.HasCompletedBoard) status = "关卡已完成";
                else if (remaining == 0) status = "本关次数已用完";
                else if (seconds <= 0f) status = $"等待完成颜色（剩余 {remaining} 次）";
                else status = $"{seconds:0.0} 秒（剩余 {remaining} 次）";
            }
            EditorGUILayout.LabelField("惊喜弹窗倒计时", status);
            using (new EditorGUI.DisabledScope(session == null || !flow.CanDebugShowLuckyBonus))
            {
                if (GUILayout.Button("触发惊喜弹窗")) flow.DebugShowLuckyBonus();
            }
        }
    }

    [InitializeOnLoad]
    static class GlitterConsolePreview
    {
        const string Active = "GlitterPixel.OwnedConsole.Active", Profile = "GlitterPixel17PreviewSave";
        const string PreviousProfile = "GlitterPixel.OwnedConsole.PreviousProfile";
        const string Unset = "__UNSET__";
        static GlitterConsolePreview() => EditorApplication.playModeStateChanged += OnPlayState;
        public static void Start(int level, string skin)
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) throw new InvalidOperationException("先结束当前运行。");
            if (UnityEngine.Object.FindObjectOfType<GlitterGameManager>() == null) throw new InvalidOperationException("先打开 GlitterPixel 场景。");
            if (!SessionState.GetBool(Active, false))
            {
                SessionState.SetString(PreviousProfile, SessionState.GetString(Profile, Unset));
            }
            string root = Path.Combine(Path.GetTempPath(), "GlitterPixelConsole", Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(root);
            var fixture = new GlitterPlayer { version = GlitterProfileStorage.FormatVersion, currentLevel = level - 1, skin = skin, tutorialDone = level != 1, navigationDone = level > 3, navigationVersion = 5 };
            string path = Path.Combine(root, "player.json"); File.WriteAllText(path, JsonUtility.ToJson(fixture, true));
            SessionState.SetBool(Active, true); SessionState.SetString(Profile, path);
            EditorApplication.isPlaying = true;
        }
        static void OnPlayState(PlayModeStateChange state)
        {
            if (state != PlayModeStateChange.EnteredEditMode || !SessionState.GetBool(Active, false)) return;
            string previous = SessionState.GetString(PreviousProfile, Unset);
            if (previous == Unset) SessionState.EraseString(Profile); else SessionState.SetString(Profile, previous);
            SessionState.EraseBool(Active); SessionState.EraseString(PreviousProfile);
        }
    }
}
