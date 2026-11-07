using System;
using UnityEngine;
using UnityEngine.UI;

namespace GlitterPixel
{
    public sealed class GlitterGalleryDetailView : MonoBehaviour
    {
        public RectTransform panel,artworkClip,closeButton,saveButton,shareButton,feedback;
        public CanvasGroup shadeOpacity,effectOpacity,feedbackOpacity;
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
        Texture2D ownImage;
        GlitterArtworkDetailSnapshot lastSnapshot;
        bool showSaveButton, showShareButton;
        public event Action BackRequested,RetryRequested,SaveRequested,ShareRequested,Hidden;
        void Awake()
        {
            showSaveButton = save.gameObject.activeSelf;
            showShareButton = share.gameObject.activeSelf;
        }
        public void Show(GlitterArtworkDetailSnapshot data)
        {
            if(data==null)throw new ArgumentNullException(nameof(data));
            bool opening=!Showing||Index!=data.Index;
            if(opening){Index=data.Index;Showing=true;OpenAge=0;FeedbackAge=-1;feedback.gameObject.SetActive(false);shadeOpacity.alpha=effectOpacity.alpha=0;}
            SetImage(data.Image);SetLoading(data.Loading,data.ActionsAvailable);ActionBusy=data.ActionBusy;save.interactable=share.interactable=ActionsVisible&&!ActionBusy;
            if(!ReferenceEquals(lastSnapshot,data)&&!string.IsNullOrEmpty(data.Feedback))ShowFeedback(data.FeedbackSuccess,data.Feedback);
            lastSnapshot=data;ApplyAnimation();
        }
        public void SetImage(Texture2D texture)
        {if(!ReferenceEquals(ownImage,texture))ReleaseImage();ownImage=texture;artwork.texture=texture;artwork.enabled=texture!=null;FitImage();}
        // Textures belong to the artwork repository, so disabling a view only drops its reference.
        void ReleaseImage(){ownImage=null;}
        void FitImage()
        {if(ownImage==null)return;var size=artworkClip.rect.size;float fit=Mathf.Min(size.x/ownImage.width,size.y/ownImage.height);GlitterUILayout.SetSize(artwork.rectTransform,new Vector2(ownImage.width,ownImage.height)*fit);}
        public void SetLoading(bool visible,bool actionsWhenReady=true)
        {
            Loading = visible;
            loading.SetActive(visible);
            ActionsVisible = !visible && actionsWhenReady && (showSaveButton || showShareButton);
            save.gameObject.SetActive(ActionsVisible && showSaveButton);
            share.gameObject.SetActive(ActionsVisible && showShareButton);
            save.interactable = share.interactable = ActionsVisible;
            retry.gameObject.SetActive(!visible && !actionsWhenReady);
        }
        public void Retry()
        {if(!Showing||Loading||ActionBusy)return;retry.gameObject.SetActive(false);feedback.gameObject.SetActive(false);FeedbackAge=-1;SetLoading(true);RetryRequested?.Invoke();}
        public bool BeginAction(){if(!Showing||!ActionsVisible||ActionBusy)return false;ActionBusy=true;return true;}
        public void EndAction(bool success,string text){ActionBusy=false;ShowFeedback(success,text);}
        public void SaveArtwork(){if(BeginAction())SaveRequested?.Invoke();}
        public void ShareArtwork(){if(BeginAction())ShareRequested?.Invoke();}
        public void ShowFeedback(bool success,string message)
        {
            if(!Showing)return;
            feedbackText.text=message;
            feedback.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal,Mathf.Max(465,feedbackText.preferredWidth+48));
            feedbackPanel.color=success?new Color32(73,190,83,242):new Color32(210,79,91,242);FeedbackAge=0;feedbackOpacity.alpha=1;feedback.gameObject.SetActive(true);
        }
        public void Close()
        {if(Showing)BackRequested?.Invoke();}
        public void Hide()
        {Showing=false;Index=-1;ActionBusy=false;FeedbackAge=-1;lastSnapshot=null;if(artwork!=null)SetImage(null);if(feedback!=null)feedback.gameObject.SetActive(false);}
        static double Quad(double t)=>t*(2-t);
        static double Back(double t){double x=t-1;return 1+x*x*(2.70158*x+1.70158);}
        void ApplyAnimation()
        {shadeOpacity.alpha=(float)Quad(Math.Min(OpenAge/.18,1));effectOpacity.alpha=(float)Quad(Math.Min(OpenAge/.28,1));panel.localScale=Vector3.one*(float)(.88+.12*Back(Math.Min(OpenAge/.28,1)));}
        void Update()
        {
            if(!Showing)return;double delta=Time.unscaledDeltaTime;bool opening=OpenAge<.28;OpenAge+=delta;if(opening)ApplyAnimation();
            if(FeedbackAge>=0){FeedbackAge+=delta;if(FeedbackAge>=2.2){FeedbackAge=-1;feedback.gameObject.SetActive(false);}else feedbackOpacity.alpha=FeedbackAge<2?1:1-(float)((FeedbackAge-2)/.2);}
        }
        void OnRectTransformDimensionsChange(){if(Showing)FitImage();}
        void OnDisable(){bool wasShowing=Showing;Hide();if(wasShowing)Hidden?.Invoke();}
    }
}
