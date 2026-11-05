using System.Linq;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

namespace GlitterPixel.Editor
{
    public static partial class GlitterFeedbackAuthoring
    {
        [MenuItem("Glitter Pixel/Apply 20 Gallery detail")]
        public static void ApplyGalleryDetail()
        {
            var prefab=PrefabUtility.LoadPrefabContents(Base+"Prefabs/GlitterPixelUI.prefab");BindGalleryDetail(prefab.GetComponent<GlitterApp>());PrefabUtility.SaveAsPrefabAsset(prefab,Base+"Prefabs/GlitterPixelUI.prefab");PrefabUtility.UnloadPrefabContents(prefab);
            BindGalleryDetail(Object.FindObjectOfType<GlitterApp>());EditorSceneManager.SaveScene(UnityEngine.SceneManagement.SceneManager.GetActiveScene());AssetDatabase.SaveAssets();Debug.Log("[GlitterPixel20.5] Independent static ArtworkDetail, source effect/layers/loading/retry/actions/feedback saved.");
        }
        static void GalleryFull(RectTransform rect){rect.anchorMin=Vector2.zero;rect.anchorMax=Vector2.one;rect.offsetMin=rect.offsetMax=Vector2.zero;}
        static void GalleryTopLeft(RectTransform rect,float x,float y){rect.pivot=new Vector2(0,1);rect.anchoredPosition=new Vector2(x,-y);}
        public static void BindGalleryDetail(GlitterApp app)
        {
            var gallery=app.galleryView;var root=Child(app.galleryPage.transform,"ArtworkDetail",0,0,720,1280);GalleryFull(root);foreach(var child in root.Cast<Transform>().ToArray())Object.DestroyImmediate(child.gameObject);
            var view=root.GetComponent<GlitterGalleryDetailView>();if(view==null)view=root.gameObject.AddComponent<GlitterGalleryDetailView>();view.gallery=gallery;gallery.detail=view;
            var shade=UIBox(root,"Shade",0,0,720,1280);GalleryFull(shade);var shadeImage=shade.gameObject.AddComponent<Image>();shadeImage.color=new Color(0,0,0,.82f);var shadeButton=shade.gameObject.AddComponent<Button>();shadeButton.targetGraphic=shadeImage;shadeButton.transition=Selectable.Transition.None;shadeButton.navigation=new Navigation{mode=Navigation.Mode.None};view.shadeOpacity=Opacity(shade);
            var effect=UIBox(root,"BacklightAndStars",0,0,720,1280);GalleryFull(effect);view.effect=effect.gameObject.AddComponent<GlitterGalleryDetailEffect>();view.effect.app=app;view.effect.raycastTarget=false;view.effect.maskable=false;view.effectOpacity=Opacity(effect);
            view.panel=UIBox(root,"ArtworkPanel",55,282,610,666,true);var panelHit=view.panel.gameObject.AddComponent<Image>();panelHit.color=Color.clear;panelHit.raycastTarget=true;
            CompletionImage(view.panel,"Base","assets/ui/completion/img_huakuang_di",16,68,578,578);view.artworkClip=UIBox(view.panel,"ArtworkClip",36,96,538,538);view.artworkClip.gameObject.AddComponent<RectMask2D>();var white=UIBox(view.artworkClip,"WhiteBackground",0,0,538,538).gameObject.AddComponent<Image>();white.color=Color.white;white.raycastTarget=false;
            var artwork=UIBox(view.artworkClip,"Artwork",0,0,538,538,true);artwork.anchorMin=artwork.anchorMax=new Vector2(.5f,.5f);artwork.anchoredPosition=Vector2.zero;view.artwork=artwork.gameObject.AddComponent<RawImage>();view.artwork.raycastTarget=false;view.artwork.enabled=false;
            var loading=UIBox(view.artworkClip,"Loading",0,0,538,538);view.loading=loading.gameObject;CompletionText(loading,"LoadingText","Loading...",0,0,538,538,34,new Color32(135,69,29,255));loading.gameObject.SetActive(false);
            var retryPanel=GalleryPanel(app,view.artworkClip,"RetryButton",new Rect(177,235,184,68),new Color32(255,248,230,255),24,3);retryPanel.borderColor=new Color32(230,132,50,255);retryPanel.raycastTarget=true;view.retry=retryPanel.gameObject.AddComponent<Button>();view.retry.targetGraphic=retryPanel;view.retry.transition=Selectable.Transition.None;view.retry.navigation=new Navigation{mode=Navigation.Mode.None};UnityEventTools.AddPersistentListener(view.retry.onClick,view.Retry);CompletionText(view.retry.transform,"Caption","Retry",0,0,184,68,28,new Color32(135,69,29,255));view.retry.gameObject.SetActive(false);
            CompletionImage(view.panel,"Frame","assets/ui/completion/img_huakuang",0,0,610,666);
            var close=CompletionButton(root,"CloseButton","assets/ui/daily/btn_anniudi_yuan",new Rect(626,250,64,64),view.Close);view.closeButton=(RectTransform)close.transform;GalleryTopLeft(view.closeButton,626,250);var cross=UIBox(close.transform,"CloseIcon",0,0,64,64).gameObject.AddComponent<GlitterGalleryCloseGraphic>();cross.app=app;cross.raycastTarget=false;
            view.save=CompletionButton(root,"DownloadButton","assets/ui/completion/btn_baocun",new Rect(72,860,70,70),view.SaveArtwork);view.saveButton=(RectTransform)view.save.transform;GalleryTopLeft(view.saveButton,72,860);
            view.share=HomeHit(root,"ShareButton",new Rect(578,860,70,70),view.ShareArtwork);view.shareButton=(RectTransform)view.share.transform;var circle=CompletionImage(view.share.transform,"CircleBackground","assets/ui/completion/btn_baocun",0,0,70,70);circle.material=CompletionMaterial("GalleryShareCircle",1);var icon=CompletionImage(view.share.transform,"Icon","assets/ui/completion/img_fenxiang",17,14,36,42);icon.material=CompletionMaterial("GalleryShareWhite",0);
            view.feedbackPanel=GalleryPanel(app,root,"Feedback",new Rect(205,1092,310,58),new Color32(73,190,83,242),24);view.feedback=view.feedbackPanel.rectTransform;view.feedbackOpacity=Opacity(view.feedback);view.feedbackText=CompletionText(view.feedback,"Message","Saved to album",0,0,310,58,24,Color.white);view.feedback.gameObject.SetActive(false);
            view.Layout();root.gameObject.SetActive(false);EditorUtility.SetDirty(view);EditorUtility.SetDirty(gallery);EditorUtility.SetDirty(app);
        }
    }
}
