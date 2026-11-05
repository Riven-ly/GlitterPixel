using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace GlitterPixel
{
    // Publish input-state values before the independent scroll component reads raw input (-60).
    [DefaultExecutionOrder(-70)]
    public sealed partial class GlitterGalleryView : MonoBehaviour
    {
        public Transform root;

        public RectTransform titleBase,backButton,viewport,content,comingSoon;
        public GlitterGalleryCard[] cards;
        public GlitterGalleryScroll scroll;
        public Material grayMaterial;
        public int LatestCompleted {get;private set;}=-1;
        public int Columns {get;private set;}
        public float Edge {get;private set;}
        public float ContentHeight=>content.rect.height;
        public bool Ready {get;private set;}
        public bool Transitioning {get;private set;}
        public bool InputBlocked=>!Ready||Transitioning||externalBlocked||GlitterArtworkCoordinates.InputBlocked;
        public event Action<int> DetailRequested;
        public event Action PreviewsChanged;
        public event Action BackRequested,Hidden;
        public event Action<IReadOnlyList<GlitterGalleryPreviewLoader.Item>> VisibleItemsRequested;
        Vector2 lastSize;
        float lastSafeTop;
        bool focusPending;
        bool previewsPending;
        bool externalBlocked;
        bool localConnected;
        int count;

        private void Awake()
        {
            RectTransform rect = root.GetComponent<RectTransform>();
            float topBlockHeight = Screen.height - Screen.safeArea.yMax;
            rect.offsetMax = new Vector2(0, -topBlockHeight);
        }
        void ConnectLocal()
        {
            if(localConnected)return;
            foreach(var card in cards)card.Activated+=OpenArtwork;
            scroll.OffsetChanged+=OffsetChanged;localConnected=true;
        }
        void DisconnectLocal()
        {
            if(!localConnected)return;
            foreach(var card in cards)if(card)card.Activated-=OpenArtwork;
            if(scroll)scroll.OffsetChanged-=OffsetChanged;localConnected=false;
        }
        void PublishInput(){if(scroll){scroll.Ready=Ready;scroll.InputBlocked=InputBlocked;}}
        void Update()=>PublishInput();

        public void Show(GlitterGallerySnapshot data)
        {
            if(data==null)throw new ArgumentNullException(nameof(data));
            ConnectLocal();
            Ready=true;Transitioning=false;externalBlocked=data.InputBlocked;LatestCompleted=-1;count=Mathf.Min(cards.Length,data.Entries.Length);
            for(int i=0;i<cards.Length;i++)
            {
                cards[i].gameObject.SetActive(i<count);if(i>=count)continue;var entry=data.Entries[i];
                cards[i].Show(entry,grayMaterial);if(entry.Completed)LatestCompleted=i;
            }
            PublishInput();scroll.ResetMotion();Layout();focusPending=true;SchedulePreviews();
        }
        void LateUpdate()
        {
            if(!Ready)return;
            PublishInput();
            var size=((RectTransform)transform).rect.size;float safe=SafeTop();
            if(size!=lastSize||safe!=lastSafeTop)Layout();
            if(focusPending){focusPending=false;FocusLatest();}
            if(previewsPending){previewsPending=false;RefreshPreviews();}
        }
        float SafeTop()=>GlitterArtworkCoordinates.Point((RectTransform)transform,new Vector2(Screen.safeArea.xMin,Screen.safeArea.yMax)).y;
        static void Place(RectTransform rect,float x,float y,float w,float h)
        {GlitterUILayout.SetRect(rect,new Rect(x,y,w,h));}
        public static void CalculateLayout(float width,int count,out int columns,out float edge,out float left,out float height)
        {
            columns=Mathf.Max(2,Mathf.FloorToInt((width-45+21)/441));
            edge=Mathf.Min(507,(width-45-(columns-1)*21)/columns);
            left=(width-columns*edge-(columns-1)*21)*.5f;
            int rows=Mathf.CeilToInt(count/(float)columns);height=30+rows*edge+Mathf.Max(rows-1,0)*21+36;
        }
        public void Layout()
        {
            var size=((RectTransform)transform).rect.size;float u=Mathf.Min(size.x/1080,size.y/1920),safe=SafeTop();
            float backAnchorX=Mathf.LerpUnclamped(backButton.anchorMin.x,backButton.anchorMax.x,backButton.pivot.x);
            Place(titleBase,(size.x-558*u)*.5f,safe+40.5f*u,558*u,91.5f*u);Place(backButton,(size.x-1080*u)*backAnchorX+39*u,safe+37.5f*u,96*u,96*u);
            float y=safe+226.5f*u;Place(viewport,0,y,size.x,Mathf.Max(1,size.y-y));
            LayoutCards(size.x);scroll.SetRange(ContentHeight,viewport.rect.height);lastSize=size;lastSafeTop=safe;
        }
        public void LayoutCards(float width)
        {
            CalculateLayout(width,count+1,out int columns,out float edge,out float left,out float height);Columns=columns;Edge=edge;
            GlitterUILayout.SetSize(content,new Vector2(width-(height>viewport.rect.height?12:0),height));
            for(int index=0;index<=count;index++)
            {
                var rect=index<count?(RectTransform)cards[index].transform:comingSoon;
                rect.localScale=Vector3.one*(edge/507);GlitterUILayout.SetPivotPosition(rect,new Vector2(left+(index%columns)*(edge+21),30+(index/columns)*(edge+21)));
            }
            PreviewsChanged?.Invoke();SchedulePreviews();
        }
        public void FocusLatest()
        {
            float y=LatestCompleted<0?0:-((RectTransform)cards[LatestCompleted].transform).anchoredPosition.y-30;
            scroll.SetOffset(Mathf.RoundToInt(Mathf.Clamp(y,0,scroll.MaxOffset)));PreviewsChanged?.Invoke();SchedulePreviews();
        }
        public void OffsetChanged(float value)
        {PreviewsChanged?.Invoke();SchedulePreviews();}
        public void SchedulePreviews(){if(Ready)previewsPending=true;}
        void RefreshPreviews()
        {
            var visible=new List<GlitterGalleryPreviewLoader.Item>();var near=new List<GlitterGalleryPreviewLoader.Item>();
            for(int i=0;i<count;i++)
            {
                var card=cards[i];float scale=card.transform.localScale.y,y=-((RectTransform)card.transform).anchoredPosition.y+22.5f*scale-scroll.Offset,bottom=y+423*scale;
                if(bottom<=-507||y>=viewport.rect.height+507){card.SetPreview(null,card.Entry.Status);continue;}
                bool inView=bottom>0&&y<viewport.rect.height;
                var item=new GlitterGalleryPreviewLoader.Item{Index=i,Level=card.Entry.Level,Source="assets/data/campaign/"+card.Entry.Level.artwork_id,Completed=card.Entry.Completed,Visible=inView};
                if(inView)visible.Add(item);else near.Add(item);
            }
            visible.AddRange(near);VisibleItemsRequested?.Invoke(visible);
        }
        public void PreviewReady(int index,Texture2D texture,string status){if(Ready&&index>=0&&index<count)cards[index].SetPreview(texture,status);}
        public void PreviewEvicted(int index){if(Ready&&index>=0&&index<count)cards[index].SetPreview(null,cards[index].Entry.Status);}
        public void OpenArtwork(int index)
        {
            if(InputBlocked||index<0||index>=count||!cards[index].Entry.Completed||!scroll.ClickAllowed)return;
            DetailRequested?.Invoke(index);
        }
        public void ReturnHome()
        {if(InputBlocked)return;Transitioning=true;scroll.ResetMotion();BackRequested?.Invoke();}
        public void SystemBack()=>ReturnHome();
        void OnDisable()
        {
            bool wasReady=Ready;Ready=false;PublishInput();DisconnectLocal();focusPending=previewsPending=false;if(scroll!=null)scroll.ResetMotion();StopAllCoroutines();
            if(cards!=null)foreach(var card in cards)if(card!=null&&card.artwork!=null)card.artwork.texture=null;
            if(wasReady)Hidden?.Invoke();
        }
        void OnDestroy()=>DisconnectLocal();
    }
}
