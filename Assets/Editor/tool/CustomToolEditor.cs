
using System;
using System.IO;
using GlitterPixel;
using UnityEditor;
using UnityEngine;

[InitializeOnLoad]
public class CustomToolEditor
{
    const string PendingResetKey = "GlitterPixel.ResetGameData.Pending";
    const string PendingSavePathKey = "GlitterPixel.ResetGameData.SavePath";

    static CustomToolEditor()
    {
        EditorApplication.playModeStateChanged += OnPlayModeChanged;
        if (SessionState.GetBool(PendingResetKey, false))
            EditorApplication.delayCall += CompletePendingReset;
    }

    [MenuItem("Tools/所有资源重新序列化/Force Reserialize All Assets")]
    public static void ForceReserializeAssets()
    {
        if (EditorUtility.DisplayDialog("确认操作",
            "此操作会重新序列化所有资源，建议先备份项目。是否继续？",
            "继续", "取消"))
        {
            AssetDatabase.ForceReserializeAssets();
            Debug.Log("✅ 所有资源重新序列化完成");
        }
    }

    [MenuItem("Tools/重置游戏数据")]
    public static void ResetGameData()
    {
        if (!SessionState.GetBool(PendingResetKey, false))
        {
            // Preview sessions restore their previous save path when Play mode ends.
            SessionState.SetString(PendingSavePathKey, Path.GetFullPath(GlitterPlayer.SavePath));
            SessionState.SetBool(PendingResetKey, true);
        }
        if (EditorApplication.isPlayingOrWillChangePlaymode)
        {
            // Stop all runtime save writers before removing the files they can flush on exit.
            EditorApplication.isPlaying = false;
            return;
        }
        EditorApplication.delayCall += CompletePendingReset;
    }

    static void OnPlayModeChanged(PlayModeStateChange state)
    {
        if (state == PlayModeStateChange.EnteredEditMode && SessionState.GetBool(PendingResetKey, false))
            EditorApplication.delayCall += CompletePendingReset;
    }

    static void CompletePendingReset()
    {
        if (!SessionState.GetBool(PendingResetKey, false) || EditorApplication.isPlayingOrWillChangePlaymode)
            return;
        string savePath = SessionState.GetString(PendingSavePathKey, "");
        SessionState.EraseBool(PendingResetKey);
        SessionState.EraseString(PendingSavePathKey);
        try
        {
            GlitterPixelSaveResetFiles.Delete(savePath);
            PlayerPrefs.DeleteKey(EvaluationGamePanel.ShownPreferenceKey);
            PlayerPrefs.Save();
            Debug.Log($"Glitter Pixel 游戏数据已重置：{savePath}\n主存档、备份、关卡进度、图库缓存和评分弹窗记录已清除；已导出的图片保留。下次运行将按游戏配置初始化。");
        }
        catch (Exception error)
        {
            Debug.LogError($"Glitter Pixel 游戏数据重置失败：{savePath}\n{error}");
        }
    }

    [MenuItem("Tools/Screenshot/Take Screenshot %#y")] // 快捷键 Ctrl+Shift+Y
    private static void CaptureRuntimeScreenshot()
    {
        string folderPath = Path.Combine(Directory.GetCurrentDirectory(), "Screenshots");
        if (!Directory.Exists(folderPath))
        {
            Directory.CreateDirectory(folderPath);
        }
        var timestamp = System.DateTime.Now.ToString("yyyy-MM-dd_HH-mm-ss");
        string savePath = Path.Combine(folderPath, $"Screenshot_{timestamp}.png");

        ScreenCapture.CaptureScreenshot(savePath); // 截取当前 Game 视图内容
        Debug.Log($"截图已保存至：{savePath}"); // 输出日志
    }
}

internal static class GlitterPixelSaveResetFiles
{
    internal static void Delete(string savePath)
    {
        if (string.IsNullOrWhiteSpace(savePath))
            throw new ArgumentException("没有有效的 Glitter Pixel 存档路径。", nameof(savePath));
        string primary = Path.GetFullPath(savePath);
        if (!string.Equals(Path.GetFileName(primary), "player.json", StringComparison.OrdinalIgnoreCase))
            throw new ArgumentException("只能重置 Glitter Pixel 的 player.json 存档。", nameof(savePath));
        string directory = Path.GetDirectoryName(primary);
        if (string.IsNullOrEmpty(directory) ||
            string.Equals(directory.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar),
                Path.GetPathRoot(primary).TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar), StringComparison.OrdinalIgnoreCase))
            throw new ArgumentException("存档目录不能是磁盘根目录。", nameof(savePath));

        // Only these two children contain restorable gameplay state. SavedArtwork contains user exports.
        string prefix = directory.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar) + Path.DirectorySeparatorChar;
        var caches = new[] { Path.Combine(directory, "Progress"), Path.Combine(directory, "Artwork") };
        for (var parent = new DirectoryInfo(directory); parent != null; parent = parent.Parent)
            if (parent.Exists && (parent.Attributes & FileAttributes.ReparsePoint) != 0)
                throw new IOException("不能通过目录链接重置游戏数据：" + parent.FullName);
        foreach (string cache in caches)
        {
            if (!Path.GetFullPath(cache).StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
                throw new IOException("缓存目录超出了存档目录：" + cache);
            if (File.Exists(cache)) throw new IOException("缓存路径被文件占用：" + cache);
            if (Directory.Exists(cache)) ValidateDirectoryTree(new DirectoryInfo(cache));
        }
        foreach (string cache in caches)
            if (Directory.Exists(cache)) Directory.Delete(cache, true);
        foreach (string path in new[] { primary + ".tmp", primary + ".bak", primary })
            if (File.Exists(path)) File.Delete(path);
    }

    static void ValidateDirectoryTree(DirectoryInfo directory)
    {
        if ((directory.Attributes & FileAttributes.ReparsePoint) != 0)
            throw new IOException("不能递归删除链接目录：" + directory.FullName);
        foreach (var entry in directory.GetFileSystemInfos())
        {
            if ((entry.Attributes & FileAttributes.ReparsePoint) != 0)
                throw new IOException("缓存中存在链接，重置已停止：" + entry.FullName);
            if (entry is DirectoryInfo child) ValidateDirectoryTree(child);
        }
    }
}
