using System;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace GlitterPixel.Editor
{
    public sealed class GlitterDevelopmentConsole : EditorWindow
    {
        int level = 1, campaign = 1, skin;
        static readonly string[] Skins = { "gem", "yarn", "shimmer" };
        [MenuItem("Glitter Pixel/开发控制台", false, 0)]
        static void Open() => GetWindow<GlitterDevelopmentConsole>("Glitter Pixel");
        void OnGUI()
        {
            campaign = EditorGUILayout.Popup("关卡组", campaign, new[] { "A", "B", "C" });
            level = EditorGUILayout.IntSlider("关卡", level, 1, 100);
            skin = EditorGUILayout.Popup("皮肤", skin, Skins);
            if (GUILayout.Button("独立存档运行")) GlitterConsolePreview.Start(level, campaign, Skins[skin]);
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
                if (GUILayout.Button("返回大厅")) flow.ShowHome();
                if (GUILayout.Button("打开图库")) flow.ShowGallery();
            }
            EditorGUILayout.HelpBox("界面控件在各预制体内管理。独立运行使用临时档案；退出后恢复原存档入口。", MessageType.Info);
        }
    }

    [InitializeOnLoad]
    static class GlitterConsolePreview
    {
        const string Active = "GlitterPixel.OwnedConsole.Active", Profile = "GlitterPixel17PreviewSave", Campaign = "GlitterPixel18PreviewGroup";
        const string PreviousProfile = "GlitterPixel.OwnedConsole.PreviousProfile", PreviousCampaign = "GlitterPixel.OwnedConsole.PreviousCampaign";
        const string Unset = "__UNSET__";
        static GlitterConsolePreview() => EditorApplication.playModeStateChanged += OnPlayState;
        public static void Start(int level, int campaign, string skin)
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) throw new InvalidOperationException("先结束当前运行。");
            if (UnityEngine.Object.FindObjectOfType<GlitterGameManager>() == null) throw new InvalidOperationException("先打开 GlitterPixel 场景。");
            if (!SessionState.GetBool(Active, false))
            {
                SessionState.SetString(PreviousProfile, SessionState.GetString(Profile, Unset));
                SessionState.SetInt(PreviousCampaign, SessionState.GetInt(Campaign, int.MinValue));
            }
            string root = Path.Combine(Path.GetTempPath(), "GlitterPixelConsole", Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(root);
            var fixture = new GlitterPlayer { version = GlitterProfileStorage.FormatVersion, currentLevel = level - 1, skin = skin, tutorialDone = level != 1, navigationDone = level > 3, navigationVersion = 5 };
            string path = Path.Combine(root, "player.json"); File.WriteAllText(path, JsonUtility.ToJson(fixture, true));
            SessionState.SetBool(Active, true); SessionState.SetString(Profile, path); SessionState.SetInt(Campaign, campaign);
            EditorApplication.isPlaying = true;
        }
        static void OnPlayState(PlayModeStateChange state)
        {
            if (state != PlayModeStateChange.EnteredEditMode || !SessionState.GetBool(Active, false)) return;
            string previous = SessionState.GetString(PreviousProfile, Unset);
            if (previous == Unset) SessionState.EraseString(Profile); else SessionState.SetString(Profile, previous);
            int group = SessionState.GetInt(PreviousCampaign, int.MinValue);
            if (group == int.MinValue) SessionState.EraseInt(Campaign); else SessionState.SetInt(Campaign, group);
            SessionState.EraseBool(Active); SessionState.EraseString(PreviousProfile); SessionState.EraseInt(PreviousCampaign);
        }
    }
}
