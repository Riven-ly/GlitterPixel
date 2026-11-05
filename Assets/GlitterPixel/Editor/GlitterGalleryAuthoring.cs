using System.Linq;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.UI;

namespace GlitterPixel.Editor
{
    public static partial class GlitterFeedbackAuthoring
    {
        [MenuItem("Glitter Pixel/Apply 20 Gallery list")]
        public static void ApplyGallery()
        {
            var prefab=PrefabUtility.LoadPrefabContents(Base+"Prefabs/GlitterPixelUI.prefab");BindGallery(prefab.GetComponent<GlitterApp>());PrefabUtility.SaveAsPrefabAsset(prefab,Base+"Prefabs/GlitterPixelUI.prefab");PrefabUtility.UnloadPrefabContents(prefab);
            BindGallery(Object.FindObjectOfType<GlitterApp>());EditorSceneManager.SaveScene(UnityEngine.SceneManagement.SceneManager.GetActiveScene());AssetDatabase.SaveAssets();Debug.Log("[GlitterPixel20.3] Static Gallery: 100 source cards, Coming Soon, original header/clip/scrollbar saved.");
        }
        static void GallerySprite(string relative)
        {
            var importer=(TextureImporter)AssetImporter.GetAtPath(Base+"Resources/Original/"+relative+".png");
            importer.textureType=TextureImporterType.Sprite;importer.spriteImportMode=SpriteImportMode.Single;importer.textureCompression=TextureImporterCompression.Uncompressed;importer.mipmapEnabled=false;importer.filterMode=FilterMode.Bilinear;importer.wrapMode=TextureWrapMode.Clamp;importer.npotScale=TextureImporterNPOTScale.None;importer.alphaIsTransparency=true;importer.SaveAndReimport();
        }
        static GlitterGalleryPanel GalleryPanel(GlitterApp app,Transform parent,string name,Rect rect,Color fill,float radius,float border=0,float shadow=0)
        {
            var box=UIBox(parent,name,rect.x,rect.y,rect.width,rect.height);var graphic=box.gameObject.AddComponent<GlitterGalleryPanel>();graphic.app=app;graphic.color=fill;graphic.radius=radius;graphic.borderWidth=border;graphic.shadowSize=shadow;graphic.raycastTarget=false;return graphic;
        }
        public static void BindGallery(GlitterApp app)
        {
            GallerySprite("assets/ui/daily/btn_anniudi_yuan");GallerySprite("assets/ui/daily/img_fanhui");
            var page=(RectTransform)app.galleryPage.transform;foreach(var child in page.Cast<Transform>().ToArray())Object.DestroyImmediate(child.gameObject);
            var view=page.GetComponent<GlitterGalleryView>();if(view==null)view=page.gameObject.AddComponent<GlitterGalleryView>();view.app=app;app.galleryView=view;
            var backdrop=CompletionImage(page,"Background","assets/ui/home/img_bj",0,0,720,1280);backdrop.rectTransform.anchorMin=Vector2.zero;backdrop.rectTransform.anchorMax=Vector2.one;backdrop.rectTransform.offsetMin=backdrop.rectTransform.offsetMax=Vector2.zero;
            view.titleBase=GalleryPanel(app,page,"TitleBase",new Rect(174,27,372,61),new Color32(192,157,231,255),16,4,2).rectTransform;
            CompletionText(view.titleBase,"Title","Gallery",0,0,372,61,42,Color.white,new Color32(139,94,178,255),2);
            var back=CompletionButton(page,"BackButton","assets/ui/daily/btn_anniudi_yuan",new Rect(26,25,64,64),view.ReturnHome);view.backButton=(RectTransform)back.transform;view.backButton.pivot=new Vector2(0,1);view.backButton.anchoredPosition=new Vector2(26,-25);CompletionImage(view.backButton,"Icon","assets/ui/daily/img_fanhui",20,12,24,40);
            view.viewport=UIBox(page,"Scroll",0,151,720,1129);var surface=view.viewport.gameObject.AddComponent<Image>();surface.color=Color.clear;surface.raycastTarget=true;view.viewport.gameObject.AddComponent<RectMask2D>();
            view.content=UIBox(view.viewport,"Content",0,0,720,17982);view.scroll=view.viewport.gameObject.AddComponent<GlitterGalleryScroll>();view.scroll.gallery=view;
            const string materialPath=Base+"Materials/GalleryGray.mat";view.grayMaterial=AssetDatabase.LoadAssetAtPath<Material>(materialPath);
            if(view.grayMaterial==null){view.grayMaterial=new Material(Shader.Find("GlitterPixel/GalleryGray"));AssetDatabase.CreateAsset(view.grayMaterial,materialPath);}
            app.gameplayShaders.Add(new ShaderVariantCollection.ShaderVariant(view.grayMaterial.shader,PassType.Normal));app.gameplayShaders.Add(new ShaderVariantCollection.ShaderVariant(view.grayMaterial.shader,PassType.Normal,"UNITY_UI_CLIP_RECT"));EditorUtility.SetDirty(app.gameplayShaders);
            view.cards=new GlitterGalleryCard[100];
            for(int i=0;i<view.cards.Length;i++)
            {
                var rect=UIBox(view.content,"Level_"+(i+1).ToString("000"),15+(i%2)*352,20+(i/2)*352,338,338);var card=rect.gameObject.AddComponent<GlitterGalleryCard>();view.cards[i]=card;card.gallery=view;card.index=i;
                var hit=rect.gameObject.AddComponent<Image>();hit.color=Color.clear;hit.raycastTarget=true;card.button=rect.gameObject.AddComponent<Button>();card.button.targetGraphic=hit;card.button.transition=Selectable.Transition.None;card.button.navigation=new Navigation{mode=Navigation.Mode.None};UnityEventTools.AddPersistentListener(card.button.onClick,card.Activate);
                CompletionImage(rect,"Base","assets/ui/gallery/img_tupiandi",9,9,320,320);card.artworkClip=UIBox(rect,"ArtworkClip",18,15,302,282);card.artworkClip.gameObject.AddComponent<RectMask2D>();
                var art=UIBox(card.artworkClip,"Artwork",0,0,302,282,true);art.anchorMin=art.anchorMax=new Vector2(.5f,.5f);art.anchoredPosition=Vector2.zero;card.artwork=art.gameObject.AddComponent<RawImage>();card.artwork.raycastTarget=false;card.artwork.enabled=false;
                CompletionImage(rect,"Frame","assets/ui/gallery/img_tukuang",0,0,338,338);card.caption=CompletionText(rect,"LevelLabel","Level "+(i+1),92,300,154,35,24,new Color32(185,71,15,255));
            }
            view.comingSoon=UIBox(view.content,"ComingSoonCard",15,17620,338,338);CompletionImage(view.comingSoon,"Base","assets/ui/gallery/img_tupiandi",9,9,320,320);
            var placeholder=UIBox(view.comingSoon,"Placeholder",18,15,302,282).gameObject.AddComponent<Image>();placeholder.color=new Color32(202,195,209,235);placeholder.raycastTarget=false;
            CompletionText(view.comingSoon,"Question","?",18,52,302,207,120,new Color32(151,136,161,255));CompletionImage(view.comingSoon,"Frame","assets/ui/gallery/img_tukuang",0,0,338,338);CompletionText(view.comingSoon,"Caption","Coming Soon",25,300,288,35,24,new Color32(185,71,15,255));
            var bar=GalleryPanel(app,view.viewport,"VScrollBar",new Rect(712,0,8,1129),new Color(.1f,.1f,.1f,.6f),10);bar.cornerDetail=6;bar.raycastTarget=true;view.scroll.bar=bar.rectTransform;
            var thumb=GalleryPanel(app,bar.transform,"Grabber",new Rect(0,0,8,78),new Color(1,1,1,.4f),10);thumb.cornerDetail=6;view.scroll.thumb=thumb.rectTransform;view.scroll.thumbGraphic=thumb;
            BindGalleryDetail(app);page.gameObject.SetActive(false);EditorUtility.SetDirty(view);EditorUtility.SetDirty(app);
        }
    }
}
