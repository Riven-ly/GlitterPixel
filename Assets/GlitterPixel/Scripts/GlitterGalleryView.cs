using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace GlitterPixel
{
    public sealed partial class GlitterGalleryView : MonoBehaviour
    {
        public Transform root;

        public RectTransform titleBase,backButton,viewport,content,comingSoon;
        public GlitterGalleryCard[] cards;
        public ScrollRect scroll;
        public Material grayMaterial;
        public int LatestCompleted {get;private set;}=-1;
        public int Columns {get;private set;}
        public float Edge {get;private set;}
        public float ContentHeight=>content.rect.height;
        public float GalleryOffset=>content?content.anchoredPosition.y:0;
        public float GalleryMaxOffset=>content&&viewport?Mathf.Max(0,content.rect.height-viewport.rect.height):0;
        public bool Ready {get;private set;}
        public bool Transitioning {get;private set;}
        public bool InputBlocked=>!Ready||Transitioning||externalBlocked||GlitterArtworkCoordinates.InputBlocked;
        public int EntriesCount=>count;
        public int EntryCount=>count;
        public int PoolCount=>cards?.Length??0;
        public const int CardPoolSize=20;
        public event Action<int> DetailRequested;
        public event Action PreviewsChanged;
        public event Action BackRequested,Hidden;
        public event Action<IReadOnlyList<GlitterGalleryPreviewLoader.Item>> VisibleItemsRequested;
        bool focusPending;
        bool previewsPending;
        bool externalBlocked;
        bool localConnected;
        bool layingOut;
        int count;
        float gridLeft;
        const int OverscanRows=1;
        GlitterGalleryCard template;
        GlitterGalleryEntry[] entries=Array.Empty<GlitterGalleryEntry>();
        readonly Dictionary<int,int> positions=new Dictionary<int,int>();
        readonly Dictionary<int,GlitterGalleryCard> bound=new Dictionary<int,GlitterGalleryCard>();
        readonly List<GlitterGalleryCard> available=new List<GlitterGalleryCard>();

        private void Awake()
        {
            RectTransform rect = root.GetComponent<RectTransform>();
            float topBlockHeight = Screen.height - Screen.safeArea.yMax;
            rect.offsetMax = new Vector2(0, -topBlockHeight);
        }
        void ConnectLocal()
        {
            if(localConnected)return;
            if(cards!=null)foreach(var card in cards)if(card)card.Activated+=OpenArtwork;
            scroll.onValueChanged.AddListener(OnScrollChanged);GlitterUIPanel.BlockingOverlaysChanged+=PublishInput;localConnected=true;
        }
        void DisconnectLocal()
        {
            if(!localConnected)return;
            if(cards!=null)foreach(var card in cards)if(card)card.Activated-=OpenArtwork;
            if(scroll)scroll.onValueChanged.RemoveListener(OnScrollChanged);GlitterUIPanel.BlockingOverlaysChanged-=PublishInput;localConnected=false;
        }
        void PublishInput()
        {
            if(scroll&&InputBlocked)scroll.StopMovement();
        }

        public void Show(GlitterGallerySnapshot data)
        {
            if(data==null)throw new ArgumentNullException(nameof(data));
            ClearBindings();entries=data.Entries??Array.Empty<GlitterGalleryEntry>();count=entries.Length;
            positions.Clear();LatestCompleted=-1;
            for(int i=0;i<count;i++)
            {
                var entry=entries[i];
                if(entry==null||entry.Level==null||entry.Index<0||positions.ContainsKey(entry.Index))
                    throw new ArgumentException("Gallery entries require unique data indices and a level.",nameof(data));
                positions.Add(entry.Index,i);if(entry.Completed)LatestCompleted=entry.Index;
            }
            ConnectLocal();
            Ready=true;Transitioning=false;externalBlocked=data.InputBlocked;
            PublishInput();ResetScrollMotion();Layout();focusPending=true;SchedulePreviews();
        }
        void FlushPresentation()
        {
            Canvas.willRenderCanvases-=FlushPresentation;
            if(!Ready||!isActiveAndEnabled){focusPending=previewsPending=false;return;}
            if(focusPending){focusPending=false;FocusLatest();}
            previewsPending=false;RefreshPreviews();
        }
        void OnRectTransformDimensionsChange(){if(Ready)Layout();}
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
            if(layingOut)return;layingOut=true;
            try
            {
                var size=((RectTransform)transform).rect.size;float u=Mathf.Min(size.x/1080,size.y/1920),safe=SafeTop();
                float backAnchorX=Mathf.LerpUnclamped(backButton.anchorMin.x,backButton.anchorMax.x,backButton.pivot.x);
                Place(titleBase,(size.x-558*u)*.5f,safe+40.5f*u,558*u,91.5f*u);Place(backButton,(size.x-1080*u)*backAnchorX+39*u,safe+37.5f*u,96*u,96*u);
                float y=safe+226.5f*u;Place(viewport,0,y,size.x,Mathf.Max(1,size.y-y));
                LayoutCards(size.x);
            }
            finally{layingOut=false;}
        }
        public void LayoutCards(float width)
        {
            CalculateLayout(width,count+1,out int columns,out float edge,out float left,out float height);Columns=columns;Edge=edge;gridLeft=left;
            GlitterUILayout.SetSize(content,new Vector2(width-(height>viewport.rect.height?12:0),height));
            GlitterUILayout.SetPivotPosition(content,new Vector2(content.rect.width*content.pivot.x,-GalleryOffset+content.rect.height*(1-content.pivot.y)));
            ResizePool(CardPoolSize);
            Position(comingSoon,count);comingSoon.gameObject.SetActive(true);comingSoon.SetAsLastSibling();
            RebuildScrollLayout();
        }
        public void ResetScrollMotion(){if(scroll)scroll.StopMovement();}
        public void SetScrollOffset(float offset)
        {
            if(!scroll)return;ResetScrollMotion();float range=GalleryMaxOffset;
            scroll.verticalNormalizedPosition=range>0?1-Mathf.Clamp(offset,0,range)/range:1;
            // Native setters publish onValueChanged in LateUpdate; apply an explicit page/focus change immediately.
            RefreshWindow();
        }
        public void RebuildScrollLayout()
        {
            if(!scroll||!content||!viewport)return;float offset=GalleryOffset;
            LayoutRebuilder.ForceRebuildLayoutImmediate(content);
            scroll.Rebuild(CanvasUpdate.Prelayout);scroll.Rebuild(CanvasUpdate.PostLayout);
            SetScrollOffset(offset);
        }
        void ResizePool(int size)
        {
            if(!template)
            {
                if(cards==null||cards.Length==0||!cards[0])throw new InvalidOperationException("Gallery requires one authored card template.");
                template=cards[0];
            }
            int previous=cards.Length;
            if(previous==size)return;
            for(int i=size;i<previous;i++)
            {
                var card=cards[i];if(!card)continue;
                card.Activated-=OpenArtwork;card.Unbind();card.gameObject.SetActive(false);
                if(Application.isPlaying)Destroy(card.gameObject);else DestroyImmediate(card.gameObject);
            }
            Array.Resize(ref cards,size);
            for(int i=previous;i<size;i++)
            {
                var card=Instantiate(template,content,false);card.name=template.name+" Pool "+i;
                card.Unbind();card.gameObject.SetActive(false);cards[i]=card;
                if(localConnected)card.Activated+=OpenArtwork;
            }
        }
        void Position(RectTransform rect,int position)
        {
            rect.localScale=Vector3.one*(Edge/507);
            GlitterUILayout.SetPivotPosition(rect,new Vector2(gridLeft+(position%Columns)*(Edge+21),30+(position/Columns)*(Edge+21)));
        }
        void RebindWindow()
        {
            if(!Ready||Columns<=0||cards==null)return;
            int rows=Mathf.CeilToInt(count/(float)Columns),poolRows=Mathf.Max(1,CardPoolSize/Columns);
            int firstVisible=Mathf.Max(0,Mathf.FloorToInt((GalleryOffset-30)/(Edge+21)));
            int firstRow=Mathf.Clamp(firstVisible-OverscanRows,0,Mathf.Max(0,rows-poolRows));
            int first=Mathf.Min(firstRow*Columns,Mathf.Max(0,count-CardPoolSize)),last=Mathf.Min(count,first+CardPoolSize);
            bound.Clear();available.Clear();
            foreach(var card in cards)
            {
                if(card.Entry!=null&&positions.TryGetValue(card.Entry.Index,out int position)&&position>=first&&position<last&&ReferenceEquals(card.Entry,entries[position]))
                    bound.Add(card.Entry.Index,card);
                else{card.Unbind();available.Add(card);}
            }
            int free=0;
            for(int position=first;position<last;position++)
            {
                var entry=entries[position];
                if(!bound.TryGetValue(entry.Index,out var card))
                {card=available[free++];card.Show(entry,grayMaterial);bound.Add(entry.Index,card);}
                Position((RectTransform)card.transform,position);card.gameObject.SetActive(true);
            }
            for(int i=free;i<available.Count;i++)available[i].gameObject.SetActive(false);
            available.Clear();
        }
        public void FocusLatest()
        {
            float y=LatestCompleted<0||!positions.TryGetValue(LatestCompleted,out int position)?0:(position/Columns)*(Edge+21);
            SetScrollOffset(Mathf.RoundToInt(Mathf.Clamp(y,0,GalleryMaxOffset)));
        }
        void OnScrollChanged(Vector2 value)=>RefreshWindow();
        void RefreshWindow()
        {RebindWindow();PreviewsChanged?.Invoke();SchedulePreviews();}
        public void SchedulePreviews()
        {if(!Ready||previewsPending)return;previewsPending=true;Canvas.willRenderCanvases+=FlushPresentation;}
        void RefreshPreviews()
        {
            var visible=new List<GlitterGalleryPreviewLoader.Item>();var near=new List<GlitterGalleryPreviewLoader.Item>();
            foreach(var card in cards)
            {
                if(card.Entry==null||!card.gameObject.activeSelf)continue;
                var entry=card.Entry;float scale=Edge/507;
                float y=30+(positions[entry.Index]/Columns)*(Edge+21)+22.5f*scale-GalleryOffset,bottom=y+423*scale;
                bool inView=bottom>0&&y<viewport.rect.height;
                var item=new GlitterGalleryPreviewLoader.Item{Index=entry.Index,Level=entry.Level,Source="assets/data/campaign/"+entry.Level.artwork_id,Completed=entry.Completed,Visible=inView};
                if(inView)visible.Add(item);else near.Add(item);
            }
            visible.AddRange(near);VisibleItemsRequested?.Invoke(visible);
        }
        public bool TryGetBoundCard(int index,out GlitterGalleryCard card)
        {
            if(Ready&&bound.TryGetValue(index,out card)&&card&&card.Entry!=null&&card.Entry.Index==index&&card.gameObject.activeSelf)return true;
            card=null;return false;
        }
        public GlitterGalleryCard BoundCard(int index)=>TryGetBoundCard(index,out var card)?card:null;
        public void PreviewReady(int index,Texture2D texture,string status){if(TryGetBoundCard(index,out var card))card.SetPreview(index,texture,status);}
        public void PreviewEvicted(int index){if(TryGetBoundCard(index,out var card))card.SetPreview(index,null,card.Entry.Status);}
        public void OpenArtwork(int index)
        {
            if(InputBlocked||!positions.TryGetValue(index,out int position)||!entries[position].Completed)return;
            DetailRequested?.Invoke(index);
        }
        public void RequestBack()
        {if(InputBlocked)return;Transitioning=true;PublishInput();ResetScrollMotion();BackRequested?.Invoke();}
        public void SystemBack()=>RequestBack();
        void ClearBindings()
        {
            bound.Clear();available.Clear();
            if(cards!=null)foreach(var card in cards)if(card)card.Unbind();
        }
        void OnDisable()
        {
            bool wasReady=Ready;Ready=false;PublishInput();DisconnectLocal();Canvas.willRenderCanvases-=FlushPresentation;focusPending=previewsPending=false;ResetScrollMotion();StopAllCoroutines();
            ClearBindings();entries=Array.Empty<GlitterGalleryEntry>();positions.Clear();count=0;LatestCompleted=-1;
            if(wasReady)Hidden?.Invoke();
        }
        void OnDestroy(){DisconnectLocal();ClearBindings();}
    }
}
