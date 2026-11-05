using System;
using UnityEngine;
using UnityEngine.UI;

namespace GlitterPixel
{
    public sealed class GlitterGalleryDetailView : MonoBehaviour
    {
        [Serializable] class FeedbackLayout {public string text;public float width,height;}
        [Serializable] class FeedbackLayouts {public FeedbackLayout[] items;}
        public GlitterGalleryView gallery;
        public RectTransform panel,artworkClip,closeButton,saveButton,shareButton,feedback;
        public CanvasGroup shadeOpacity,effectOpacity,feedbackOpacity;
        public GlitterGalleryDetailEffect effect;
        public RawImage artwork;
        public GameObject loading;
        public Button retry,save,share;
        public GlitterGalleryPanel feedbackPanel;
        public Text feedbackText;
        public bool Showing {get;private set;}
        public bool Loading {get;private set;}
        public bool ActionsVisible {get;private set;}
        public bool ActionBusy {get;private set;}
        public int Index {get;private set;}=-1;
        public double OpenAge {get;private set;}
        public double FeedbackAge {get;private set;}=-1;
        FeedbackLayouts feedbackLayouts;
        float feedbackWidth=310;
        Texture2D ownImage;
        public void Open(int index)
        {
            Index=index;Showing=true;OpenAge=0;ActionBusy=false;FeedbackAge=-1;Loading=false;ActionsVisible=true;
            gameObject.SetActive(true);feedback.gameObject.SetActive(false);retry.gameObject.SetActive(false);loading.SetActive(false);effect.Begin();shadeOpacity.alpha=effectOpacity.alpha=0;
            var entry=gallery.cards[index].Entry;if(entry.Status=="pending")entry.Status=gallery.app.ArtworkCache.GalleryStatus(entry.Level);
            Texture2D texture=entry.Status=="stale"?null:gallery.app.ArtworkCache.LoadGalleryPreview(entry.Level,1024);
            if(texture==null)entry.Status="stale";SetImage(texture);SetLoading(false);gallery.Upgrades.Request(index);ApplyAnimation();Layout();
        }
        public void SetImage(Texture2D texture)
        {if(ownImage!=null)Destroy(ownImage);ownImage=texture;artwork.texture=texture;artwork.enabled=texture!=null;FitImage();}
        void FitImage()
        {if(ownImage==null)return;var size=artworkClip.rect.size;float fit=Mathf.Min(size.x/ownImage.width,size.y/ownImage.height);artwork.rectTransform.sizeDelta=new Vector2(ownImage.width,ownImage.height)*fit;}
        public void SetLoading(bool visible,bool actionsWhenReady=true)
        {
            Loading=visible;loading.SetActive(visible);ActionsVisible=!visible&&actionsWhenReady;save.gameObject.SetActive(ActionsVisible);share.gameObject.SetActive(ActionsVisible);save.interactable=share.interactable=ActionsVisible;retry.gameObject.SetActive(!visible&&!actionsWhenReady);
        }
        public void Retry()
        {if(!Showing)return;retry.gameObject.SetActive(false);feedback.gameObject.SetActive(false);FeedbackAge=-1;gallery.Upgrades.Request(Index);}
        public bool BeginAction(){if(!Showing||!ActionsVisible||ActionBusy)return false;ActionBusy=true;return true;}
        public void EndAction(bool success,string text){ActionBusy=false;ShowFeedback(success,text);}
        public void SaveArtwork()=>gallery.BeginDetailAction(true);
        public void ShareArtwork()=>gallery.BeginDetailAction(false);
        public void ShowFeedback(bool success,string message)
        {
            if(!Showing)return;if(feedbackLayouts==null)feedbackLayouts=JsonUtility.FromJson<FeedbackLayouts>(Resources.Load<TextAsset>("UI/GalleryFeedbackLayout").text);
            feedbackWidth=Array.Find(feedbackLayouts.items,item=>item.text==message).width;feedbackText.text=message;feedbackPanel.color=success?new Color32(73,190,83,242):new Color32(210,79,91,242);FeedbackAge=0;feedbackOpacity.alpha=1;feedback.gameObject.SetActive(true);Layout();
        }
        public void Close()
        {if(!Showing)return;gallery.app.Click();gallery.Upgrades.CancelQueued();Hide();}
        public void Hide()
        {Showing=false;Index=-1;ActionBusy=false;FeedbackAge=-1;SetImage(null);feedback.gameObject.SetActive(false);gameObject.SetActive(false);}
        static double Quad(double t)=>t*(2-t);
        static double Back(double t){double x=t-1;return 1+x*x*(2.70158*x+1.70158);}
        void ApplyAnimation()
        {shadeOpacity.alpha=(float)Quad(Math.Min(OpenAge/.18,1));effectOpacity.alpha=(float)Quad(Math.Min(OpenAge/.28,1));panel.localScale=Vector3.one*(float)(.88+.12*Back(Math.Min(OpenAge/.28,1)));}
        void Update()
        {
            if(!Showing)return;double delta=Time.unscaledDeltaTime;OpenAge+=delta;ApplyAnimation();
            if(FeedbackAge>=0){FeedbackAge+=delta;if(FeedbackAge>=2.2){FeedbackAge=-1;feedback.gameObject.SetActive(false);}else feedbackOpacity.alpha=FeedbackAge<2?1:1-(float)((FeedbackAge-2)/.2);}
            Layout();
        }
        void Place(RectTransform rect,Rect box)
        {
            var size=((RectTransform)transform).rect.size;float u=Mathf.Min(size.x/720,size.y/1280),left=(size.x-720*u)*.5f,extra=(size.y-1280*u)*.5f;
            rect.sizeDelta=box.size;rect.anchoredPosition=new Vector2(left+box.x*u+box.width*rect.pivot.x,-box.y*u-extra-box.height*(1-rect.pivot.y));
        }
        public void Layout()
        {Place(panel,new Rect(55,282,610,666));Place(closeButton,new Rect(626,250,64,64));Place(saveButton,new Rect(72,860,70,70));Place(shareButton,new Rect(578,860,70,70));Place(feedback,new Rect(205,1092,feedbackWidth,58));feedbackText.rectTransform.sizeDelta=new Vector2(feedbackWidth,58);FitImage();}
        void OnDisable(){if(ownImage!=null)Destroy(ownImage);ownImage=null;artwork.texture=null;Showing=false;ActionBusy=false;FeedbackAge=-1;}
    }
}
