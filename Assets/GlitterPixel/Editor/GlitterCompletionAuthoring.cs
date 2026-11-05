using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

namespace GlitterPixel.Editor
{
    public static partial class GlitterFeedbackAuthoring
    {
        [MenuItem("Glitter Pixel/Apply 19 completion presentation")]
        public static void ApplyCompletionPresentation()
        {
            var prefab=PrefabUtility.LoadPrefabContents(Base+"Prefabs/GlitterPixelUI.prefab");BindCompletionPresentation(prefab.GetComponent<GlitterApp>());PrefabUtility.SaveAsPrefabAsset(prefab,Base+"Prefabs/GlitterPixelUI.prefab");PrefabUtility.UnloadPrefabContents(prefab);
            BindCompletionPresentation(Object.FindObjectOfType<GlitterApp>());EditorSceneManager.SaveScene(UnityEngine.SceneManagement.SceneManager.GetActiveScene());AssetDatabase.SaveAssets();Debug.Log("[GlitterPixel 19.3] Static transition and procedural fireworks saved.");
        }
        static RectTransform CompletionLayer(GlitterApp app,string name,int order)
        {
            var root=Child(app.transform,name,0,0,720,1280);root.anchorMin=Vector2.zero;root.anchorMax=Vector2.one;root.offsetMin=root.offsetMax=Vector2.zero;var canvas=root.GetComponent<Canvas>();if(canvas==null)canvas=root.gameObject.AddComponent<Canvas>();var serialized=new SerializedObject(canvas);serialized.FindProperty("m_OverrideSorting").boolValue=true;serialized.FindProperty("m_SortingOrder").intValue=order;serialized.ApplyModifiedPropertiesWithoutUndo();EditorUtility.SetDirty(canvas);return root;
        }
        public static void BindCompletionPresentation(GlitterApp app)
        {
            var background=CompletionLayer(app,"CompletionTransitionBackground",-50);var rect=Child(background,"Backdrop",0,0,720,1280);rect.anchorMin=Vector2.zero;rect.anchorMax=Vector2.one;rect.offsetMin=rect.offsetMax=Vector2.zero;var image=rect.GetComponent<Image>();if(image==null)image=rect.gameObject.AddComponent<Image>();image.sprite=AssetDatabase.LoadAssetAtPath<Sprite>(Base+"Resources/Original/assets/ui/home/img_bj.png");image.raycastTarget=false;image.type=Image.Type.Simple;background.gameObject.SetActive(false);app.completionTransitionBackground=background.gameObject;
            var fireworks=CompletionLayer(app,"CompletionFireworks",50);if(fireworks.GetComponent<CanvasRenderer>()==null)fireworks.gameObject.AddComponent<CanvasRenderer>();var graphic=fireworks.GetComponent<GlitterCompletionFireworks>();if(graphic==null)graphic=fireworks.gameObject.AddComponent<GlitterCompletionFireworks>();graphic.raycastTarget=false;graphic.maskable=false;fireworks.gameObject.SetActive(false);app.completionFireworks=graphic;
            app.completionBoardClip=app.board.viewport.GetComponentInParent<RectMask2D>(true);var chrome=new List<GameObject>{app.gamePage.transform.Find("WhiteBackground").gameObject,app.gamePage.transform.Find("ReservedBottomBackground").gameObject,app.gamePage.transform.Find("PaletteBackground").gameObject,app.gamePage.transform.Find("CoinBalance").gameObject,app.settingsEntry,app.zoomButton,app.skinButton,app.cycleButton,app.progressView.gameObject,app.paletteScroll.gameObject};foreach(var button in app.toolButtons)chrome.Add(button.gameObject);app.completionGameplayChrome=chrome.ToArray();
            EditorUtility.SetDirty(app);EditorUtility.SetDirty(graphic);
        }
    }
}
