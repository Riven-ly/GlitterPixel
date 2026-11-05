using System;
using System.Collections;
using System.Linq;
using UnityEngine;

namespace GlitterPixel
{
    public sealed partial class GlitterApp
    {
        public GlitterEconomyView economyView;
        string receiptId="",receiptMarker="";
        bool receiptActive,receiptArrived,receiptPurchased;
        float receiptElapsed;
        GlitterState receiptState;
        int purchaseBalance;
        public bool ReceiptActive=>receiptActive;
        public bool ReceiptArrived=>receiptArrived;
        public float ReceiptElapsed=>receiptElapsed;
        public string PurchaseTool=>purchaseTool;
        internal bool ToolTutorialActive=>toolIntroVisible;
        public string InventoryMarker(string id)=>receiptActive&&!receiptArrived&&receiptId==id?receiptMarker:Player.Count(id)>0?Player.Count(id).ToString():"+";

        void OpenPurchase(string id)
        {
            if(Modal||State.Complete||Completing||board.IsHintMove||board.Moving||!gamePage.activeSelf)return;
            purchaseTool=id;ClosePanels();purchasePanel.SetActive(true);economyView.SetPurchaseReceiving(false);RefreshPurchase();UpdateCoins();
        }
        void RefreshPurchase()
        {
            int i=Array.IndexOf(toolIds,purchaseTool);
            purchaseTitle.text=toolNames[i];purchaseDescription.text=toolCopy[i];purchaseQuantity.text="×"+Config.Reward(purchaseTool);
            purchasePrice.text=Config.Price(purchaseTool).ToString();purchaseFree.text="CLAIM";
            purchaseIcon.sprite=GlitterAssets.Sprite("assets/ui/gameplay/tool_purchase/"+(purchaseTool=="magic"?"wand":purchaseTool));
            economyView.LayoutPurchase(Player.coins>=Config.Price(purchaseTool));
            purchaseBalance=Player.coins;
        }
        public void BuyTool()
        {
            if(!purchasePanel.activeSelf||receiptActive||Player.Count(purchaseTool)>0)return;
            int price=Config.Price(purchaseTool);if(Player.coins<price){Toast("Not enough coins.");RefreshPurchase();return;}
            Player.coins-=price;ClaimTool(purchaseTool,Config.Reward(purchaseTool),true);
        }
        public void ClaimFreeTool()
        {
            if(!purchasePanel.activeSelf||receiptActive||Player.Count(purchaseTool)>0)return;
            ClaimTool(purchaseTool,Config.Reward(purchaseTool));
        }
        internal void ClaimTool(string id,int amount,bool purchased=false)
        {
            FinishReceipt(false);ClosePanels();CancelTool();
            receiptId=id;receiptMarker=Player.Count(id)>0?Player.Count(id).ToString():"+";receiptState=State;
            receiptActive=true;receiptArrived=false;receiptPurchased=purchased;receiptElapsed=0;
            Player.Change(id,amount);Player.Save();UpdateCoins();
            if(purchased){purchasePanel.SetActive(true);economyView.SetPurchaseReceiving(true);}
            rewardPanel.SetActive(true);rewardIcon.sprite=GlitterAssets.Sprite("assets/ui/gameplay/tools/"+(id=="magic"?"wand":id));rewardAmount.text="+"+amount;
            PlaySound("assets/audio/sfx/reward_claim",.7f);economyView.ApplyReceipt(0,toolButtons[Array.IndexOf(toolIds,id)].GetComponent<RectTransform>());RefreshInventory();
        }
        void TickEconomy(float delta)
        {
            if(receiptActive)
            {
                receiptElapsed+=delta;economyView.ApplyReceipt(receiptElapsed,toolButtons[Array.IndexOf(toolIds,receiptId)].GetComponent<RectTransform>());
                if(receiptElapsed>=1.28f&&!receiptArrived){receiptArrived=true;RefreshInventory();}
                if(receiptElapsed>=1.48f)FinishReceipt(true);
            }
            else if(purchasePanel.activeSelf)
            {
                if(State.Complete||Math.Max(Player.currentLevel+1,LevelIndex+1)<Config.Unlock(purchaseTool)||Player.Count(purchaseTool)>0)ClosePurchase();
                else if(purchaseBalance!=Player.coins)RefreshPurchase();
            }
        }
        void FinishReceipt(bool completed)
        {
            if(!receiptActive)return;string id=receiptId;var expected=receiptState;bool bought=receiptPurchased;
            receiptActive=false;receiptId="";receiptState=null;rewardPanel.SetActive(false);
            if(bought){purchasePanel.SetActive(false);economyView.SetPurchaseReceiving(false);}
            RefreshInventory();UpdateCoins();
            if(completed&&State==expected&&!State.Complete&&gamePage.activeInHierarchy&&!Modal&&!presenting&&!board.Moving&&id!="hint"&&Math.Max(Player.currentLevel+1,LevelIndex+1)>=Config.Unlock(id)&&Player.Count(id)>0)
            {
                ClearDoubleTap();Armed=id;board.ToolArmed=true;board.MarkDirty();
                ToolTutorialToolsChanged();
            }
        }
#if UNITY_EDITOR
        // Retained for inspection of the unconnected original resource; no gameplay caller exists in 1.4101.
        void ShowUnlock(string id)
        {
            CancelTool();ClearDoubleTap();unlockTool=id;int i=Array.IndexOf(toolIds,id);unlockTitle.text=toolNames[i]+" Unlocked!";
            unlockDescription.text=id=="hint"?toolCopy[0]:id=="bomb"?"Fill the surrounding area with color.":"Fill one color across the whole picture.";
            unlockIcon.sprite=GlitterAssets.Sprite("assets/ui/gameplay/tool_purchase/"+(id=="magic"?"wand":id));economyView.LayoutUnlock();unlockPanel.SetActive(true);
        }
#endif
        public void AcceptUnlock()=>unlockPanel.SetActive(false);
    }
}
