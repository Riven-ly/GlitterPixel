using UnityEngine;
using UnityEngine.UI;

namespace GlitterPixel
{
    public sealed class GlitterHomeView : MonoBehaviour
    {
        public RectTransform logo,previewRoot,progressTrack,progressClip,galleryEntry,settingsEntry;
        public Image progressTexture,playVisual;
        public Button previewButton,playButton,galleryButton;
        public Text progressText,levelText,hardLevelText,hardCaption;
        public Sprite normalPlay,hardPlay;
        public GlitterHomePreview preview;
        public GlitterCompletionCoinBalance coinBalance;
        public bool Ready {get;private set;}
        public int LevelIndex {get;private set;}
        public float Progress {get;private set;}
        public bool Hard {get;private set;}
        bool busy;
        GlitterState previewState;
        string previewSkin;
        public Rect logoRect=new Rect(246,180,588,264),previewRect=new Rect(97.5f,465,885,885),progressRect=new Rect(216,1365,648,54),progressTextRect=new Rect(255,1425,570,78),galleryRect=new Rect(906,1350,162,198),playRect=new Rect(255,1575,570,177);
        public void Show(GlitterHomeSnapshot data)
        {
            if(data==null||data.PreviewState==null)throw new System.ArgumentException("Home requires a preview state.",nameof(data));
            LevelIndex=data.Index;Hard=data.Hard;Progress=data.PreviewState.Progress;busy=data.Busy;Ready=true;progressText.text="Completed  "+Mathf.Clamp(Mathf.FloorToInt(Progress*100),0,100)+"%";levelText.text="Level "+(data.Index+1);hardLevelText.text="Level  "+(data.Index+1);hardCaption.text="Hard";levelText.gameObject.SetActive(!Hard);hardLevelText.gameObject.SetActive(Hard);hardCaption.gameObject.SetActive(Hard);playVisual.sprite=Hard?hardPlay:normalPlay;coinBalance.Setup(null,data.Coins);Layout();
            if(previewState!=data.PreviewState||previewSkin!=data.Skin||preview.ProgressTexture==null||preview.ColoredCount!=data.PreviewState.Visible){preview.Initialize(data.PreviewState,data.Skin);previewState=data.PreviewState;previewSkin=data.Skin;}RefreshButtons();
        }
        public void RefreshButtons(){previewButton.interactable=playButton.interactable=Ready&&!busy;galleryButton.interactable=!busy;}
        void OnDisable()=>Ready=false;
        void Update(){if(!Ready)return;Layout();RefreshButtons();}
        void Place(RectTransform rect,Rect box,float anchor)
        {
            var size=((RectTransform)transform).rect.size;float u=Mathf.Min(size.x/1080,size.y/1920),left=(size.x-1080*u)*.5f,extra=size.y-1920*u;rect.sizeDelta=box.size*u;rect.anchoredPosition=new Vector2(left+box.x*u+rect.sizeDelta.x*rect.pivot.x,-box.y*u-extra*anchor-rect.sizeDelta.y*(1-rect.pivot.y));
        }
        public void Layout()
        {
            const float picture=.3f+.4f*45/114,progress=.3f+.4f*63/114;Place(logo,logoRect,.3f);Place(previewRoot,previewRect,picture);preview.slot.sizeDelta=previewRoot.rect.size*.86f;preview.slot.anchoredPosition=Vector2.zero;preview.Layout();Place(progressTrack,progressRect,progress);progressClip.sizeDelta=new Vector2(progressTrack.rect.width*Progress,progressTrack.rect.height);progressTexture.rectTransform.sizeDelta=progressTrack.rect.size;Place(progressText.rectTransform,progressTextRect,progress);Place(galleryEntry,galleryRect,progress);
            var rect=playRect;if(Hard)rect.y+=10.5f;Place(playVisual.rectTransform,rect,.7f);rect.height=156;Place((RectTransform)playButton.transform,rect,.7f);
            var canvas=(RectTransform)transform;float u=Mathf.Min(canvas.rect.width/1080,canvas.rect.height/1920);Rect safe=Screen.safeArea;var topLeft=GlitterArtworkCoordinates.Point(canvas,new Vector2(safe.xMin,safe.yMax));var bottomRight=GlitterArtworkCoordinates.Point(canvas,new Vector2(safe.xMax,safe.yMin));settingsEntry.sizeDelta=new Vector2(120,120)*u;settingsEntry.anchoredPosition=new Vector2(bottomRight.x-147*u,-topLeft.y-21*u);var coins=(RectTransform)coinBalance.transform;coins.sizeDelta=new Vector2(240,69)*u;coins.anchoredPosition=new Vector2(bottomRight.x-408*u,-topLeft.y-45*u);coinBalance.Layout();previewButton.GetComponent<RectTransform>().anchoredPosition=new Vector2(34.5f,-34.5f)*u;previewButton.GetComponent<RectTransform>().sizeDelta=previewRoot.rect.size-Vector2.one*69*u;
        }
    }
}
