using System;
using UnityEngine;
using UnityEngine.UI;

namespace GlitterPixel
{
    // SettingsDialog-only presentation. SkinPicker owns a separate local view.
    public sealed class GlitterPreferencesView : MonoBehaviour
    {
        public RectTransform settingsCard;
        public CanvasGroup settingsOpacity;
        public GameObject homeAction,continueAction;
        public Image[] settingTracks,settingKnobs;
        public Sprite toggleOn,toggleOff;
        public event Action Closed;
        int state,releaseFrame=-1;
        float elapsed,alphaFrom,scaleFrom;
        bool fromHome;
        readonly bool[] initialized=new bool[4],values=new bool[4];
        readonly float[] knobAge=new float[4],knobFrom=new float[4],knobTarget=new float[4],knobX=new float[4];
        public int SettingsState=>state;
        public float SettingsElapsed=>elapsed;
        RectTransform Root=>(RectTransform)transform;
        static float BackOut(float t){float p=t-1;return 1+2.70158f*p*p*p+1.70158f*p*p;}

        public void OpenSettings(bool home,bool animate=true)
        {
            LayoutSettings(home);state=animate?1:2;elapsed=0;releaseFrame=-1;
            settingsOpacity.alpha=animate?0:1;settingsCard.localScale=Vector3.one*(animate ? .9f : 1f);
        }
        public void CloseSettings()
        {
            if(state==3)return;
            state=3;elapsed=0;alphaFrom=settingsOpacity.alpha;scaleFrom=settingsCard.localScale.x;
        }
        public void ResetMotion(){state=0;releaseFrame=-1;settingsOpacity.alpha=1;settingsCard.localScale=Vector3.one;}
        void PlaceKnob(int index,float x)
        {
            knobX[index]=x;var rect=settingKnobs[index].rectTransform;
            GlitterUILayout.SetRect(rect,new Rect(x,4.5f,rect.rect.width,rect.rect.height));
        }
        public bool Tick(float delta)
        {
            for(int i=0;i<Math.Min(4,settingKnobs.Length);i++)if(knobAge[i]<.12f)
            {
                knobAge[i]+=delta;float t=Mathf.Clamp01(knobAge[i]/.12f);
                PlaceKnob(i,Mathf.Lerp(knobFrom[i],knobTarget[i],1-(1-t)*(1-t)));
            }
            if(releaseFrame>=0&&Time.frameCount>=releaseFrame){releaseFrame=-1;return true;}
            if(state!=1&&state!=3)return false;elapsed+=delta;
            if(state==1)
            {
                settingsOpacity.alpha=Mathf.Clamp01(BackOut(Mathf.Clamp01(elapsed/.18f)));
                settingsCard.localScale=Vector3.one*Mathf.LerpUnclamped(.9f,1,BackOut(Mathf.Clamp01(elapsed/.24f)));
                if(elapsed>=.24f){state=2;settingsOpacity.alpha=1;settingsCard.localScale=Vector3.one;}
            }
            else
            {
                float t=Mathf.Clamp01(elapsed/.14f),e=t*t;
                settingsOpacity.alpha=Mathf.Lerp(alphaFrom,0,e);settingsCard.localScale=Vector3.one*Mathf.Lerp(scaleFrom,.96f,e);
                if(t>=1){state=0;settingsCard.localScale=Vector3.one;releaseFrame=Time.frameCount+1;}
            }
            return false;
        }
        void Update(){if(Tick(Time.unscaledDeltaTime))Closed?.Invoke();}
        void OnRectTransformDimensionsChange(){if(state!=0)LayoutSettings(fromHome);}
        public void SetToggle(int i,bool value,bool animate)
        {
            if(i<0||i>=4||i>=settingTracks.Length||i>=settingKnobs.Length)throw new ArgumentOutOfRangeException(nameof(i));
            settingTracks[i].sprite=value?toggleOn:toggleOff;float target=value?85.5f:4.5f;
            knobFrom[i]=initialized[i]?knobX[i]:target;knobTarget[i]=target;
            knobAge[i]=initialized[i]&&values[i]!=value&&animate?0:.12f;
            if(knobAge[i]>=.12f)PlaceKnob(i,target);
            initialized[i]=true;values[i]=value;
        }
        public void LayoutSettings(bool home)
        {
            fromHome=home;
            var size=Root.rect.size;settingsCard.pivot=new Vector2(.5f,.5f);
            GlitterUILayout.SetPivotPosition(settingsCard,new Vector2(size.x*.5f,909+(size.y-1920)*.5f));
            GlitterUILayout.SetSize(settingsCard,new Vector2(993,home?853.5f:1044));homeAction.SetActive(!home);continueAction.SetActive(!home);
        }
    }
}
