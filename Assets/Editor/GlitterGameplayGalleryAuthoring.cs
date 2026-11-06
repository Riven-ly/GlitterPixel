using System;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace GlitterPixel.Editor
{
    /// <summary>Copies the authored Home gallery entry without changing the Home prefab.</summary>
    public static class GlitterGameplayGalleryAuthoring
    {
        const string HomePath = "Assets/Resources/UI/Panel/GlitterHomePanel.prefab";
        const string GameplayPath = "Assets/Resources/UI/Panel/GlitterGameplayPanel.prefab";

        [MenuItem("Glitter Pixel/Authoring/Copy GalleryEntry to gameplay")]
        public static void RunMenu() => Debug.Log(Run());

        public static string Run()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling)
                throw new InvalidOperationException("Copy the gallery entry in stable Edit mode.");
            GameObject homeContents = null, gameplayContents = null;
            try
            {
                homeContents = PrefabUtility.LoadPrefabContents(HomePath);
                gameplayContents = PrefabUtility.LoadPrefabContents(GameplayPath);
                var home = homeContents.GetComponent<GlitterHomePanel>();
                var gameplay = gameplayContents.GetComponent<GlitterGameplayPanel>();
                if (!home || !home.view || !home.view.galleryEntry || !home.view.galleryButton || !gameplay || !gameplay.root)
                    throw new InvalidOperationException("The authored Home gallery entry or gameplay root is missing.");

                var existing = gameplay.root.Find("GalleryEntry");
                var entry = existing ? existing.gameObject : Object.Instantiate(home.view.galleryEntry.gameObject, gameplay.root, false);
                entry.name = "GalleryEntry";
                var rect = entry.GetComponent<RectTransform>();
                var button = entry.GetComponentInChildren<Button>(true);
                if (!rect || !button)
                    throw new InvalidOperationException("GalleryEntry must contain its authored RectTransform and button.");
                foreach (var control in entry.GetComponentsInChildren<Button>(true))
                    if (control.onClick.GetPersistentEventCount() != 0)
                        throw new InvalidOperationException("GalleryEntry buttons must be bound by script only.");

                // Place the gallery above the bottom palette, in the space freed by the style controls.
                rect.anchorMin = rect.anchorMax = new Vector2(1f, 0f);
                rect.pivot = Vector2.one;
                rect.anchoredPosition3D = new Vector3(-12f, 513f, 0f);
                rect.localScale = Vector3.one;
                rect.localRotation = Quaternion.identity;
                rect.SetSiblingIndex(gameplay.zoomButton.transform.GetSiblingIndex() + 1);
                entry.SetActive(true);
                gameplay.galleryEntry = rect;
                gameplay.galleryButton = button;
                gameplay.skinButton.SetActive(false);
                gameplay.cycleButton.SetActive(false);
                var fields = new SerializedObject(gameplay);
                fields.FindProperty("styleSelectionEnabled").boolValue = false;
                fields.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(gameplay);
                PrefabUtility.SaveAsPrefabAsset(gameplayContents, GameplayPath, out bool saved);
                if (!saved) throw new InvalidOperationException("Cannot save the gameplay gallery entry.");
            }
            finally
            {
                if (gameplayContents) PrefabUtility.UnloadPrefabContents(gameplayContents);
                if (homeContents) PrefabUtility.UnloadPrefabContents(homeContents);
            }

            var asset = AssetDatabase.LoadAssetAtPath<GameObject>(GameplayPath).GetComponent<GlitterGameplayPanel>();
            var original = AssetDatabase.LoadAssetAtPath<GameObject>(HomePath).GetComponent<GlitterHomePanel>();
            if (!asset.galleryEntry || !asset.galleryButton || !original.view.galleryEntry ||
                !asset.galleryButton.transform.IsChildOf(asset.galleryEntry) || asset.galleryButton.onClick.GetPersistentEventCount() != 0)
                throw new InvalidOperationException("Saved gallery references failed read-back validation.");
            return "Gameplay GalleryEntry placed above the bottom palette; style controls hidden; Home entry preserved.";
        }
    }
}
