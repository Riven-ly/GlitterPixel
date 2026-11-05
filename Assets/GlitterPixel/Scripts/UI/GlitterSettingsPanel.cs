using System;
using UnityEngine;

namespace GlitterPixel
{
    public sealed class GlitterSettingsPanel : GlitterUIPanel
    {
        [SerializeField] GlitterPreferencesView view;
        public event Action<GlitterSettingId,bool> Changed;
        public event Action HomeRequested,RestartRequested;
        public event Action<string,float> SoundRequested;
        readonly bool[] values=new bool[4];
        bool closing;
        void Awake(){if(view)view.Closed+=CompleteClose;}
        public override void Refresh(object data=null)
        {
            if(!(data is GlitterSettingsPanelData snapshot))throw new ArgumentException("Settings requires a settings snapshot.");
            closing=false;ApplySnapshot(snapshot,false);view.OpenSettings(snapshot.FromHome,panelAnim==null);
        }
        public void ApplySnapshot(GlitterSettingsPanelData snapshot,bool animate=true)
        {
            for(int i=0;i<4;i++){values[i]=snapshot.Value((GlitterSettingId)i);view.SetToggle(i,values[i],animate);}
            view.LayoutSettings(snapshot.FromHome);
        }
        public void OnToggleSound()=>Toggle(GlitterSettingId.Sound);
        public void OnToggleVibration()=>Toggle(GlitterSettingId.Vibration);
        public void OnToggleHighlight()=>Toggle(GlitterSettingId.Highlight);
        public void OnToggleAutoSwitch()=>Toggle(GlitterSettingId.AutoSwitch);
        void Toggle(GlitterSettingId setting)
        {int i=(int)setting;values[i]=!values[i];view.SetToggle(i,values[i],true);SoundRequested?.Invoke("assets/audio/sfx/ui_tap",.7f);Changed?.Invoke(setting,values[i]);}
        public void OnClose()=>Hide();
        public void OnHome(){HomeRequested?.Invoke();if(gameObject.activeInHierarchy)Hide();}
        public void OnRestart(){RestartRequested?.Invoke();if(gameObject.activeInHierarchy)Hide();}
        public override void Hide(){if(closing)return;closing=true;if(panelAnim||!view)base.Hide();else view.CloseSettings();}
        void CompleteClose(){closing=false;base.Hide();}
        protected override void OnDisable(){closing=false;if(view)view.ResetMotion();base.OnDisable();}
        protected override void OnDestroy(){if(view)view.Closed-=CompleteClose;base.OnDestroy();}
    }
}
