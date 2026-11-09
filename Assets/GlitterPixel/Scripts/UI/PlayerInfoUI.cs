using System;
using System.Collections.Generic;
using UnityEngine;

namespace GlitterPixel
{
    public sealed class PlayerInfoUI : GlitterUIPanel
    {
        const int PopupCollectionSortingOrder = 790;

        public RectTransform root;
        public RectTransform point1, point2;
        public GlitterCompletionCoinBalance balance;
        public Canvas goldCanvas;
        public RectTransform withdrawalPoint;
        public event Action CoinAnchorChanged;
        public Vector2 CoinScreenCenter => balance.CoinScreenCenter;
        public int DisplayedCoins => balance.Balance;
        public bool HoldingCoins => balance.Held;
        public bool GoldRaised => collectionLayerRaised || spending || colorCollections.Count > 0;
        readonly Dictionary<string,int> colorCollections = new Dictionary<string,int>();
        int pendingColorAmount;
        string collectingId;
        bool spending, collectionLayerRaised;
        Vector2 lastCoinAnchor;

        private void Awake()
        {
            RectTransform rect = root.GetComponent<RectTransform>();
            float topBlockHeight = Screen.height - Screen.safeArea.yMax;
            rect.offsetMax = new Vector2(0, topBlockHeight > 0f ? 50f - topBlockHeight : 0f);
        }
        public override void Refresh(object data = null)
        {
            // Reopening for collection preserves the held reward balance.
            if (data == null) { ApplySorting(); return; }
            if (!(data is int wallet)) throw new ArgumentException("Player info requires the current wallet.", nameof(data));
            collectingId = null; spending = collectionLayerRaised = false;
            colorCollections.Clear(); pendingColorAmount = 0;
            balance.Setup(null, wallet);
            ApplySorting();
        }

        public void SetPage(bool isHome)
        {
            balance.transform.SetParent(isHome ? point1 : point2, false);
            balance.transform.localPosition = Vector3.zero;
            CoinAnchorChanged?.Invoke();
        }
        int VisibleWallet(int wallet) => Math.Max(0, wallet - pendingColorAmount);
        public void WalletChanged(int wallet) => balance.WalletChanged(VisibleWallet(wallet));
        public void HoldWallet() => balance.Hold();
        public void PrepareCompletion(GlitterCompletionReceipt receipt, int wallet) => balance.Setup(receipt, VisibleWallet(wallet));

        public void BeginColorReward(string id, int amount, int wallet)
        {
            if (amount <= 0 || colorCollections.ContainsKey(id)) return;
            colorCollections.Add(id, amount); pendingColorAmount += amount;
            WalletChanged(wallet); ApplySorting(); lastCoinAnchor = CoinScreenCenter;
        }
        public void ReceiveColorReward(string id, int amount, int wallet)
        {
            if (!colorCollections.TryGetValue(id, out int remaining)) return;
            int arrived = Math.Min(remaining, Math.Max(0, amount));
            if (arrived == 0) return;
            colorCollections[id] = remaining - arrived; pendingColorAmount -= arrived;
            if (balance.Held) balance.AddArrival(arrived);
            else { WalletChanged(wallet); balance.PlayPulse(); }
        }
        public void FinishColorReward(string id, int wallet)
        {
            if (!colorCollections.TryGetValue(id, out int remaining)) return;
            colorCollections.Remove(id); pendingColorAmount -= remaining;
            if (remaining > 0) balance.AddArrival(remaining);
            WalletChanged(wallet); ApplySorting();
        }

        public void BeginCollection(string receiptId)
        {
            collectingId = receiptId; collectionLayerRaised = true;
            ApplySorting(); lastCoinAnchor = CoinScreenCenter;
        }
        public void ReceiveCoin(string receiptId, int amount)
        { if (receiptId == collectingId) balance.AddArrival(amount); }
        public void FinishCollection(string receiptId, int wallet, bool keepLayerRaised = true)
        {
            if (receiptId != collectingId) return;
            collectingId = null;
            collectionLayerRaised = keepLayerRaised;
            balance.Release(VisibleWallet(wallet));
            ApplySorting();
        }
        public void CancelCollection(int wallet)
        {
            collectingId = null; collectionLayerRaised = false; balance.Release(VisibleWallet(wallet)); ApplySorting();
        }
        public void BeginSpend() { spending = true; balance.PlayPulse(); ApplySorting(); }
        public void FinishSpend() { spending = false; ApplySorting(); }
        void ApplySorting()
        {
            if (!goldCanvas) return;
            goldCanvas.overrideSorting = true;
            if (collectionLayerRaised)
                goldCanvas.sortingOrder = PopupCollectionSortingOrder;
            else
                goldCanvas.sortingOrder = GoldRaised ? 750 : 610;
        }

        void LateUpdate()
        {
            // Follow the destination only while the coin animation is running.
            if (collectingId == null && colorCollections.Count == 0) return;
            var anchor = CoinScreenCenter;
            if ((anchor - lastCoinAnchor).sqrMagnitude < .01f) return;
            lastCoinAnchor = anchor; CoinAnchorChanged?.Invoke();
        }
        protected override void OnDisable()
        {
            collectingId = null; spending = collectionLayerRaised = false;
            colorCollections.Clear(); pendingColorAmount = 0; ApplySorting();
            if (balance) balance.ResetPresentation();
            base.OnDisable();
        }
    }
}
