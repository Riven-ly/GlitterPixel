using System;
using GlitterPixel;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;

/// <summary>One-time, explicitly invoked migration of the three local coin headers.</summary>
public static class GlitterPlayerInfoMigration
{
    const string Folder = "Assets/Resources/UI/Panel/";
    const string InfoPath = Folder + "PlayerInfoUI.prefab";
    const string HomePath = Folder + "GlitterHomePanel.prefab";
    const string GamePath = Folder + "GlitterGameplayPanel.prefab";
    const string CompletionPath = Folder + "GlitterCompletionPanel.prefab";

    [MenuItem("Glitter Pixel/Migration/Move coin headers to PlayerInfoUI")]
    public static void Run()
    {
        Require(!EditorApplication.isPlayingOrWillChangePlaymode && !EditorApplication.isCompiling,
            "Run the player-info migration in stable Edit mode after compilation.");
        GameObject home = null, gameplay = null, completion = null, info = null;
        bool loadedInfo = false;
        try
        {
            home = PrefabUtility.LoadPrefabContents(HomePath);
            gameplay = PrefabUtility.LoadPrefabContents(GamePath);
            completion = PrefabUtility.LoadPrefabContents(CompletionPath);
            RequireRetiredField(home.GetComponent<GlitterHomeView>(), "coinBalance");
            RequireRetiredField(gameplay.GetComponent<GlitterGameplayPanel>(), "coinLabels");
            RequireRetiredField(completion.GetComponent<GlitterCompletionView>(), "coinHeader");
            RequireRetiredField(completion.GetComponent<GlitterCompletionPanel>(), "balance");
            var homeCoins = home.transform.Find("Root/CoinBalanceDisplay");
            if (AssetDatabase.LoadAssetAtPath<GameObject>(InfoPath))
            {
                info = PrefabUtility.LoadPrefabContents(InfoPath);
                loadedInfo = true;
            }
            else
            {
                Require(homeCoins, "The original Home coin header is required to create PlayerInfoUI.");
                Require(homeCoins.GetComponent<GlitterCompletionCoinBalance>(), "Home coin header has no balance view.");
                info = new GameObject("PlayerInfoUI", typeof(RectTransform), typeof(PlayerInfoUI));
                info.layer = home.layer;
                Stretch((RectTransform)info.transform, new Vector2(0, 1));
                var root = new GameObject("Root", typeof(RectTransform));
                root.layer = home.layer;
                root.transform.SetParent(info.transform, false);
                Stretch((RectTransform)root.transform, new Vector2(.5f, .5f));
                var coins = Object.Instantiate(homeCoins.gameObject, root.transform, false);
                coins.name = "CoinBalance";
            }

            ConfigureInfo(info);
            Save(info, InfoPath); // Preserve the source artwork before removing any old header.
            RemoveGameplayCoins(gameplay);
            Remove(home, "Root/CoinBalanceDisplay");
            Remove(completion, "CompletionCoinBalance");
            Save(home, HomePath);
            Save(gameplay, GamePath);
            Save(completion, CompletionPath);
            Debug.Log("PlayerInfoUI migration saved the shared header and removed Home, Gameplay and Completion local coin headers. Completion layer was preserved.");
        }
        finally
        {
            if (info) { if (loadedInfo) PrefabUtility.UnloadPrefabContents(info); else Object.DestroyImmediate(info); }
            if (completion) PrefabUtility.UnloadPrefabContents(completion);
            if (gameplay) PrefabUtility.UnloadPrefabContents(gameplay);
            if (home) PrefabUtility.UnloadPrefabContents(home);
        }
    }

    static void ConfigureInfo(GameObject info)
    {
        var panel = info.GetComponent<PlayerInfoUI>();
        var root = info.transform.Find("Root") as RectTransform;
        var header = root ? root.Find("CoinBalance") as RectTransform : null;
        var balance = header ? header.GetComponent<GlitterCompletionCoinBalance>() : null;
        Require(panel && root && header && balance, "PlayerInfoUI must own Root/CoinBalance and its balance view.");
        Require(!info.GetComponent<Canvas>(), "The player-info root must not own the gold Canvas.");
        Require(balance.background && balance.icon && balance.amountClip && balance.amount,
            "The shared balance view has incomplete local references.");
        foreach (var control in new Transform[] { balance.background, balance.icon, balance.amountClip, balance.amount.transform })
            Require(control.IsChildOf(header), "All balance controls must belong to the shared coin header.");
        Stretch((RectTransform)info.transform, new Vector2(0, 1));
        Stretch(root, new Vector2(.5f, .5f));
        header.anchorMin = header.anchorMax = header.pivot = Vector2.one;
        header.anchoredPosition = new Vector2(-18, -45);
        header.sizeDelta = new Vector2(240, 69);
        header.localScale = Vector3.one;
        var canvas = header.GetComponent<Canvas>();
        if (!canvas) canvas = header.gameObject.AddComponent<Canvas>();
        canvas.overrideSorting = true;
        canvas.sortingOrder = 610;
        // An isolated prefab has no ancestor Canvas; preserve the authored nested-Canvas flag.
        var serializedCanvas = new SerializedObject(canvas);
        serializedCanvas.FindProperty("m_OverrideSorting").boolValue = true;
        serializedCanvas.ApplyModifiedPropertiesWithoutUndo();
        panel.root = root;
        panel.balance = balance;
        panel.goldCanvas = canvas;
        panel.uIPanelLayer = UIPanelLayer.PlayerInfoUI;
        panel.BlocksGameplayInput = false;
        panel.panelAnim = null;
        foreach (var graphic in header.GetComponentsInChildren<Graphic>(true)) graphic.raycastTarget = false;
        balance.ResetPresentation();
        balance.Layout();
    }

    static void RemoveGameplayCoins(GameObject gameplay)
    {
        var coins = gameplay.transform.Find("Root/CoinBalance");
        var panel = gameplay.GetComponent<GlitterGameplayPanel>();
        Require(panel, "Gameplay prefab has no panel controller.");
        var serialized = new SerializedObject(panel);
        var chrome = serialized.FindProperty("completionGameplayChrome");
        Require(chrome != null && chrome.isArray, "Gameplay completion chrome array is missing.");
        for (int i = chrome.arraySize - 1; i >= 0; i--)
        {
            var entry = chrome.GetArrayElementAtIndex(i);
            var target = entry.objectReferenceValue as GameObject;
            if (target && (!coins || target.transform != coins && !target.transform.IsChildOf(coins))) continue;
            entry.objectReferenceValue = null;
            chrome.DeleteArrayElementAtIndex(i);
        }
        serialized.ApplyModifiedPropertiesWithoutUndo();
        if (coins) Object.DestroyImmediate(coins.gameObject);
    }

    static void RequireRetiredField(Component component, string field)
    {
        Require(component, "A source prefab is missing its view or panel controller.");
        Require(new SerializedObject(component).FindProperty(field) == null,
            component.GetType().Name + "." + field + " must be removed from runtime serialization before migration.");
    }
    static void Remove(GameObject root, string path)
    { var node = root.transform.Find(path); if (node) Object.DestroyImmediate(node.gameObject); }
    static void Stretch(RectTransform rect, Vector2 pivot)
    { rect.anchorMin = Vector2.zero; rect.anchorMax = Vector2.one; rect.pivot = pivot; rect.anchoredPosition = rect.sizeDelta = Vector2.zero; rect.localScale = Vector3.one; }
    static void Save(GameObject root, string path)
    { Require(PrefabUtility.SaveAsPrefabAsset(root, path), "Could not save " + path); }
    static void Require(bool condition, string message)
    { if (!condition) throw new InvalidOperationException(message); }
}
