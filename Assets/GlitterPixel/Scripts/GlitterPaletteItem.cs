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
        bool hidden=true;
        public bool Hidden=>hidden;
        public event System.Action<int> Selected;
        public int Group;
        const float SelectionDuration = .15f, LayoutDuration = .3f, ShakeDuration = .22f, RemovalDuration = .3f;
        float selectionValue,selectionFrom,selectionTarget,selectionAt,removeAt=-1,lastRemainingAt=-1;int lastRemaining=-1;
        float layoutFrom,layoutTarget,layoutAt;
        public bool TutorialTransitionActive=>Time.unscaledTime-selectionAt<SelectionDuration||Time.unscaledTime-layoutAt<LayoutDuration;
        bool first=true;
        Vector3? selectionBaseScale;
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
            skin=style;hidden=false;Group=group;number.text=(group+1).ToString();shimmerBase.color=color;
            Destroy(gemMaterial);gemMaterial=new Material(gemCompositeTemplate);gemMaterial.SetColor("gem_color",color);gemBase.material=gemMaterial;gemBase.color=Color.white;
            Destroy(shimmerMaterial);shimmerMaterial=new Material(shimmerPaletteTemplate);shimmerMaterial.SetColor("palette_color",color);shimmerBase.material=shimmerMaterial;shimmerBase.color=Color.white;shimmerDetail.gameObject.SetActive(false);
            gemHighlight.gameObject.SetActive(false);
            foreach(var piece in yarnLayers)piece.color=color;
            button.onClick.RemoveListener(OnClicked);button.onClick.AddListener(OnClicked);
            removeAt=-1;lastRemaining=-1;lastRemainingAt=-1;first=true;selectionValue=selectionFrom=selectionTarget=isSelected?1:0;selectionAt=Time.unscaledTime;
            enabled=false;
            gameObject.SetActive(true);
            ApplySkin();
            ApplySelectionVisuals();
            ApplyIconPose(0);
            ApplyShake(0);
        }
        void OnClicked()=>Selected?.Invoke(Group);
        public void ResetHidden(){removeAt=-1;hidden=true;enabled=false;gameObject.SetActive(false);}
        public void SetState(int count,int left,bool isSelected,string style,bool isHidden)
        {
            hidden=isHidden;
            if(skin!=style)
            {
                skin=style;
                ApplySkin();
                ApplyIconPose(RemovalProgress);
                lastRemainingAt=-1;
                ApplyShake(0);
            }
            float now=Time.unscaledTime,target=isSelected?1:0;
            if(selectionTarget!=target)
            {
                selectionFrom=selectionValue;
                selectionTarget=target;
                selectionAt=now;
                RefreshSelectionVisibility();
                if(gameObject.activeSelf)enabled=true;
            }
            if(left!=lastRemaining)
            {
                if(lastRemaining>=0&&skin=="yarn"&&gameObject.activeSelf)
                {
                    lastRemainingAt=now;
                    enabled=true;
                }
                lastRemaining=left;
            }
            float done=count>0?(float)(count-left)/count:0;if(ring.progress!=done){ring.progress=done;ring.SetVerticesDirty();}
            int visible=Mathf.CeilToInt(left*5f/Mathf.Max(1,count));
            for(int i=0;i<yarnLayers.Length;i++)yarnLayers[i].gameObject.SetActive(i<visible||Removing);
        }
        public void ApplySkin()
        {
            gem.SetActive(skin=="gem");yarn.SetActive(skin=="yarn");shimmer.SetActive(skin=="shimmer");
            RefreshSelectionVisibility();
        }
        void RefreshSelectionVisibility()
        {
            bool visible = skin == "gem" && (selectionTarget > 0 || selectionValue > .001f);
            if(selection.gameObject.activeSelf != visible)selection.gameObject.SetActive(visible);
        }
        public void SetSlot(int slot)
        {
            float target=25.5f+slot*165,now=Time.unscaledTime;
            if(first){layoutFrom=layoutTarget=target;layoutAt=now;((RectTransform)transform).anchoredPosition=new Vector2(target,0);first=false;}
            else if(layoutTarget!=target)
            {
                layoutFrom=LayoutAt(now);
                layoutTarget=target;
                layoutAt=now;
                ((RectTransform)transform).anchoredPosition=new Vector2(layoutFrom,0);
                enabled=true;
            }
        }
        float LayoutAt(float now)=>Mathf.Lerp(layoutFrom,layoutTarget,GlitterRules.PaletteEase(Mathf.Clamp01((now-layoutAt)/LayoutDuration)));
        public void BeginRemoval()
        {
            if(removeAt>=0)return;
            removeAt=Time.unscaledTime;
            enabled=true;
        }
        public bool Removing => removeAt>=0 && Time.unscaledTime-removeAt<RemovalDuration;
        public float RemovalProgress=>removeAt<0?0:Mathf.Clamp01((Time.unscaledTime-removeAt)/RemovalDuration);
        void ApplySelectionVisuals()
        {
            var rect=selection.rectTransform;
            selectionBaseScale ??= rect.localScale;
            rect.localScale=selectionBaseScale.Value*selectionValue;
            var yc=yarnSelection.color;yc.a=selectionValue;yarnSelection.color=yc;
            var sc=shimmerSelection.color;sc.a=selectionValue;shimmerSelection.color=sc;
        }
        void ApplyIconPose(float removal)
        {
            const float popEnd = .45f;
            float selectedScale=skin=="yarn"?.96f:.9f;
            float scale=Mathf.Lerp(.8f,selectedScale,selectionValue);
            float pop = 1 + .32f * Mathf.Sin(Mathf.Clamp01(removal / popEnd) * Mathf.PI);
            float exit = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(popEnd, 1, removal));
            iconRoot.localScale = Vector3.one * (scale * pop * (1 - .65f * exit));
            iconRoot.anchoredPosition = new Vector2(82.5f, -162.75f + exit * 110);
            iconOpacity.alpha = 1 - exit;
        }
        void ApplyShake(float angle)
        {
            iconRoot.localRotation=Quaternion.Euler(0,0,-angle);
            yarnSelection.rectTransform.localRotation=Quaternion.Euler(0,0,angle);
        }
        void Update()
        {
            float now=Time.unscaledTime;
            if(layoutFrom!=layoutTarget)
            {
                float x=LayoutAt(now);
                if(now-layoutAt>=LayoutDuration)layoutFrom=x=layoutTarget;
                ((RectTransform)transform).anchoredPosition=new Vector2(x,0);
            }
            bool selectionAnimating=selectionValue!=selectionTarget;
            if(selectionAnimating)
            {
                float progress=Mathf.Clamp01((now-selectionAt)/SelectionDuration);
                selectionValue=progress>=1?selectionTarget:Mathf.Lerp(selectionFrom,selectionTarget,progress);
                ApplySelectionVisuals();
                if(progress>=1)RefreshSelectionVisibility();
            }
            float removal=RemovalProgress;
            if(selectionAnimating||removeAt>=0)ApplyIconPose(removal);
            if(lastRemainingAt>=0)
            {
                float progress=Mathf.Clamp01((now-lastRemainingAt)/ShakeDuration);
                ApplyShake(3*Mathf.Sin(progress*Mathf.PI*4)*(1-progress));
                if(progress>=1)lastRemainingAt=-1;
            }
            if(removal>=1)
            {
                enabled=false;
                gameObject.SetActive(false);
                return;
            }
            enabled=selectionValue!=selectionTarget||layoutFrom!=layoutTarget||lastRemainingAt>=0||removeAt>=0;
        }
        void OnDestroy()
        {
            if(button)button.onClick.RemoveListener(OnClicked);
            Destroy(gemMaterial);
            Destroy(shimmerMaterial);
        }
    }
}
