using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using System.Linq;

namespace GlitterPixel.Editor
{
    public static class GlitterPaletteAuthoring
    {
        [MenuItem("Glitter Pixel/Observe current palette removal")]
        public static void ObserveRemoval()
        {
            var app=Object.FindObjectOfType<GlitterApp>();int seed=app.State.Board.Pixels[app.Selected].First(app.State.CanFill);
            app.gameObject.AddComponent<GlitterFillObservation>().BeginPalette(app,seed);
        }
        [MenuItem("Glitter Pixel/Apply 07 palette changes")]
        public static void Apply()
        {
            string itemPath="Assets/GlitterPixel/Prefabs/PaletteItem.prefab";
            var item=PrefabUtility.LoadPrefabContents(itemPath);FixItem(item.GetComponent<GlitterPaletteItem>());PrefabUtility.SaveAsPrefabAsset(item,itemPath);PrefabUtility.UnloadPrefabContents(item);
            string uiPath="Assets/GlitterPixel/Prefabs/GlitterPixelUI.prefab";
            var ui=PrefabUtility.LoadPrefabContents(uiPath);FixUI(ui.GetComponent<GlitterApp>());PrefabUtility.SaveAsPrefabAsset(ui,uiPath);PrefabUtility.UnloadPrefabContents(ui);
            FixUI(Object.FindObjectOfType<GlitterApp>());
            EditorSceneManager.SaveScene(UnityEngine.SceneManagement.SceneManager.GetActiveScene());AssetDatabase.SaveAssets();
            Debug.Log("[GlitterPixel 07] Existing static palette and prefab updated.");
        }
        static void FixItem(GlitterPaletteItem item)
        {
            item.iconOpacity=item.iconRoot.GetComponent<CanvasGroup>();
            if(item.iconOpacity==null)item.iconOpacity=item.iconRoot.gameObject.AddComponent<CanvasGroup>();
            if(item.selection.transform.parent!=item.transform)item.selection.transform.SetParent(item.transform,false);
            var selection=item.selection.rectTransform;selection.SetAsFirstSibling();selection.anchorMin=selection.anchorMax=new Vector2(0,1);selection.pivot=new Vector2(.5f,0);
            selection.sizeDelta=new Vector2(110.7f,110.7f);selection.anchoredPosition=new Vector2(55,-114.35f);
            ((RectTransform)item.transform).sizeDelta=new Vector2(110,182);item.ring.progress=0;item.ring.track=new Color32(58,53,63,255);item.ring.fill=new Color32(52,255,78,255);
            EditorUtility.SetDirty(item);
        }
        static void FixUI(GlitterApp app)
        {
            app.paletteScroll.enabled=false;var clip=app.paletteScroll.viewport;clip.anchorMin=Vector2.zero;clip.anchorMax=Vector2.one;clip.offsetMin=Vector2.zero;clip.offsetMax=new Vector2(0,8);
            app.paletteContent.anchoredPosition=new Vector2(0,-8);
            var motion=app.paletteScroll.GetComponent<GlitterPaletteScroll>();if(motion==null)motion=app.paletteScroll.gameObject.AddComponent<GlitterPaletteScroll>();
            app.paletteMotion=motion;motion.app=app;motion.content=app.paletteContent;
            var edge=app.paletteScroll.transform.Find("EdgeFeedback");
            if(edge==null)
            {
                var go=new GameObject("EdgeFeedback",typeof(RectTransform),typeof(CanvasRenderer),typeof(GlitterPaletteEdgeGraphic));go.transform.SetParent(app.paletteScroll.transform,false);edge=go.transform;
            }
            var r=(RectTransform)edge;r.anchorMin=r.anchorMax=new Vector2(0,1);r.pivot=new Vector2(0,1);r.anchoredPosition=new Vector2(0,6);r.sizeDelta=new Vector2(720,188);
            motion.edgeGraphic=edge.GetComponent<GlitterPaletteEdgeGraphic>();motion.edgeGraphic.raycastTarget=false;
            app.gamePage.transform.Find("PaletteBackground").GetComponent<Image>().color=new Color(206f/224,203f/215,243f/247);
            foreach(var item in app.paletteItems)FixItem(item);
            EditorUtility.SetDirty(app);EditorUtility.SetDirty(motion);
        }
    }
}
