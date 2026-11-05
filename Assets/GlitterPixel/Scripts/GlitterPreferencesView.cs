using UnityEngine;
using UnityEngine.UI;

namespace GlitterPixel
{
    public sealed class GlitterPreferencesView : MonoBehaviour
    {
        public GlitterApp app;
        public RectTransform settingsCard,skinCard;
        public CanvasGroup settingsOpacity;
        public GameObject homeAction,continueAction;
        public Button[] skinUses;
        public Text[] skinUseLabels;
        public Text skinStatus;
        public Sprite useTexture,inUseTexture;
        public CanvasGroup[] skinEntryOpacity;
        int state,releaseFrame=-1;
        float elapsed,alphaFrom,scaleFrom;
        readonly bool[] initialized=new bool[4],values=new bool[4];
        readonly float[] knobAge=new float[4],knobFrom=new float[4],knobTarget=new float[4];
        string skinSignature="";
        public int SettingsState=>state;
        public float SettingsElapsed=>elapsed;
        static float BackOut(float t){float p=t-1;return 1+2.70158f*p*p*p+1.70158f*p*p;}
        public void OpenSettings(bool home)
        {
            LayoutSettings(home);state=1;elapsed=0;releaseFrame=-1;settingsOpacity.alpha=0;settingsCard.localScale=Vector3.one*.9f;
        }
        public void CloseSettings()
        {state=3;elapsed=0;alphaFrom=settingsOpacity.alpha;scaleFrom=settingsCard.localScale.x;}
        public void ResetMotion()
        {state=0;releaseFrame=-1;settingsOpacity.alpha=1;settingsCard.localScale=Vector3.one;}
        public bool Tick(float delta)
        {
            for(int i=0;i<4;i++)if(knobAge[i]<.12f)
            {knobAge[i]+=delta;float t=Mathf.Clamp01(knobAge[i]/.12f);app.settingKnobs[i].rectTransform.anchoredPosition=new Vector2(Mathf.Lerp(knobFrom[i],knobTarget[i],1-(1-t)*(1-t)),-3);}
            if(releaseFrame>=0&&Time.frameCount>=releaseFrame){releaseFrame=-1;return true;}
            if(state!=1&&state!=3)return false;elapsed+=delta;
            if(state==1)
            {
                settingsOpacity.alpha=Mathf.Clamp01(BackOut(Mathf.Clamp01(elapsed/.18f)));settingsCard.localScale=Vector3.one*Mathf.LerpUnclamped(.9f,1,BackOut(Mathf.Clamp01(elapsed/.24f)));
                if(elapsed>=.24f){state=2;settingsOpacity.alpha=1;settingsCard.localScale=Vector3.one;}
            }
            else
            {
                float t=Mathf.Clamp01(elapsed/.14f),e=t*t;settingsOpacity.alpha=Mathf.Lerp(alphaFrom,0,e);settingsCard.localScale=Vector3.one*Mathf.Lerp(scaleFrom,.96f,e);
                if(t>=1){state=0;app.settingsPanel.SetActive(false);settingsCard.localScale=Vector3.one;releaseFrame=Time.frameCount+1;}
            }
            return false;
        }
        public void SetToggle(int i,bool value,bool animate)
        {
            app.settingTracks[i].sprite=GlitterAssets.Sprite("assets/ui/settings/btn_kaiguan_"+(value?"kai":"guan"));float target=value?57:3;
            knobFrom[i]=app.settingKnobs[i].rectTransform.anchoredPosition.x;knobTarget[i]=target;knobAge[i]=initialized[i]&&values[i]!=value&&animate?0:.12f;
            if(knobAge[i]>=.12f)app.settingKnobs[i].rectTransform.anchoredPosition=new Vector2(target,-3);initialized[i]=true;values[i]=value;
        }
        public void LayoutSettings(bool home)
        {
            var size=((RectTransform)app.canvas.transform).rect.size;settingsCard.pivot=new Vector2(.5f,.5f);settingsCard.anchoredPosition=new Vector2(size.x*.5f,-606-(size.y-1280)*.5f);settingsCard.sizeDelta=new Vector2(662,home?569:696);homeAction.SetActive(!home);continueAction.SetActive(!home);
        }
        public void LayoutSkins()
        {
            var safe=Screen.safeArea;float scale=app.canvas.scaleFactor,w=safe.width/scale,h=safe.height/scale,u=Mathf.Min(1,Mathf.Min(w/680,h/(644+52)));var center=app.DesignPoint(safe.center);
            skinCard.pivot=new Vector2(.5f,.5f);skinCard.sizeDelta=new Vector2(630,644);skinCard.localScale=Vector3.one*u;skinCard.anchoredPosition=new Vector2(center.x,-center.y+2*u);
        }
        public void SyncSkins(string reason,bool force=false)
        {
            if(!app.skinPanel.activeSelf)return;string signature=app.Player.skin+"|"+app.Player.gemVariant+"|"+reason;if(signature==skinSignature&&!force)return;skinSignature=signature;
            string[] ids={"gem","yarn","shimmer"};
            for(int i=0;i<3;i++)
            {
                bool active=ids[i]==app.Player.skin;skinUses[i].interactable=!active&&reason.Length==0;skinUseLabels[i].text=active?"In Use":"Use";skinUses[i].GetComponent<Image>().sprite=active?inUseTexture:useTexture;
                var stroke=skinUseLabels[i].GetComponent<GlitterTextOutline>();stroke.stroke=active?new Color32(108,166,81,255):new Color32(76,136,19,255);skinUseLabels[i].SetVerticesDirty();skinUses[i].GetComponent<CanvasGroup>().alpha=!active&&reason.Length>0?.65f:1;
            }
            skinStatus.text=reason.Length>0?reason:"More styles coming soon!";
        }
        public void SetSkinEntryAvailable(bool available)
        {foreach(var group in skinEntryOpacity){group.alpha=available?1:.45f;group.GetComponent<Button>().interactable=available;}}
    }
}
