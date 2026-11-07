using System;
using UnityEngine;
using UnityEngine.UI;

namespace GlitterPixel
{
    public sealed class GlitterToolPurchasePanel : GlitterUIPanel
    {
        [SerializeField] GlitterEconomyView view;
        [SerializeField] Button closeButton;
        [SerializeField] RewardAdButton rewardButton;
        public event Action<string> FreeRequested;
        public event Action<string,float> SoundRequested;
        string toolId;
        bool freeAvailable;
        void Awake()
        {
            rewardButton.adsBtn.onClick.AddListener(PlayRewardClick);
            if(closeButton)closeButton.onClick.AddListener(OnClose);
        }
        public override void Refresh(object data=null)
        {
            if(!(data is GlitterPurchasePanelData snapshot))throw new ArgumentException("ToolPurchase requires a product snapshot.");
            toolId=snapshot.ToolId;freeAvailable=snapshot.FreeAvailable;
            if (snapshot.UseRewardedAd) rewardButton.Init(OnRewarded, nameof(GlitterToolPurchasePanel));
            else rewardButton.InitDirectClaim(OnRewarded);
            if(!freeAvailable)rewardButton.CancelPendingRequest();
            view.Show(snapshot);
        }
        public void SetReceiving(bool receiving)=>view.SetPurchaseReceiving(receiving);
        void PlayRewardClick(){if(freeAvailable&&isOpen&&rewardButton.adsBtn.interactable)SoundRequested?.Invoke("assets/audio/sfx/ui_tap",.7f);}
        void OnRewarded()
        {
            if(!freeAvailable||!isOpen||!isActiveAndEnabled)return;
            freeAvailable=false;
            FreeRequested?.Invoke(toolId);
        }
        public void OnClose(){SoundRequested?.Invoke("assets/audio/sfx/ui_tap",.7f);Hide();}
        public override void Hide()
        {
            freeAvailable=false;
            if(rewardButton)rewardButton.CancelPendingRequest();
            base.Hide();
        }
        protected override void OnDisable()
        {
            freeAvailable=false;
            if(rewardButton)rewardButton.CancelPendingRequest();
            base.OnDisable();
        }
        protected override void OnDestroy()
        {
            if(rewardButton)
            {
                rewardButton.CancelPendingRequest();
                if(rewardButton.adsBtn)rewardButton.adsBtn.onClick.RemoveListener(PlayRewardClick);
            }
            if(closeButton)closeButton.onClick.RemoveListener(OnClose);
            base.OnDestroy();
        }
    }
}
