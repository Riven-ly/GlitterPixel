using System;
using UnityEngine;
using UnityEngine.UI;

namespace GlitterPixel
{
    public sealed class GlitterToolPurchasePanel : GlitterUIPanel
    {
        [SerializeField] GlitterEconomyView view;
        [SerializeField] Button closeButton;
        public event Action<string> BuyRequested,FreeRequested;
        public event Action<string,float> SoundRequested;
        string toolId;
        int price;
        bool freeAvailable;
        Button buyButton;
        void Awake()
        {
            buyButton=view.buyButton.GetComponent<Button>();
            buyButton.onClick.AddListener(OnBuy);view.freeAction.onClick.AddListener(OnFree);
            if(closeButton)closeButton.onClick.AddListener(OnClose);
        }
        public override void Refresh(object data=null)
        {
            if(!(data is GlitterPurchasePanelData snapshot))throw new ArgumentException("ToolPurchase requires a product snapshot.");
            toolId=snapshot.ToolId;price=snapshot.Price;freeAvailable=snapshot.FreeAvailable;view.Show(snapshot);
        }
        public void UpdateWallet(int coins)=>view.LayoutPurchase(coins>=price);
        public void SetReceiving(bool receiving)=>view.SetPurchaseReceiving(receiving);
        public void OnBuy(){SoundRequested?.Invoke("assets/audio/sfx/ui_tap",.7f);BuyRequested?.Invoke(toolId);}
        public void OnFree(){if(!freeAvailable)return;SoundRequested?.Invoke("assets/audio/sfx/ui_tap",.7f);FreeRequested?.Invoke(toolId);}
        public void OnClose(){SoundRequested?.Invoke("assets/audio/sfx/ui_tap",.7f);Hide();}
        protected override void OnDestroy()
        {
            if(buyButton)buyButton.onClick.RemoveListener(OnBuy);
            if(view&&view.freeAction)view.freeAction.onClick.RemoveListener(OnFree);
            if(closeButton)closeButton.onClick.RemoveListener(OnClose);
            base.OnDestroy();
        }
    }
}
