using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

namespace GlitterPixel.Editor
{
    public static partial class GlitterFeedbackAuthoring
    {
        [MenuItem("Glitter Pixel/Apply 19 completion actions")]
        public static void ApplyCompletionActions()
        {
            var prefab=PrefabUtility.LoadPrefabContents(Base+"Prefabs/GlitterPixelUI.prefab");BindCompletionActions(prefab.GetComponent<GlitterApp>());PrefabUtility.SaveAsPrefabAsset(prefab,Base+"Prefabs/GlitterPixelUI.prefab");PrefabUtility.UnloadPrefabContents(prefab);BindCompletionActions(Object.FindObjectOfType<GlitterApp>());EditorSceneManager.SaveScene(UnityEngine.SceneManagement.SceneManager.GetActiveScene());AssetDatabase.SaveAssets();Debug.Log("[GlitterPixel 19.7.3] Static action feedback, original font and share event saved.");
        }
        public static void BindCompletionActions(GlitterApp app)
        {
            var view=app.completionView;var root=UIBox(app.completionPage.transform,"SaveFeedback",205,612,310,58);root.SetSiblingIndex(app.completionCoins.transform.GetSiblingIndex());if(root.GetComponent<CanvasRenderer>()==null)root.gameObject.AddComponent<CanvasRenderer>();var panel=root.GetComponent<GlitterCompletionActionPanel>();if(panel==null)panel=root.gameObject.AddComponent<GlitterCompletionActionPanel>();panel.app=app;panel.radius=24;panel.shadowSize=5;panel.cornerDetail=8;panel.antiAliasSize=1;panel.raycastTarget=false;panel.maskable=false;panel.color=new Color32(73,190,83,242);view.actionFeedback=root;view.actionFeedbackPanel=panel;view.actionFeedbackOpacity=Opacity(root);view.feedbackRect=new Rect(205,612,310,58);
            var label=root.Find("Label");view.actionFeedbackText=label!=null?label.GetComponent<Text>():CompletionText(root,"Label","Saved to album",16,0,278,58,25,Color.white,new Color(.25f,.16f,.28f,.35f),2);view.actionFeedbackText.horizontalOverflow=HorizontalWrapMode.Overflow;view.actionFeedbackText.verticalOverflow=VerticalWrapMode.Overflow;
            bool bound=false;for(int i=0;i<view.shareRequested.GetPersistentEventCount();i++)if(view.shareRequested.GetPersistentTarget(i)==app&&view.shareRequested.GetPersistentMethodName(i)==nameof(GlitterApp.ShareArtwork))bound=true;if(!bound)UnityEventTools.AddPersistentListener(view.shareRequested,app.ShareArtwork);root.gameObject.SetActive(false);EditorUtility.SetDirty(view);EditorUtility.SetDirty(panel);EditorUtility.SetDirty(app);
        }
    }
}
