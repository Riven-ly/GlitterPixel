using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace GlitterPixel
{
    public sealed partial class GlitterGalleryView : MonoBehaviour
    {
        public GlitterApp app;
        public RectTransform titleBase,backButton,viewport,content,comingSoon;
        public GlitterGalleryCard[] cards;
        public GlitterGalleryScroll scroll;
        public Material grayMaterial;
        public GlitterGalleryDetailView detail;
        public GlitterGalleryUpgrade Upgrades {get;private set;}
        public int LatestCompleted {get;private set;}=-1;
        public int Columns {get;private set;}
        public float Edge {get;private set;}
        public float ContentHeight=>content.rect.height;
        public bool Ready {get;private set;}
        public bool Transitioning {get;private set;}
        public bool InputBlocked=>!Ready||Transitioning||app.Modal||detail.Showing;
        public event Action<int> DetailRequested;
        public event Action PreviewsChanged;
        Vector2 lastSize;
        float lastSafeTop;
        bool focusPending;
        bool previewsPending;
        int session;
        public void Initialize(){Upgrades=new GlitterGalleryUpgrade(this);DetailRequested+=detail.Open;}

        public void Show()
        {
            session++;Ready=true;Transitioning=false;LatestCompleted=-1;
            int current=Mathf.Clamp(app.Player.currentLevel,0,app.Levels.Length-1);
            for(int i=0;i<cards.Length;i++)
            {
                var level=app.Levels[i];var entry=new GlitterGalleryEntry(i,level,current,app.Player.IsLevelCompleted(level.level_id)||app.ProgressStore.IsMarkedCompleted(level.level_id));
                cards[i].Show(entry);if(entry.Completed)LatestCompleted=i;
            }
            app.GalleryPreviews.Attach(this);scroll.ResetMotion();Layout();focusPending=true;SchedulePreviews();
        }
        void LateUpdate()
        {
            if(!Ready)return;
            Upgrades.Tick();
            var size=((RectTransform)transform).rect.size;float safe=SafeTop();
            if(size!=lastSize||safe!=lastSafeTop)Layout();
            if(focusPending){focusPending=false;FocusLatest();}
            if(previewsPending){previewsPending=false;RefreshPreviews();}
        }
        float SafeTop()=>app.DesignPoint(new Vector2(Screen.safeArea.xMin,Screen.safeArea.yMax)).y;
        static void Place(RectTransform rect,float x,float y,float w,float h)
        {rect.anchoredPosition=new Vector2(x,-y);rect.sizeDelta=new Vector2(w,h);}
        public static void CalculateLayout(float width,int count,out int columns,out float edge,out float left,out float height)
        {
            columns=Mathf.Max(2,Mathf.FloorToInt((width-30+14)/294));
            edge=Mathf.Min(338,(width-30-(columns-1)*14)/columns);
            left=(width-columns*edge-(columns-1)*14)*.5f;
            int rows=Mathf.CeilToInt(count/(float)columns);height=20+rows*edge+Mathf.Max(rows-1,0)*14+24;
        }
        public void Layout()
        {
            var size=((RectTransform)transform).rect.size;float u=Mathf.Min(size.x/720,size.y/1280),safe=SafeTop();
            Place(titleBase,(size.x-372*u)*.5f,safe+27*u,372*u,61*u);Place(backButton,(size.x-720*u)*.5f+26*u,safe+25*u,64*u,64*u);
            float y=safe+151*u;Place(viewport,0,y,size.x,Mathf.Max(1,size.y-y));
            LayoutCards(size.x);scroll.SetRange(ContentHeight,viewport.rect.height);lastSize=size;lastSafeTop=safe;
        }
        public void LayoutCards(float width)
        {
            CalculateLayout(width,cards.Length+1,out int columns,out float edge,out float left,out float height);Columns=columns;Edge=edge;
            content.sizeDelta=new Vector2(width-(height>viewport.rect.height?8:0),height);
            for(int index=0;index<=cards.Length;index++)
            {
                var rect=index<cards.Length?(RectTransform)cards[index].transform:comingSoon;
                rect.localScale=Vector3.one*(edge/338);rect.anchoredPosition=new Vector2(left+(index%columns)*(edge+14),-20-(index/columns)*(edge+14));
            }
            PreviewsChanged?.Invoke();SchedulePreviews();
        }
        public void FocusLatest()
        {
            float y=LatestCompleted<0?0:-((RectTransform)cards[LatestCompleted].transform).anchoredPosition.y-20;
            scroll.SetOffset(Mathf.RoundToInt(Mathf.Clamp(y,0,scroll.MaxOffset)));PreviewsChanged?.Invoke();SchedulePreviews();
        }
        public void OffsetChanged(float value)
        {content.anchoredPosition=new Vector2(0,value);PreviewsChanged?.Invoke();SchedulePreviews();}
        public void SchedulePreviews(){if(Ready)previewsPending=true;}
        void RefreshPreviews()
        {
            var visible=new List<GlitterGalleryPreviewLoader.Item>();var near=new List<GlitterGalleryPreviewLoader.Item>();
            for(int i=0;i<cards.Length;i++)
            {
                var card=cards[i];float scale=card.transform.localScale.y,y=-((RectTransform)card.transform).anchoredPosition.y+15*scale-scroll.Offset,bottom=y+282*scale;
                if(bottom<=-338||y>=viewport.rect.height+338){card.SetPreview(null,card.Entry.Status);continue;}
                bool inView=bottom>0&&y<viewport.rect.height;
                var item=new GlitterGalleryPreviewLoader.Item{Index=i,Level=card.Entry.Level,Source="assets/data/campaign/"+card.Entry.Level.artwork_id,Completed=card.Entry.Completed,Visible=inView};
                if(inView)visible.Add(item);else near.Add(item);
            }
            visible.AddRange(near);app.GalleryPreviews.Select(this,visible);
        }
        public void PreviewReady(int index,Texture2D texture,string status)=>cards[index].SetPreview(texture,status);
        public void PreviewEvicted(int index)=>cards[index].SetPreview(null,cards[index].Entry.Status);
        public void OpenArtwork(int index)
        {
            if(InputBlocked||!cards[index].Entry.Completed||!scroll.ClickAllowed)return;
            app.Click();DetailRequested?.Invoke(index);
        }
        public void ReturnHome()
        {if(InputBlocked)return;Transitioning=true;scroll.ResetMotion();app.ShowHome();}
        public void SystemBack(){if(detail.Showing)detail.Close();else ReturnHome();}
        void OnDisable()
        {
            Ready=false;session++;focusPending=previewsPending=false;scroll.ResetMotion();app.GalleryPreviews?.Detach(this);Upgrades?.Leave();if(detail!=null)detail.Hide();StopAllCoroutines();
            foreach(var card in cards)card.artwork.texture=null;
        }
    }
}
