using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

namespace GlitterPixel.Editor
{
    public static partial class GlitterFeedbackAuthoring
    {
        const string Base="Assets/GlitterPixel/";
        [MenuItem("Glitter Pixel/Apply 18 hard level introduction")]
        public static void Apply()
        {
            var prefab=PrefabUtility.LoadPrefabContents(Base+"Prefabs/GlitterPixelUI.prefab");BindHardIntro(prefab.GetComponent<GlitterApp>());PrefabUtility.SaveAsPrefabAsset(prefab,Base+"Prefabs/GlitterPixelUI.prefab");PrefabUtility.UnloadPrefabContents(prefab);
            BindHardIntro(Object.FindObjectOfType<GlitterApp>());EditorSceneManager.SaveScene(UnityEngine.SceneManagement.SceneManager.GetActiveScene());AssetDatabase.SaveAssets();Debug.Log("[GlitterPixel 18.2] Static hard-level introduction saved.");
        }
        static RectTransform Child(Transform parent,string name,float x,float y,float w,float h)
        {
            var found=parent.Find(name);var rect=found==null?new GameObject(name,typeof(RectTransform)).GetComponent<RectTransform>():(RectTransform)found;
            if(found==null)rect.SetParent(parent,false);rect.anchorMin=rect.anchorMax=new Vector2(0,1);rect.pivot=new Vector2(0,1);rect.anchoredPosition=new Vector2(x,-y);rect.sizeDelta=new Vector2(w,h);return rect;
        }
        static Text Label(Transform parent,string name,string value,float x,float y,float w,float h,int size,Color color)
        {
            var rect=Child(parent,name,x,y,w,h);var text=rect.GetComponent<Text>();if(text==null)text=rect.gameObject.AddComponent<Text>();text.text=value;text.font=AssetDatabase.LoadAssetAtPath<Font>(Base+"Resources/Original/assets/fonts/XQFont-3.ttf");text.fontSize=size;text.color=color;text.alignment=TextAnchor.MiddleCenter;text.alignByGeometry=false;text.horizontalOverflow=HorizontalWrapMode.Overflow;text.verticalOverflow=VerticalWrapMode.Overflow;text.raycastTarget=false;return text;
        }
        public static void BindHardIntro(GlitterApp app)
        {
            var page=Child(app.transform,"HardLevelIntroduction",0,0,720,1280);page.anchorMin=Vector2.zero;page.anchorMax=Vector2.one;page.offsetMin=page.offsetMax=Vector2.zero;page.gameObject.SetActive(false);app.hardIntroPage=page.gameObject;
            var canvas=page.GetComponent<Canvas>();if(canvas==null)canvas=page.gameObject.AddComponent<Canvas>();var serialized=new SerializedObject(canvas);serialized.FindProperty("m_OverrideSorting").boolValue=true;serialized.FindProperty("m_SortingOrder").intValue=30;serialized.ApplyModifiedPropertiesWithoutUndo();EditorUtility.SetDirty(canvas);
            var card=Child(page,"Card",99,391,522,302);app.hardIntroCard=card;var image=card.GetComponent<Image>();if(image==null)image=card.gameObject.AddComponent<Image>();image.sprite=AssetDatabase.LoadAssetAtPath<Sprite>(Base+"Resources/Original/assets/ui/gameplay/level_intro/hard_panel.png");image.type=Image.Type.Simple;image.raycastTarget=false;
            var opacity=card.GetComponent<CanvasGroup>();if(opacity==null)opacity=card.gameObject.AddComponent<CanvasGroup>();opacity.alpha=0;opacity.interactable=false;opacity.blocksRaycasts=false;app.hardIntroOpacity=opacity;
            var title=Label(card,"Title","Hard  Level",100,13,322,70,45,Color.white);var stroke=title.GetComponent<GlitterTextOutline>();if(stroke==null)stroke=title.gameObject.AddComponent<GlitterTextOutline>();stroke.stroke=new Color32(199,11,36,255);stroke.radius=4;
            app.hardIntroMessage=Label(card,"Message","Believe  in  your  abilities\nand  keep  moving  forward!",20,131,482,108,35,new Color32(166,28,46,255));var font=app.hardIntroMessage.font;app.hardIntroMessage.lineSpacing=1-13f/(35f*font.lineHeight/font.fontSize);
            EditorUtility.SetDirty(app);
        }
    }
}
