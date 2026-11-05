using System.IO;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.UI;

namespace GlitterPixel.Editor
{
    public static class GlitterPreferencesAuthoring
    {
        const string Base="Assets/GlitterPixel/";
        [MenuItem("Glitter Pixel/Apply 16 preferences lifecycle")]
        public static void Apply()
        {
            string path=Base+"Prefabs/GlitterPixelUI.prefab";var root=PrefabUtility.LoadPrefabContents(path);BindDefaults(root.GetComponent<GlitterApp>());PrefabUtility.SaveAsPrefabAsset(root,path);PrefabUtility.UnloadPrefabContents(root);
            BindDefaults(Object.FindObjectOfType<GlitterApp>());EditorSceneManager.SaveScene(UnityEngine.SceneManagement.SceneManager.GetActiveScene());AssetDatabase.SaveAssets();Debug.Log("[GlitterPixel 16] Static preferences, skin list and gameplay shader variants saved.");
        }
        [MenuItem("Glitter Pixel/Observe 16 preferences lifecycle")]
        public static void Observe()
        {var app=Object.FindObjectOfType<GlitterApp>();app.gameObject.AddComponent<GlitterFillObservation>().BeginPreferences(app);}
        static RectTransform Child(Transform parent,string name)
        {var found=parent.Find(name);if(found!=null)return (RectTransform)found;var r=new GameObject(name,typeof(RectTransform)).GetComponent<RectTransform>();r.SetParent(parent,false);return r;}
        static void Rect(RectTransform r,float x,float y,float w,float h)
        {r.anchorMin=r.anchorMax=new Vector2(0,1);r.pivot=new Vector2(0,1);r.anchoredPosition=new Vector2(x,-y);r.sizeDelta=new Vector2(w,h);}
        static Sprite Sprite(string path)=>AssetDatabase.LoadAssetAtPath<Sprite>(Base+"Resources/Original/"+path+".png");
        static Sprite Sliced(string name,string source,Vector4 border)
        {
            string path=Base+"UI/"+name+".asset";Directory.CreateDirectory(Base+"UI");var sprite=AssetDatabase.LoadAssetAtPath<Sprite>(path);if(sprite!=null)return sprite;
            var texture=AssetDatabase.LoadAssetAtPath<Texture2D>(Base+"Resources/Original/"+source+".png");sprite=UnityEngine.Sprite.Create(texture,new UnityEngine.Rect(0,0,texture.width,texture.height),new Vector2(.5f,.5f),100,0,SpriteMeshType.FullRect,border);AssetDatabase.CreateAsset(sprite,path);return sprite;
        }
        static void TextStyle(Text text,int size,Color color,Color? stroke=null,float radius=0)
        {
            text.fontSize=size;text.color=color;text.alignByGeometry=false;text.verticalOverflow=VerticalWrapMode.Overflow;text.raycastTarget=false;
            foreach(var old in text.GetComponents<Outline>())Object.DestroyImmediate(old);
            if(stroke.HasValue){var outline=text.GetComponent<GlitterTextOutline>();if(outline==null)outline=text.gameObject.AddComponent<GlitterTextOutline>();outline.stroke=stroke.Value;outline.radius=radius;}
        }
        static void Click(Button button,UnityEngine.Events.UnityAction callback,bool colored=false)
        {button.onClick=new Button.ButtonClickedEvent();UnityEventTools.AddPersistentListener(button.onClick,callback);button.navigation=new Navigation{mode=Navigation.Mode.None};button.transition=colored?Selectable.Transition.ColorTint:Selectable.Transition.None;}
        static void Page(GameObject page,int layer,UnityEngine.Events.UnityAction close)
        {
            var canvas=page.GetComponent<Canvas>();if(canvas==null)canvas=page.AddComponent<Canvas>();canvas.sortingOrder=layer;if(page.GetComponent<GraphicRaycaster>()==null)page.AddComponent<GraphicRaycaster>();var serialized=new SerializedObject(canvas);serialized.FindProperty("m_OverrideSorting").boolValue=true;serialized.ApplyModifiedPropertiesWithoutUndo();EditorUtility.SetDirty(canvas);
            var shade=page.transform.Find("Shade");shade.GetComponent<Image>().color=new Color(0,0,0,.8f);var input=shade.GetComponent<GlitterDialogShade>();if(input==null)input=shade.gameObject.AddComponent<GlitterDialogShade>();input.pressed=new UnityEngine.Events.UnityEvent();UnityEventTools.AddPersistentListener(input.pressed,close);
        }
        static ShaderVariantCollection Warmup()
        {
            string path=Base+"Materials/GameplayShaders.shadervariants";var collection=AssetDatabase.LoadAssetAtPath<ShaderVariantCollection>(path);if(collection==null){collection=new ShaderVariantCollection();AssetDatabase.CreateAsset(collection,path);}
            foreach(string name in new[]{"Gem","Yarn","Shimmer","GemComposite","ShimmerPalette","ShimmerLiquid","ParticlesAdditive"})
            {var shader=Shader.Find("GlitterPixel/"+name);collection.Add(new ShaderVariantCollection.ShaderVariant(shader,PassType.Normal));collection.Add(new ShaderVariantCollection.ShaderVariant(shader,PassType.Normal,"UNITY_UI_CLIP_RECT"));}
            EditorUtility.SetDirty(collection);return collection;
        }
        public static void BindDefaults(GlitterApp app)
        {
            var view=app.GetComponent<GlitterPreferencesView>();if(view==null)view=app.gameObject.AddComponent<GlitterPreferencesView>();view.app=app;app.preferencesView=view;app.gameplayShaders=Warmup();
            Page(app.settingsPanel,200,app.CloseSettings);Page(app.skinPanel,80,app.CloseSkins);
            view.settingsCard=(RectTransform)app.settingsPanel.transform.Find("Panel");var panel=view.settingsCard;panel.GetComponent<Image>().sprite=Sliced("SettingsPanel","assets/ui/settings/img_diban",new Vector4(24,24,24,100));panel.GetComponent<Image>().type=Image.Type.Sliced;panel.GetComponent<Image>().raycastTarget=true;
            view.settingsOpacity=app.settingsPanel.GetComponent<CanvasGroup>();if(view.settingsOpacity==null)view.settingsOpacity=app.settingsPanel.AddComponent<CanvasGroup>();view.settingsOpacity.alpha=1;
            Rect((RectTransform)panel.Find("InnerPanel"),20,131,622,414);panel.Find("InnerPanel").GetComponent<Image>().type=Image.Type.Simple;
            var title=panel.Find("Title").GetComponent<Text>();Rect(title.rectTransform,110,11,442,86);TextStyle(title,50,Color.white,new Color32(126,57,185,255),2);
            var close=panel.Find("Close").GetComponent<Button>();Rect((RectTransform)close.transform,567,9,80,80);Click(close,app.CloseSettings);
            string[] labels={"Vibration","Sound","Highlight selected cells","Auto-switch colors"},icons={"img_zhendong","img_shengyin","img_gaoliang","img_qiehuan"};
            for(int i=0;i<4;i++)
            {
                float y=153+i*98;var icon=panel.Find("Icon"+i).GetComponent<Image>();icon.sprite=Sprite("assets/ui/settings/"+icons[i]);Rect(icon.rectTransform,69,y,60,60);icon.preserveAspect=true;
                var label=app.settingLabels[i];label.text=labels[i];Rect(label.rectTransform,158,y,340,60);TextStyle(label,30,new Color32(126,104,99,255));label.alignment=TextAnchor.MiddleLeft;
                Rect(app.settingTracks[i].rectTransform,498,y+3,108,54);app.settingTracks[i].GetComponent<Button>().transition=Selectable.Transition.None;
                Rect(app.settingKnobs[i].rectTransform,57,3,48,48);app.settingKnobs[i].preserveAspect=true;
                if(i<3)Rect((RectTransform)panel.Find("Divider"+i),49,228+i*98,562,4);
            }
            view.homeAction=panel.Find("Exit").gameObject;view.continueAction=panel.Find("Continue").gameObject;Click(view.homeAction.GetComponent<Button>(),app.ReturnHomeFromSettings);Click(view.continueAction.GetComponent<Button>(),app.CloseSettings);
            var home=view.homeAction.transform.Find("Caption").GetComponent<Text>();home.text="Home";TextStyle(home,42,Color.white,new Color(0,0,0,.06f),1);Rect(home.rectTransform,0,0,298,118);
            var resume=view.continueAction.transform.Find("Caption").GetComponent<Text>();TextStyle(resume,42,Color.white,new Color(0,0,0,.06f),1);Rect(resume.rectTransform,0,0,298,118);view.LayoutSettings(false);
            view.skinCard=(RectTransform)app.skinPanel.transform.Find("SkinList");var skin=view.skinCard;skin.GetComponent<Image>().sprite=Sliced("SkinPanel","assets/ui/gameplay/skins/picker_panel",Vector4.one*56);skin.GetComponent<Image>().type=Image.Type.Sliced;skin.GetComponent<Image>().raycastTarget=true;
            var skinClose=skin.Find("Close").GetComponent<Button>();Rect((RectTransform)skinClose.transform,570,-6,74,74);Click(skinClose,app.CloseSkins);
            var scroll=Child(skin,"SkinScroll");Rect(scroll,25,70,580,444);var scroller=scroll.GetComponent<ScrollRect>();if(scroller==null)scroller=scroll.gameObject.AddComponent<ScrollRect>();scroller.horizontal=false;scroller.vertical=true;scroller.movementType=ScrollRect.MovementType.Clamped;
            var viewport=Child(scroll,"Viewport");Rect(viewport,0,0,580,444);if(viewport.GetComponent<RectMask2D>()==null)viewport.gameObject.AddComponent<RectMask2D>();var rows=Child(viewport,"Rows");Rect(rows,0,0,580,444);scroller.viewport=viewport;scroller.content=rows;
            view.skinUses=new Button[3];view.skinUseLabels=new Text[3];string[] names={"Gem","Yarn","Shimmer"};
            for(int i=0;i<3;i++)
            {
                var row=skin.Find(names[i])??rows.Find(names[i]);row.SetParent(rows,false);Rect((RectTransform)row,0,i*152,580,140);row.GetComponent<Image>().sprite=Sliced("SkinRow","assets/ui/gameplay/skins/picker_row",Vector4.one*20);row.GetComponent<Image>().type=Image.Type.Sliced;row.GetComponent<Image>().raycastTarget=true;
                var invented=row.Find("FillVariant");if(invented!=null)Object.DestroyImmediate(invented.gameObject);
                var name=row.Find("Name").GetComponent<Text>();Rect(name.rectTransform,160,40,185,60);TextStyle(name,35,new Color32(86,81,122,255));name.alignment=TextAnchor.MiddleLeft;
                var use=row.Find("Use").GetComponent<Button>();view.skinUses[i]=use;var useImage=use.GetComponent<Image>();useImage.sprite=Sliced("SkinUse","assets/ui/gameplay/skins/use_button",Vector4.one*24);useImage.type=Image.Type.Sliced;
                var colors=use.colors;colors.normalColor=colors.highlightedColor=colors.disabledColor=Color.white;colors.pressedColor=new Color(.93f,.93f,.93f);colors.fadeDuration=0;use.colors=colors;var group=use.GetComponent<CanvasGroup>();if(group==null)use.gameObject.AddComponent<CanvasGroup>();
                var caption=use.transform.Find("Caption").GetComponent<Text>();view.skinUseLabels[i]=caption;Rect(caption.rectTransform,0,0,196,87);TextStyle(caption,36,Color.white,new Color32(76,136,19,255),4);
            }
            view.useTexture=Sliced("SkinUse","assets/ui/gameplay/skins/use_button",Vector4.one*24);view.inUseTexture=Sliced("SkinInUse","assets/ui/gameplay/skins/active_button",Vector4.one*24);
            view.skinStatus=skin.Find("ComingSoon").GetComponent<Text>();Rect(view.skinStatus.rectTransform,35,544,560,76);TextStyle(view.skinStatus,35,new Color32(110,90,185,255));
            view.skinEntryOpacity=new CanvasGroup[2];var entries=new[]{app.skinButton,app.cycleButton};for(int i=0;i<2;i++){var group=entries[i].GetComponent<CanvasGroup>();if(group==null)group=entries[i].AddComponent<CanvasGroup>();view.skinEntryOpacity[i]=group;}
            view.LayoutSkins();EditorUtility.SetDirty(view);EditorUtility.SetDirty(app);
        }
    }
}
