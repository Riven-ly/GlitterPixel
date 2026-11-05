using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

namespace GlitterPixel.Editor
{
    public static class GlitterEconomyAuthoring
    {
        const string Base="Assets/GlitterPixel/";
        [MenuItem("Glitter Pixel/Apply 14 economy presentation")]
        public static void Apply()
        {
            string path=Base+"Prefabs/GlitterPixelUI.prefab";var root=PrefabUtility.LoadPrefabContents(path);BindDefaults(root.GetComponent<GlitterApp>());PrefabUtility.SaveAsPrefabAsset(root,path);PrefabUtility.UnloadPrefabContents(root);
            BindDefaults(Object.FindObjectOfType<GlitterApp>());EditorSceneManager.SaveScene(UnityEngine.SceneManagement.SceneManager.GetActiveScene());AssetDatabase.SaveAssets();
            Debug.Log("[GlitterPixel 14] Original purchase/unlock/receipt layouts saved to existing static UI.");
        }
        [MenuItem("Glitter Pixel/Observe 14 coin purchase")]
        public static void ObservePurchase()
        {var app=Object.FindObjectOfType<GlitterApp>();app.gameObject.AddComponent<GlitterFillObservation>().BeginReceipt(app,"buy","bomb");}
        [MenuItem("Glitter Pixel/Observe 14 free receipt")]
        public static void ObserveFree()
        {var app=Object.FindObjectOfType<GlitterApp>();app.gameObject.AddComponent<GlitterFillObservation>().BeginReceipt(app,"free","hint");}
        [MenuItem("Glitter Pixel/Observe 14 receipt pause")]
        public static void ObservePause()
        {var app=Object.FindObjectOfType<GlitterApp>();app.gameObject.AddComponent<GlitterFillObservation>().BeginReceipt(app,"cancel","bomb");}
        [MenuItem("Glitter Pixel/Observe 14 purchased receipt layers")]
        public static void ObserveLayers()
        {var app=Object.FindObjectOfType<GlitterApp>();app.gameObject.AddComponent<GlitterFillObservation>().BeginReceipt(app,"layers","bomb");}
        static RectTransform Find(Transform root,string name)=>(RectTransform)root.Find(name);
        static void Position(RectTransform r,float x,float y,float width,float height)
        {r.anchorMin=r.anchorMax=new Vector2(0,1);r.pivot=new Vector2(0,1);r.anchoredPosition=new Vector2(x,-y);r.sizeDelta=new Vector2(width,height);}
        static RectTransform Child(Transform parent,string name)
        {
            var existing=parent.Find(name);if(existing!=null)return (RectTransform)existing;
            var rect=new GameObject(name,typeof(RectTransform)).GetComponent<RectTransform>();rect.SetParent(parent,false);return rect;
        }
        static Sprite Sprite(string path)=>AssetDatabase.LoadAssetAtPath<Sprite>(Base+"Resources/Original/"+path+".png");
        static Sprite Sliced(string name,string original,int border)
        {
            Directory.CreateDirectory(Base+"UI");string path=Base+"UI/"+name+".asset";var sprite=AssetDatabase.LoadAssetAtPath<Sprite>(path);if(sprite!=null)return sprite;
            var texture=AssetDatabase.LoadAssetAtPath<Texture2D>(Base+"Resources/Original/"+original+".png");
            sprite=UnityEngine.Sprite.Create(texture,new Rect(0,0,texture.width,texture.height),new Vector2(.5f,.5f),100,0,SpriteMeshType.FullRect,new Vector4(border,border,border,border));AssetDatabase.CreateAsset(sprite,path);return sprite;
        }
        static CanvasGroup Opacity(GameObject go)
        {var group=go.GetComponent<CanvasGroup>();if(group==null)group=go.AddComponent<CanvasGroup>();group.alpha=1;return group;}
        static void Layer(GameObject page,int order)
        {
            var canvas=page.GetComponent<Canvas>();if(canvas==null)canvas=page.AddComponent<Canvas>();canvas.sortingOrder=order;
            if(page.GetComponent<GraphicRaycaster>()==null)page.AddComponent<GraphicRaycaster>();
            var serialized=new SerializedObject(canvas);serialized.FindProperty("m_OverrideSorting").boolValue=true;serialized.ApplyModifiedPropertiesWithoutUndo();EditorUtility.SetDirty(canvas);
        }
        static void Stroke(Text text,Color color,float size)
        {
            foreach(var old in text.GetComponents<Outline>())Object.DestroyImmediate(old);
            var stroke=text.GetComponent<GlitterTextOutline>();if(stroke==null)stroke=text.gameObject.AddComponent<GlitterTextOutline>();stroke.stroke=color;stroke.radius=size;
            text.alignByGeometry=false;text.verticalOverflow=VerticalWrapMode.Overflow;text.raycastTarget=false;
        }
        static void ButtonStyle(Button button)
        {button.navigation=new Navigation{mode=Navigation.Mode.None};var colors=button.colors;colors.normalColor=colors.highlightedColor=Color.white;colors.pressedColor=new Color(.92f,.92f,.92f);colors.disabledColor=new Color(.72f,.72f,.72f);colors.fadeDuration=0;button.colors=colors;}
        static void Close(Transform parent,string name,UnityEngine.Events.UnityAction action)
        {
            var r=Child(parent,name);Position(r,540,12,74,74);var image=r.GetComponent<Image>();if(image==null)image=r.gameObject.AddComponent<Image>();image.sprite=Sprite("assets/ui/retention/profile/btn_guanbi");image.raycastTarget=true;
            var button=r.GetComponent<Button>();if(button==null)button=r.gameObject.AddComponent<Button>();button.targetGraphic=image;button.onClick=new Button.ButtonClickedEvent();UnityEventTools.AddPersistentListener(button.onClick,action);ButtonStyle(button);
        }
        public static void BindDefaults(GlitterApp app)
        {
            string adPath=Base+"Resources/Original/assets/ui/daily/img_guangaotubiao.png";
            var adImporter=(TextureImporter)AssetImporter.GetAtPath(adPath);
            if(adImporter.textureType!=TextureImporterType.Sprite){adImporter.textureType=TextureImporterType.Sprite;adImporter.spriteImportMode=SpriteImportMode.Single;adImporter.alphaIsTransparency=true;adImporter.mipmapEnabled=true;adImporter.filterMode=FilterMode.Trilinear;adImporter.SaveAndReimport();}
            var view=app.GetComponent<GlitterEconomyView>();if(view==null)view=app.gameObject.AddComponent<GlitterEconomyView>();view.app=app;app.economyView=view;
            Layer(app.purchasePanel,80);Layer(app.unlockPanel,80);Layer(app.rewardPanel,70);
            view.purchaseCard=Find(app.purchasePanel.transform,"PurchaseCard");view.unlockCard=Find(app.unlockPanel.transform,"UnlockCard");
            view.purchaseShade=app.purchasePanel.transform.Find("Shade").GetComponent<Image>();view.unlockShade=app.unlockPanel.transform.Find("Shade").GetComponent<Image>();view.receiptShade=app.rewardPanel.transform.Find("Shade").GetComponent<Image>();
            view.purchaseShade.color=view.unlockShade.color=new Color(0,0,0,.8f);Opacity(app.rewardPanel).alpha=1;
            var panel=Sliced("ToolPurchasePanel","assets/ui/gameplay/tool_purchase/panel",30);view.purchaseCard.GetComponent<Image>().sprite=panel;view.unlockCard.GetComponent<Image>().sprite=panel;
            view.purchaseCard.GetComponent<Image>().type=view.unlockCard.GetComponent<Image>().type=Image.Type.Sliced;
            Close(view.purchaseCard,"Close",app.ClosePurchase);Close(view.unlockCard,"Close",app.AcceptUnlock);
            var invented=view.unlockCard.Find("Continue");if(invented!=null)Object.DestroyImmediate(invented.gameObject);
            Position(app.unlockIcon.rectTransform,250,191,124,124);
            view.buyButton=Find(view.purchaseCard,"Buy");view.freeButton=Find(view.purchaseCard,"FreeReward");
            view.buyButton.GetComponent<Image>().sprite=Sliced("ToolBuyButton","assets/ui/gameplay/tool_purchase/buy_button",26);view.freeButton.GetComponent<Image>().sprite=Sliced("ToolClaimButton","assets/ui/gameplay/tool_purchase/ad_button",26);
            view.buyButton.GetComponent<Image>().type=view.freeButton.GetComponent<Image>().type=Image.Type.Sliced;ButtonStyle(view.buyButton.GetComponent<Button>());ButtonStyle(view.freeButton.GetComponent<Button>());
            view.priceRow=Child(view.buyButton,"Content");view.freeRow=Child(view.freeButton,"Content");Position(view.priceRow,10,3,248,104);Position(view.freeRow,18,6,248,104);
            view.buyIcon=view.buyButton.GetComponentsInChildren<Image>(true).Single(i=>i.name=="Coin");view.buyIcon.transform.SetParent(view.priceRow,false);Position(view.buyIcon.rectTransform,0,24,54,56);
            var ad=Child(view.freeRow,"Icon");Position(ad,0,25.5f,57,53);view.freeIcon=ad.GetComponent<Image>();if(view.freeIcon==null)view.freeIcon=ad.gameObject.AddComponent<Image>();view.freeIcon.sprite=Sprite("assets/ui/daily/img_guangaotubiao");view.freeIcon.raycastTarget=false;
            app.purchasePrice.transform.SetParent(view.priceRow,false);app.purchaseFree.transform.SetParent(view.freeRow,false);app.purchasePrice.alignment=app.purchaseFree.alignment=TextAnchor.MiddleLeft;
            app.purchaseFree.text="CLAIM";app.purchaseQuantity.text="×2";
            Stroke(app.purchaseTitle,new Color32(58,63,159,255),4);Stroke(app.purchaseQuantity,Color.white,4);Stroke(app.purchasePrice,new Color32(76,136,19,255),4);Stroke(app.purchaseFree,new Color32(173,54,13,255),4);
            Stroke(app.unlockTitle,new Color32(58,63,159,255),4);Stroke(app.rewardAmount,Color.white,4);
            app.purchaseDescription.alignByGeometry=app.unlockDescription.alignByGeometry=false;
            view.receiptIconOpacity=Opacity(app.rewardIcon.gameObject);view.receiptAmountOpacity=Opacity(app.rewardAmount.gameObject);
            app.rewardIcon.rectTransform.pivot=app.rewardAmount.rectTransform.pivot=new Vector2(.5f,.5f);
            for(int i=0;i<app.toolBadges.Length;i++)
            {Position(app.toolBadges[i].rectTransform,58,56,32,34);app.toolCounts[i].fontSize=20;Stroke(app.toolCounts[i],new Color32(167,48,54,255),1);}
            view.LayoutPurchase(true);view.LayoutUnlock();EditorUtility.SetDirty(view);EditorUtility.SetDirty(app);
        }
    }
}
