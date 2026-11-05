using System;
using UnityEngine;

namespace GlitterPixel
{
    public sealed class GlitterSkinPickerPanel : GlitterUIPanel
    {
        [SerializeField] GlitterSkinPickerView view;
        public event Action<string> Selected;
        public event Action<string> GemVariantSelected;
        public event Action<string,float> SoundRequested;
        string selected,reason,currentVariant="single";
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
        public void OnClose()=>Hide();
    }
}
