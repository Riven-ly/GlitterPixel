using System;
using UnityEngine;
using UnityEngine.UI;

namespace GlitterPixel
{
    public sealed class GlitterToolUnlockedPanel : GlitterUIPanel
    {
        [SerializeField] GlitterToolUnlockedView view;
        [SerializeField] Button closeButton;
        public event Action<string> Acknowledged;
        public event Action<string,float> SoundRequested;
        string toolId;
        void Awake(){if(closeButton)closeButton.onClick.AddListener(OnAcknowledge);}
        public override void Refresh(object data=null)
        {
            if(!(data is GlitterUnlockPanelData snapshot))throw new ArgumentException("ToolUnlocked requires an unlock snapshot.");
            toolId=snapshot.ToolId;view.Show(snapshot);
        }
        public void OnAcknowledge(){SoundRequested?.Invoke("assets/audio/sfx/ui_tap",.7f);Acknowledged?.Invoke(toolId);Hide();}
        protected override void OnDestroy()
        {if(closeButton)closeButton.onClick.RemoveListener(OnAcknowledge);base.OnDestroy();}
    }
}
