using UnityEngine;
using UnityEngine.UI;

namespace GlitterPixel
{
    public sealed class GlitterPaletteItem : MonoBehaviour
    {
        public RectTransform iconRoot;
        public CanvasGroup iconOpacity;
        public Material gemCompositeTemplate;
        public Material shimmerPaletteTemplate;
        public Image shimmerSelection;
        public GameObject gem,yarn,shimmer;
        public Image gemBase,gemHighlight,selection,yarnSelection,shimmerBase,shimmerDetail;
        public Image[] yarnLayers;
        public GlitterRing ring;
        public Text number;
        public Button button;
        string skin="yarn";
        bool selected,hidden=true;int total,remaining;
        public bool Hidden=>hidden;
        public event System.Action<int> Selected;
        public int Group;
        float selectionValue,selectionFrom,selectionTarget,selectionAt,removeAt=-1,lastRemainingAt=-100;int lastRemaining=-1;
        float layoutFrom,layoutTarget,layoutAt;
        public bool TutorialTransitionActive=>Time.unscaledTime-selectionAt<.15f||Time.unscaledTime-layoutAt<.3f;
        bool first=true;
        Material gemMaterial,shimmerMaterial;
        public Vector2 SourceScreen
        {
            get
            {
                if(skin=="yarn")for(int i=yarnLayers.Length-1;i>=0;i--)if(yarnLayers[i].gameObject.activeSelf)return GlitterUICoordinates.WorldToScreenPoint(yarnLayers[i].rectTransform,yarnLayers[i].rectTransform.TransformPoint(yarnLayers[i].rectTransform.rect.center));
                return GlitterUICoordinates.WorldToScreenPoint(iconRoot,iconRoot.TransformPoint(iconRoot.rect.center));
            }
        }
        public bool ThreadOrigin(out Vector2 origin)
        {
            if(gameObject.activeInHierarchy)for(int i=yarnLayers.Length-1;i>=0;i--)if(yarnLayers[i].gameObject.activeSelf)
            {origin=GlitterUICoordinates.WorldToScreenPoint(yarnLayers[i].rectTransform,yarnLayers[i].rectTransform.TransformPoint(yarnLayers[i].rectTransform.rect.center));return true;}
            origin=Vector2.zero;return false;
        }
        public void Configure(int group,Color color,string style,bool isSelected)
        {
            skin=style;selected=isSelected;Group=group;number.text=(group+1).ToString();shimmerBase.color=color;
            Destroy(gemMaterial);gemMaterial=new Material(gemCompositeTemplate);gemMaterial.SetColor("gem_color",color);gemBase.material=gemMaterial;gemBase.color=Color.white;
            Destroy(shimmerMaterial);shimmerMaterial=new Material(shimmerPaletteTemplate);shimmerMaterial.SetColor("palette_color",color);shimmerBase.material=shimmerMaterial;shimmerBase.color=Color.white;shimmerDetail.gameObject.SetActive(false);
            gemHighlight.gameObject.SetActive(false);
            foreach(var piece in yarnLayers)piece.color=color;
            button.onClick.RemoveListener(OnClicked);button.onClick.AddListener(OnClicked);
            removeAt=-1;lastRemaining=-1;lastRemainingAt=-100;first=true;selectionValue=selectionFrom=selectionTarget=selected?1:0;selectionAt=Time.unscaledTime;
            iconOpacity.alpha=1;gameObject.SetActive(true);ApplySkin();
        }
        void OnClicked()=>Selected?.Invoke(Group);
        public void ResetHidden(){removeAt=-1;hidden=true;selected=false;total=remaining=0;gameObject.SetActive(false);}
        public void SetState(int count,int left,bool isSelected,string style,bool isHidden)
        {
            total=count;remaining=left;selected=isSelected;hidden=isHidden;if(skin!=style){skin=style;ApplySkin();}
            float now=Time.unscaledTime,target=selected?1:0;
            if(selectionTarget!=target){selectionFrom=selectionValue;selectionTarget=target;selectionAt=now;}
            if(remaining!=lastRemaining){if(lastRemaining>=0)lastRemainingAt=now;lastRemaining=remaining;}
            float done=total>0?(float)(total-remaining)/total:0;if(ring.progress!=done){ring.progress=done;ring.SetVerticesDirty();}
            int visible=Mathf.CeilToInt(remaining*5f/Mathf.Max(1,total));
            for(int i=0;i<yarnLayers.Length;i++)yarnLayers[i].gameObject.SetActive(i<visible);
        }
        public void ApplySkin()
        {
            gem.SetActive(skin=="gem");yarn.SetActive(skin=="yarn");shimmer.SetActive(skin=="shimmer");
            selection.gameObject.SetActive(skin=="gem");
        }
        public void SetSlot(int slot)
        {
            float target=25.5f+slot*165,now=Time.unscaledTime;
            if(first){layoutFrom=layoutTarget=target;layoutAt=now;((RectTransform)transform).anchoredPosition=new Vector2(target,0);first=false;}
            else if(layoutTarget!=target){layoutFrom=LayoutAt(now);layoutTarget=target;layoutAt=now;}
            Update();
        }
        float LayoutAt(float now)=>Mathf.Lerp(layoutFrom,layoutTarget,GlitterRules.PaletteEase(Mathf.Clamp01((now-layoutAt)/.3f)));
        public void BeginRemoval(){if(removeAt<0)removeAt=Time.unscaledTime;}
        public bool Removing => removeAt>=0 && Time.unscaledTime-removeAt<.3f;
        public float RemovalProgress=>removeAt<0?0:Mathf.Clamp01((Time.unscaledTime-removeAt)/.3f);
        void Update()
        {
            if(total<=0)return;
            float now=Time.unscaledTime;var rt=(RectTransform)transform;rt.anchoredPosition=new Vector2(LayoutAt(now),0);
            selectionValue=Mathf.Lerp(selectionFrom,selectionTarget,Mathf.Clamp01((now-selectionAt)/.15f));
            float selectedScale=skin=="yarn"?.96f:.9f;
            float selectionScale=Mathf.Lerp(.8f,selectedScale,selectionValue),removal=RemovalProgress,scale=selectionScale*(1-removal*.5f);
            iconRoot.localScale=Vector3.one*scale;iconRoot.anchoredPosition=new Vector2(82.5f,-162.75f+removal*(1-selectionScale*.25f)*165);iconOpacity.alpha=1-removal;
            selection.gameObject.SetActive(skin=="gem"&&selectionValue>.001f);selection.rectTransform.localScale=Vector3.one*selectionValue;
            var yc=yarnSelection.color;yc.a=selectionValue;yarnSelection.color=yc;
            var sc=shimmerSelection.color;sc.a=selectionValue;shimmerSelection.color=sc;

            float t=(Time.unscaledTime-lastRemainingAt)/.22f;float angle=t<1?3*Mathf.Sin(t*Mathf.PI*4)*(1-t):0;
            if(skin=="yarn"){iconRoot.localRotation=Quaternion.Euler(0,0,-angle);yarnSelection.rectTransform.localRotation=Quaternion.Euler(0,0,angle);}
            else iconRoot.localRotation=Quaternion.identity;
            if(removeAt>=0)
            {
                if(removal>=1)gameObject.SetActive(false);
            }
            rt.localScale=Vector3.one;
        }
        void OnDestroy(){Destroy(gemMaterial);Destroy(shimmerMaterial);}
    }
}
