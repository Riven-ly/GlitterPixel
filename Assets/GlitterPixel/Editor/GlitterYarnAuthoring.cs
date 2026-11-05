using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace GlitterPixel.Editor
{
    public static class GlitterYarnAuthoring
    {
        [MenuItem("Glitter Pixel/Apply 09 Yarn pivots")]
        public static void Apply()
        {
            string itemPath="Assets/GlitterPixel/Prefabs/PaletteItem.prefab";
            var item=PrefabUtility.LoadPrefabContents(itemPath);SetItem(item.GetComponent<GlitterPaletteItem>());PrefabUtility.SaveAsPrefabAsset(item,itemPath);PrefabUtility.UnloadPrefabContents(item);
            string uiPath="Assets/GlitterPixel/Prefabs/GlitterPixelUI.prefab";
            var ui=PrefabUtility.LoadPrefabContents(uiPath);foreach(var p in ui.GetComponent<GlitterApp>().paletteItems)SetItem(p);PrefabUtility.SaveAsPrefabAsset(ui,uiPath);PrefabUtility.UnloadPrefabContents(ui);
            foreach(var p in Object.FindObjectOfType<GlitterApp>().paletteItems)SetItem(p);
            EditorSceneManager.SaveScene(UnityEngine.SceneManagement.SceneManager.GetActiveScene());AssetDatabase.SaveAssets();
            Debug.Log("[GlitterPixel 09] Original bottom pivots saved to existing palette assets.");
        }
        public static void SetItem(GlitterPaletteItem item)
        {
            item.iconRoot.pivot=new Vector2(.5f,0);item.iconRoot.anchoredPosition=new Vector2(55,-108.5f);
            var ring=item.yarnSelection.rectTransform;var size=item.yarnSelection.sprite.rect.size*(110f/126);
            float top=110+8*(110f/126)-size.y;ring.pivot=new Vector2(.5f,1-(110-top)/size.y);ring.anchoredPosition=new Vector2(55,-110);
            EditorUtility.SetDirty(item);EditorUtility.SetDirty(item.iconRoot);EditorUtility.SetDirty(ring);
        }
        [MenuItem("Glitter Pixel/Observe 09 Yarn filling")]
        public static void Observe()
        {
            var app=Object.FindObjectOfType<GlitterApp>();int seed=app.State.Board.Pixels[app.Selected].First(app.State.CanFill);
            app.gameObject.AddComponent<GlitterFillObservation>().BeginPalette(app,seed,"09");
        }
    }
}
