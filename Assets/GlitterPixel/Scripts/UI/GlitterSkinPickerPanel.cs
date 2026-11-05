using System;
using UnityEngine;
using UnityEngine.UI;

namespace GlitterPixel
{
    public sealed class GlitterSkinPickerPanel : GlitterUIPanel
    {
        [SerializeField] GlitterSkinPickerView view;
        [SerializeField] Button closeButton;
        [SerializeField] GlitterDialogShade shade;
        public event Action<string> Selected;
        public event Action<string> GemVariantSelected;
        public event Action<string,float> SoundRequested;
        string selected,reason,currentVariant="single";
        void Awake()
        {
            if(closeButton)closeButton.onClick.AddListener(OnClose);
            if(shade)shade.pressed.AddListener(OnClose);
            view.skinUses[0].onClick.AddListener(OnUseGem);
            view.skinUses[1].onClick.AddListener(OnUseYarn);
            view.skinUses[2].onClick.AddListener(OnUseShimmer);
        }
        public override void Refresh(object data=null)
        {
            if(!(data is GlitterSkinPanelData snapshot))throw new ArgumentException("SkinPicker requires a skin snapshot.");
            selected=snapshot.SelectedSkin;currentVariant=snapshot.GemVariant??"single";reason=snapshot.UnavailableReason??"";view.SyncSkins(selected,reason);
        }
        public void OnUseGem()=>Select("gem");
        public void OnUseYarn()=>Select("yarn");
        public void OnUseShimmer()=>Select("shimmer");
        public void OnToggleGemVariant()
        {
            if(reason.Length!=0)return;
            currentVariant=currentVariant=="multiline"?"single":"multiline";
            SoundRequested?.Invoke("assets/audio/sfx/ui_tap",.7f);GemVariantSelected?.Invoke(currentVariant);
        }
        void Select(string skin)
        {if(reason.Length!=0||skin==selected)return;SoundRequested?.Invoke("assets/audio/sfx/ui_tap",.7f);Selected?.Invoke(skin);}
        public void OnClose(){SoundRequested?.Invoke("assets/audio/sfx/ui_tap",.7f);Hide();}
        protected override void OnDestroy()
        {
            if(closeButton)closeButton.onClick.RemoveListener(OnClose);
            if(shade)shade.pressed.RemoveListener(OnClose);
            if(view)
            {
                view.skinUses[0].onClick.RemoveListener(OnUseGem);
                view.skinUses[1].onClick.RemoveListener(OnUseYarn);
                view.skinUses[2].onClick.RemoveListener(OnUseShimmer);
            }
            base.OnDestroy();
        }
    }
}
