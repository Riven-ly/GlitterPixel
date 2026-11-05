using System;
using UnityEngine;

namespace GlitterPixel
{
    public sealed class GlitterToolPurchasePanel : GlitterUIPanel
    {
        [SerializeField] GlitterEconomyView view;
        public event Action<string> BuyRequested,FreeRequested;
        public event Action<string,float> SoundRequested;
        string toolId;
        int price;
        bool freeAvailable;
        public override void Refresh(object data=null)
        {
            if(!(data is GlitterPurchasePanelData snapshot))throw new ArgumentException("ToolPurchase requires a product snapshot.");
            toolId=snapshot.ToolId;price=snapshot.Price;freeAvailable=snapshot.FreeAvailable;view.Show(snapshot);
        }
        public void UpdateWallet(int coins)=>view.LayoutPurchase(coins>=price);
        public void SetReceiving(bool receiving)=>view.SetPurchaseReceiving(receiving);
        public void OnBuy(){SoundRequested?.Invoke("assets/audio/sfx/ui_tap",.7f);BuyRequested?.Invoke(toolId);}
        public void OnFree(){if(!freeAvailable)return;SoundRequested?.Invoke("assets/audio/sfx/ui_tap",.7f);FreeRequested?.Invoke(toolId);}
        public void OnClose()=>Hide();
    }
}
