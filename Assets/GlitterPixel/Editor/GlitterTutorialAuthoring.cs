using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

namespace GlitterPixel.Editor
{
    public static class GlitterTutorialAuthoring
    {
        const string Base="Assets/GlitterPixel/";
        [MenuItem("Glitter Pixel/Apply 17 static reference guide")]
        public static void Apply()
        {
            string path=Base+"Prefabs/GlitterPixelUI.prefab";var root=PrefabUtility.LoadPrefabContents(path);
            BindDefaults(root.GetComponent<GlitterApp>());PrefabUtility.SaveAsPrefabAsset(root,path);PrefabUtility.UnloadPrefabContents(root);
            BindDefaults(Object.FindObjectOfType<GlitterApp>());EditorSceneManager.SaveScene(UnityEngine.SceneManagement.SceneManager.GetActiveScene());AssetDatabase.SaveAssets();
            Debug.Log("[GlitterPixel 17] Static reference guide, source font, hand art and nine-slice saved.");
        }
        static RectTransform Child(Transform parent,string name)
        {
            var found=parent.Find(name);if(found!=null)return (RectTransform)found;
            var rt=new GameObject(name,typeof(RectTransform)).GetComponent<RectTransform>();rt.SetParent(parent,false);return rt;
        }
        static void Rect(RectTransform rt,float x,float y,float width,float height)
        {rt.anchorMin=rt.anchorMax=new Vector2(0,1);rt.pivot=new Vector2(0,1);rt.anchoredPosition=new Vector2(x,-y);rt.sizeDelta=new Vector2(width,height);}
        static Sprite PanelSprite()
        {
            Directory.CreateDirectory(Base+"UI");string path=Base+"UI/GuidePanel.asset";var sprite=AssetDatabase.LoadAssetAtPath<Sprite>(path);
            if(sprite==null)
            {
                var texture=AssetDatabase.LoadAssetAtPath<Texture2D>(Base+"Resources/Original/ui/reference_guide/assets/guide_panel.png");
                sprite=Sprite.Create(texture,new UnityEngine.Rect(0,0,texture.width,texture.height),new Vector2(.5f,.5f),100,0,SpriteMeshType.FullRect,new Vector4(55,65,57,55));AssetDatabase.CreateAsset(sprite,path);
            }
            return sprite;
        }
        static Material MaskMaterial()
        {
            string path=Base+"Materials/TutorialSpotlight.mat";var material=AssetDatabase.LoadAssetAtPath<Material>(path);
            if(material==null){material=new Material(Shader.Find("GlitterPixel/TutorialSpotlight"));AssetDatabase.CreateAsset(material,path);}return material;
        }
        public static void BindDefaults(GlitterApp app)
        {
            var page=app.guidePanel.transform;page.gameObject.SetActive(false);
            foreach(string name in new[]{"Spotlight","TextPanel","Instructions","Hand"}){var old=page.Find(name);if(old!=null)Object.DestroyImmediate(old.gameObject);}
            var canvas=page.GetComponent<Canvas>();if(canvas==null)canvas=page.gameObject.AddComponent<Canvas>();canvas.sortingOrder=1;
            var settings=new SerializedObject(canvas);settings.FindProperty("m_OverrideSorting").boolValue=true;settings.ApplyModifiedPropertiesWithoutUndo();EditorUtility.SetDirty(canvas);
            var view=page.GetComponent<GlitterReferenceGuide>();if(view==null)view=page.gameObject.AddComponent<GlitterReferenceGuide>();app.referenceGuide=view;view.canvas=app.canvas;
            view.opacity=page.GetComponent<CanvasGroup>();if(view.opacity==null)view.opacity=page.gameObject.AddComponent<CanvasGroup>();view.opacity.alpha=1;view.opacity.blocksRaycasts=false;view.opacity.interactable=false;
            if(page.GetComponent<GraphicRaycaster>()==null)page.gameObject.AddComponent<GraphicRaycaster>();
            var blocker=Child(page,"ForcedInputCapture");Rect(blocker,0,0,720,1280);blocker.anchorMin=Vector2.zero;blocker.anchorMax=Vector2.one;blocker.offsetMin=blocker.offsetMax=Vector2.zero;
            app.forcedGuideBlocker=blocker.GetComponent<Image>();if(app.forcedGuideBlocker==null)app.forcedGuideBlocker=blocker.gameObject.AddComponent<Image>();app.forcedGuideBlocker.color=Color.clear;app.forcedGuideBlocker.raycastTarget=true;blocker.gameObject.SetActive(false);
            var filter=blocker.GetComponent<GlitterGuideCaptureFilter>();if(filter==null)filter=blocker.gameObject.AddComponent<GlitterGuideCaptureFilter>();filter.app=app;
            var input=app.GetComponent<GlitterGuideInput>();if(input==null)input=app.gameObject.AddComponent<GlitterGuideInput>();input.app=app;
            view.design=Child(page,"Design1080x1920");Rect(view.design,0,0,1080,1920);view.design.localScale=Vector3.one*(2f/3);
            var mask=Child(view.design,"FocusMask");Rect(mask,0,0,1080,1920);mask.gameObject.SetActive(false);
            view.focus=mask.GetComponent<GlitterGuideMask>();if(view.focus==null)view.focus=mask.gameObject.AddComponent<GlitterGuideMask>();view.focus.template=MaskMaterial();view.focus.raycastTarget=false;view.focus.color=Color.white;
            view.panel=Child(view.design,"GuidePanel");Rect(view.panel,90,820,900,200);var image=view.panel.GetComponent<Image>();if(image==null)image=view.panel.gameObject.AddComponent<Image>();image.sprite=PanelSprite();image.type=Image.Type.Sliced;image.color=Color.white;image.raycastTarget=false;
            var label=Child(view.panel,"GuideText");Rect(label,30,27,840,146);view.label=label.GetComponent<Text>();if(view.label==null)view.label=label.gameObject.AddComponent<Text>();
            view.label.font=AssetDatabase.LoadAssetAtPath<Font>(Base+"Resources/Original/ui/reference_guide/assets/guide_cartoon.ttf");view.label.text="Select a Yarn to start coloring.";view.label.fontSize=44;
            view.label.color=new Color32(59,76,122,255);view.label.alignment=TextAnchor.MiddleCenter;view.label.horizontalOverflow=HorizontalWrapMode.Overflow;view.label.verticalOverflow=VerticalWrapMode.Overflow;view.label.alignByGeometry=false;view.label.raycastTarget=false;view.label.supportRichText=false;
            view.label.lineSpacing=1-.3f*view.label.font.fontSize/view.label.font.lineHeight;
            view.actionRows=Child(view.panel,"ZoomActions");Rect(view.actionRows,0,0,900,228);view.actionLabels=new Text[2];
            for(int i=0;i<2;i++)
            {
                var symbol=Child(view.actionRows,i==0?"ZoomInIcon":"FullPictureIcon");Rect(symbol,36,27+i*84,84,84);var icon=symbol.GetComponent<GlitterZoomIcon>();if(icon==null)icon=symbol.gameObject.AddComponent<GlitterZoomIcon>();icon.view=i==0?GlitterZoomIcon.View.ZoomIn:GlitterZoomIcon.View.FullPicture;icon.color=Color.white;icon.raycastTarget=false;
                var row=Child(view.actionRows,i==0?"ZoomInMessage":"FullPictureMessage");Rect(row,118,26+i*84,752,84);var text=row.GetComponent<Text>();if(text==null)text=row.gameObject.AddComponent<Text>();text.font=view.label.font;text.fontSize=44;text.color=view.label.color;text.lineSpacing=view.label.lineSpacing;text.alignment=TextAnchor.MiddleLeft;text.horizontalOverflow=HorizontalWrapMode.Overflow;text.verticalOverflow=VerticalWrapMode.Overflow;text.raycastTarget=false;text.supportRichText=false;text.text=i==0?"Tap here to zoom in.":"Tap here to see the full picture.";view.actionLabels[i]=text;
            }
            view.actionRows.gameObject.SetActive(false);
            var pulse=Child(view.design,"TapContactPulse");Rect(pulse,540,960,0,0);pulse.pivot=new Vector2(.5f,.5f);view.pulse=pulse.GetComponent<GlitterGuidePulse>();if(view.pulse==null)view.pulse=pulse.gameObject.AddComponent<GlitterGuidePulse>();view.pulse.raycastTarget=false;
            view.hands=new RawImage[2];var texture=AssetDatabase.LoadAssetAtPath<Texture2D>(Base+"Resources/Original/ui/reference_guide/assets/guide_hand.png");
            for(int i=0;i<2;i++)
            {var hand=Child(view.design,i==0?"HandRight":"HandLeft");Rect(hand,540,960,172,192);var raw=hand.GetComponent<RawImage>();if(raw==null)raw=hand.gameObject.AddComponent<RawImage>();raw.texture=texture;raw.raycastTarget=false;raw.uvRect=new UnityEngine.Rect(i==0?0:1,0,i==0?1:-1,1);view.hands[i]=raw;hand.gameObject.SetActive(i==0);}
            app.zoomButtonOpacity=app.zoomButton.GetComponent<CanvasGroup>();if(app.zoomButtonOpacity==null)app.zoomButtonOpacity=app.zoomButton.AddComponent<CanvasGroup>();
            var zoomButton=app.zoomButton.GetComponent<Button>();zoomButton.transition=Selectable.Transition.None;zoomButton.GetComponent<Image>().color=Color.clear;
            foreach(var shadow in zoomButton.GetComponents<Shadow>())Object.DestroyImmediate(shadow);
            var live=zoomButton.transform.Find("FourArrows").GetComponent<GlitterZoomIcon>();live.app=app;live.view=GlitterZoomIcon.View.Live;live.color=Color.white;
            var press=zoomButton.GetComponent<GlitterZoomPress>();if(press==null)press=zoomButton.gameObject.AddComponent<GlitterZoomPress>();press.button=zoomButton;press.icon=live;
            for(int i=0;i<app.toolLocks.Length;i++)
            {Rect(app.toolLocks[i].rectTransform,0,0,90,90);app.toolLocks[i].preserveAspect=false;app.toolLockLabels[i].color=new Color32(131,126,192,255);}
            BindIdleGuide(app);
            EditorUtility.SetDirty(view);EditorUtility.SetDirty(app);
        }
        static void BindIdleGuide(GlitterApp app)
        {
            var root=app.transform.Find("IdleZoomGuide");
            if(root==null)
            {
                var clone=Object.Instantiate(app.guidePanel,app.transform,false);clone.name="IdleZoomGuide";root=clone.transform;
                Object.DestroyImmediate(root.Find("ForcedInputCapture").gameObject);Object.DestroyImmediate(root.GetComponent<GraphicRaycaster>());
            }
            var guide=root.GetComponent<GlitterReferenceGuide>();app.idleZoomGuide=guide;guide.canvas=app.canvas;guide.opacity.alpha=1;guide.opacity.blocksRaycasts=false;guide.opacity.interactable=false;guide.PinchLoopSeconds=.89f;
            guide.panel.gameObject.SetActive(false);guide.focus.gameObject.SetActive(false);guide.pulse.gameObject.SetActive(false);
            for(int i=0;i<guide.hands.Length;i++)
            {
                var hand=guide.hands[i].rectTransform;hand.sizeDelta=new Vector2(172,192);hand.pivot=new Vector2((i==0?44:128)/172f,1-20f/192);hand.anchoredPosition=new Vector2(i==0?550:530,-729);hand.localScale=Vector3.one*.85f;hand.gameObject.SetActive(true);
            }
            root.gameObject.SetActive(false);EditorUtility.SetDirty(guide);
        }
    }
}
