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
        public GlitterApp app;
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
                if(app.Player.skin=="yarn")for(int i=yarnLayers.Length-1;i>=0;i--)if(yarnLayers[i].gameObject.activeSelf)return RectTransformUtility.WorldToScreenPoint(null,yarnLayers[i].rectTransform.TransformPoint(yarnLayers[i].rectTransform.rect.center));
                return RectTransformUtility.WorldToScreenPoint(null,iconRoot.TransformPoint(iconRoot.rect.center));
            }
        }
        public bool ThreadOrigin(out Vector2 origin)
        {
            if(gameObject.activeInHierarchy)for(int i=yarnLayers.Length-1;i>=0;i--)if(yarnLayers[i].gameObject.activeSelf)
            {origin=RectTransformUtility.WorldToScreenPoint(null,yarnLayers[i].rectTransform.TransformPoint(yarnLayers[i].rectTransform.rect.center));return true;}
            origin=Vector2.zero;return false;
        }
        public void Configure(GlitterApp owner,int group,Color color)
        {
            app=owner;Group=group;number.text=(group+1).ToString();shimmerBase.color=color;
            Destroy(gemMaterial);gemMaterial=new Material(gemCompositeTemplate);gemMaterial.SetColor("gem_color",color);gemBase.material=gemMaterial;gemBase.color=Color.white;
            Destroy(shimmerMaterial);shimmerMaterial=new Material(shimmerPaletteTemplate);shimmerMaterial.SetColor("palette_color",color);shimmerBase.material=shimmerMaterial;shimmerBase.color=Color.white;shimmerDetail.gameObject.SetActive(false);
            gemHighlight.gameObject.SetActive(false);
            foreach(var piece in yarnLayers)piece.color=color;
            button.onClick.RemoveAllListeners();
            removeAt=-1;lastRemaining=-1;lastRemainingAt=-100;first=true;selectionValue=selectionFrom=selectionTarget=app.Selected==group?1:0;selectionAt=Time.unscaledTime;
            iconOpacity.alpha=1;gameObject.SetActive(true);ApplySkin();
        }
        public void ApplySkin()
        {
            string skin=app.Player.skin;gem.SetActive(skin=="gem");yarn.SetActive(skin=="yarn");shimmer.SetActive(skin=="shimmer");
            selection.gameObject.SetActive(skin=="gem");
        }
        public void SetSlot(int slot)
        {
            float target=17+slot*110,now=Time.unscaledTime;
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
            if(app==null||app.State==null||Group>=app.State.Board.Pixels.Length)return;
            float now=Time.unscaledTime;var rt=(RectTransform)transform;rt.anchoredPosition=new Vector2(LayoutAt(now),0);
            bool selected=app.Selected==Group;float target=selected?1:0;
            if(selectionTarget!=target){selectionFrom=selectionValue;selectionTarget=target;selectionAt=now;}
            selectionValue=Mathf.Lerp(selectionFrom,selectionTarget,Mathf.Clamp01((now-selectionAt)/.15f));
            float selectedScale=app.Player.skin=="yarn"?.96f:.9f;
            float selectionScale=Mathf.Lerp(.8f,selectedScale,selectionValue),removal=RemovalProgress,scale=selectionScale*(1-removal*.5f);
            iconRoot.localScale=Vector3.one*scale;iconRoot.anchoredPosition=new Vector2(55,-108.5f+removal*(1-selectionScale*.25f)*110);iconOpacity.alpha=1-removal;
            selection.gameObject.SetActive(app.Player.skin=="gem"&&selectionValue>.001f);selection.rectTransform.localScale=Vector3.one*selectionValue;
            var yc=yarnSelection.color;yc.a=selectionValue;yarnSelection.color=yc;
            var sc=shimmerSelection.color;sc.a=selectionValue;shimmerSelection.color=sc;
            int total=app.State.Board.Pixels[Group].Count,remaining=total-app.State.VisibleCount[Group];
            float done=total>0?(float)(total-remaining)/total:0;if(ring.progress!=done){ring.progress=done;ring.SetVerticesDirty();}
            int visible=Mathf.CeilToInt(remaining*5f/Mathf.Max(1,total));
            for(int i=0;i<yarnLayers.Length;i++)yarnLayers[i].gameObject.SetActive(i<visible);
            if(remaining!=lastRemaining){if(lastRemaining>=0)lastRemainingAt=Time.unscaledTime;lastRemaining=remaining;}
            float t=(Time.unscaledTime-lastRemainingAt)/.22f;float angle=t<1?3*Mathf.Sin(t*Mathf.PI*4)*(1-t):0;
            if(app.Player.skin=="yarn"){iconRoot.localRotation=Quaternion.Euler(0,0,-angle);yarnSelection.rectTransform.localRotation=Quaternion.Euler(0,0,angle);}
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
