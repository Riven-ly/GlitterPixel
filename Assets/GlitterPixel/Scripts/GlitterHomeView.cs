using UnityEngine;
using UnityEngine.UI;

namespace GlitterPixel
{
    public sealed class GlitterHomeView : MonoBehaviour
    {
        public GlitterApp app;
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
        public Rect logoRect=new Rect(164,120,392,176),previewRect=new Rect(65,310,590,590),progressRect=new Rect(144,910,432,36),progressTextRect=new Rect(170,950,380,52),galleryRect=new Rect(604,900,108,132),playRect=new Rect(170,1050,380,118);
        public void Show(int index,GlitterState state)
        {
            LevelIndex=index;Hard=app.Levels[index].IsHard;Progress=state.Progress;Ready=true;progressText.text="Completed  "+Mathf.Clamp(Mathf.FloorToInt(Progress*100),0,100)+"%";levelText.text="Level "+(index+1);hardLevelText.text="Level  "+(index+1);hardCaption.text="Hard";levelText.gameObject.SetActive(!Hard);hardLevelText.gameObject.SetActive(Hard);hardCaption.gameObject.SetActive(Hard);playVisual.sprite=Hard?hardPlay:normalPlay;coinBalance.Setup(null,app.Player.coins);Layout();preview.Initialize(state,app.Player.skin);RefreshButtons();
        }
        public void RefreshButtons(){previewButton.interactable=playButton.interactable=Ready&&!app.HomeTransitioning;galleryButton.interactable=!app.HomeTransitioning;}
        void OnDisable()=>Ready=false;
        void Update(){if(!Ready)return;Layout();RefreshButtons();}
        void Place(RectTransform rect,Rect box,float anchor)
        {
            var size=((RectTransform)transform).rect.size;float u=Mathf.Min(size.x/720,size.y/1280),left=(size.x-720*u)*.5f,extra=size.y-1280*u;rect.sizeDelta=box.size*u;rect.anchoredPosition=new Vector2(left+box.x*u+rect.sizeDelta.x*rect.pivot.x,-box.y*u-extra*anchor-rect.sizeDelta.y*(1-rect.pivot.y));
        }
        public void Layout()
        {
            const float picture=.3f+.4f*45/114,progress=.3f+.4f*63/114;Place(logo,logoRect,.3f);Place(previewRoot,previewRect,picture);preview.slot.sizeDelta=previewRoot.rect.size*.86f;preview.slot.anchoredPosition=Vector2.zero;preview.Layout();Place(progressTrack,progressRect,progress);progressClip.sizeDelta=new Vector2(progressTrack.rect.width*Progress,progressTrack.rect.height);progressTexture.rectTransform.sizeDelta=progressTrack.rect.size;Place(progressText.rectTransform,progressTextRect,progress);Place(galleryEntry,galleryRect,progress);
            var rect=playRect;if(Hard)rect.y+=7;Place(playVisual.rectTransform,rect,.7f);rect.height=104;Place((RectTransform)playButton.transform,rect,.7f);
            var canvas=(RectTransform)app.canvas.transform;float u=Mathf.Min(canvas.rect.width/720,canvas.rect.height/1280);Rect safe=Screen.safeArea;var topLeft=app.DesignPoint(new Vector2(safe.xMin,safe.yMax));var bottomRight=app.DesignPoint(new Vector2(safe.xMax,safe.yMin));settingsEntry.sizeDelta=new Vector2(80,80)*u;settingsEntry.anchoredPosition=new Vector2(bottomRight.x-98*u,-topLeft.y-14*u);var coins=(RectTransform)coinBalance.transform;coins.sizeDelta=new Vector2(160,46)*u;coins.anchoredPosition=new Vector2(bottomRight.x-272*u,-topLeft.y-30*u);coinBalance.Layout();previewButton.GetComponent<RectTransform>().anchoredPosition=new Vector2(23,-23)*u;previewButton.GetComponent<RectTransform>().sizeDelta=previewRoot.rect.size-Vector2.one*46*u;
        }
    }
}
