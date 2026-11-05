using System;
using UnityEngine;
using UnityEngine.UI;

namespace GlitterPixel
{
    public sealed class GlitterSettingsPanel : GlitterUIPanel
    {
        [SerializeField] GlitterPreferencesView view;
        [SerializeField] Button closeButton;
        [SerializeField] GlitterDialogShade shade;
        public event Action<GlitterSettingId,bool> Changed;
        public event Action HomeRequested,RestartRequested;
        public event Action<string,float> SoundRequested;
        readonly bool[] values=new bool[4];
        bool closing;
        Button homeButton,continueButton,soundButton,vibrationButton,highlightButton,autoSwitchButton;
        void Awake()
        {
            if(closeButton)closeButton.onClick.AddListener(OnClose);
            if(shade)shade.pressed.AddListener(OnClose);
            if(!view)return;
            view.Closed+=CompleteClose;
            homeButton=view.homeAction.GetComponent<Button>();continueButton=view.continueAction.GetComponent<Button>();
            soundButton=view.settingTracks[0].GetComponent<Button>();vibrationButton=view.settingTracks[1].GetComponent<Button>();
            highlightButton=view.settingTracks[2].GetComponent<Button>();autoSwitchButton=view.settingTracks[3].GetComponent<Button>();
            homeButton.onClick.AddListener(OnHome);continueButton.onClick.AddListener(OnClose);
            soundButton.onClick.AddListener(OnToggleSound);vibrationButton.onClick.AddListener(OnToggleVibration);
            highlightButton.onClick.AddListener(OnToggleHighlight);autoSwitchButton.onClick.AddListener(OnToggleAutoSwitch);
        }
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
        {int i=(int)setting;values[i]=!values[i];view.SetToggle(i,values[i],true);Changed?.Invoke(setting,values[i]);SoundRequested?.Invoke("assets/audio/sfx/ui_tap",.7f);}
        public void OnClose(){if(closing)return;SoundRequested?.Invoke("assets/audio/sfx/ui_tap",.7f);Hide();}
        public void OnHome(){HomeRequested?.Invoke();if(gameObject.activeInHierarchy)Hide();}
        public void OnRestart(){RestartRequested?.Invoke();if(gameObject.activeInHierarchy)Hide();}
        public override void Hide(){if(closing)return;closing=true;if(panelAnim||!view)base.Hide();else view.CloseSettings();}
        void CompleteClose(){closing=false;base.Hide();}
        protected override void OnDisable(){closing=false;if(view)view.ResetMotion();base.OnDisable();}
        protected override void OnDestroy()
        {
            if(closeButton)closeButton.onClick.RemoveListener(OnClose);
            if(shade)shade.pressed.RemoveListener(OnClose);
            if(view)view.Closed-=CompleteClose;
            if(homeButton)homeButton.onClick.RemoveListener(OnHome);if(continueButton)continueButton.onClick.RemoveListener(OnClose);
            if(soundButton)soundButton.onClick.RemoveListener(OnToggleSound);if(vibrationButton)vibrationButton.onClick.RemoveListener(OnToggleVibration);
            if(highlightButton)highlightButton.onClick.RemoveListener(OnToggleHighlight);if(autoSwitchButton)autoSwitchButton.onClick.RemoveListener(OnToggleAutoSwitch);
            base.OnDestroy();
        }
    }
}
