using UnityEngine;
using UnityEngine.UI;

namespace GlitterPixel
{
    public sealed class GlitterHomeView : MonoBehaviour
    {
        public Transform root;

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
        private void Awake()
        {
            RectTransform rect = root.GetComponent<RectTransform>();
            float topBlockHeight = Screen.height - Screen.safeArea.yMax;
            rect.offsetMax = new Vector2(0, -topBlockHeight);
        }
        public void Show(GlitterHomeSnapshot data)
        {
            if(data==null||data.PreviewState==null)throw new System.ArgumentException("Home requires a preview state.",nameof(data));
            LevelIndex=data.Index;Hard=data.Hard;Progress=data.PreviewState.Progress;busy=data.Busy;Ready=true;progressText.text="Completed  "+Mathf.Clamp(Mathf.FloorToInt(Progress*100),0,100)+"%";levelText.text="Level "+(data.Index+1);hardLevelText.text="Level  "+(data.Index+1);hardCaption.text="Hard";levelText.gameObject.SetActive(!Hard);hardLevelText.gameObject.SetActive(Hard);hardCaption.gameObject.SetActive(Hard);playVisual.sprite=Hard?hardPlay:normalPlay;coinBalance.Setup(null,data.Coins);Layout();
            if(previewState!=data.PreviewState||previewSkin!=data.Skin||preview.ProgressTexture==null||preview.ColoredCount!=data.PreviewState.Visible){preview.Initialize(data.PreviewState,data.Skin);previewState=data.PreviewState;previewSkin=data.Skin;}RefreshButtons();
        }
        public void RefreshButtons(){previewButton.interactable=playButton.interactable=Ready&&!busy;galleryButton.interactable=!busy;}
        void OnDisable()=>Ready=false;
        void Update(){if(!Ready)return;Layout();RefreshButtons();}
        void Place(RectTransform rect,Rect box)
        {
            var size=((RectTransform)transform).rect.size;float u=Mathf.Min(size.x/1080,size.y/1920);
            float anchorX=Mathf.LerpUnclamped(rect.anchorMin.x,rect.anchorMax.x,rect.pivot.x),anchorY=Mathf.LerpUnclamped(rect.anchorMin.y,rect.anchorMax.y,rect.pivot.y);
            float left=(size.x-1080*u)*anchorX,extra=(size.y-1920*u)*(1-anchorY);
            GlitterUILayout.SetRect(rect,new Rect(left+box.x*u,box.y*u+extra,box.width*u,box.height*u));
        }
        public void Layout()
        {
            Place(logo,logoRect);Place(previewRoot,previewRect);
            var slotSize=previewRoot.rect.size*.86f;var slotParent=(RectTransform)preview.slot.parent;
            GlitterUILayout.SetRect(preview.slot,new Rect((slotParent.rect.size-slotSize)*.5f,slotSize));preview.Layout();
            Place(progressTrack,progressRect);
            GlitterUILayout.SetRect(progressClip,new Rect(0,0,progressTrack.rect.width*Progress,progressTrack.rect.height));
            GlitterUILayout.SetRect(progressTexture.rectTransform,new Rect(Vector2.zero,progressTrack.rect.size));
            Place(progressText.rectTransform,progressTextRect);Place(galleryEntry,galleryRect);
            var rect=playRect;if(Hard)rect.y+=10.5f;Place(playVisual.rectTransform,rect);rect.height=156;Place((RectTransform)playButton.transform,rect);
            var canvas=(RectTransform)transform;float u=Mathf.Min(canvas.rect.width/1080,canvas.rect.height/1920);Rect safe=Screen.safeArea;var topLeft=GlitterArtworkCoordinates.Point(canvas,new Vector2(safe.xMin,safe.yMax));var bottomRight=GlitterArtworkCoordinates.Point(canvas,new Vector2(safe.xMax,safe.yMin));
            GlitterUILayout.SetRect(settingsEntry,new Rect(bottomRight.x-147*u,topLeft.y+21*u,120*u,120*u));
            GlitterUILayout.SetRect((RectTransform)coinBalance.transform,new Rect(bottomRight.x-408*u,topLeft.y+45*u,240*u,69*u));coinBalance.Layout();
            GlitterUILayout.SetRect((RectTransform)previewButton.transform,new Rect(Vector2.one*34.5f*u,previewRoot.rect.size-Vector2.one*69*u));
        }
    }
}
