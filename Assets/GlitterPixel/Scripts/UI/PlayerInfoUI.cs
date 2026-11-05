using System;
using UnityEngine;

namespace GlitterPixel
{
    public sealed class PlayerInfoUI : GlitterUIPanel
    {
        public RectTransform root;
        public RectTransform point1, point2;
        public GlitterCompletionCoinBalance balance;
        public Canvas goldCanvas;
        public event Action CoinAnchorChanged;
        public Vector2 CoinScreenCenter => balance.CoinScreenCenter;
        public int DisplayedCoins => balance.Balance;
        public bool HoldingCoins => balance.Held;
        public bool GoldRaised => collectionLayerRaised || spending;
        string collectingId;
        bool spending, collectionLayerRaised;
        Vector2 lastCoinAnchor;

        private void Awake()
        {
            RectTransform rect = root.GetComponent<RectTransform>();
            float topBlockHeight = Screen.height - Screen.safeArea.yMax;
            rect.offsetMax = new Vector2(0, -topBlockHeight);
        }
        public override void Refresh(object data = null)
        {
            // Reopening for collection preserves the held reward balance.
            if (data == null) { ApplySorting(); return; }
            if (!(data is int wallet)) throw new ArgumentException("Player info requires the current wallet.", nameof(data));
            collectingId = null; spending = collectionLayerRaised = false;
            balance.Setup(null, wallet);
            ApplySorting();
        }

        public void SetPage(bool isHome)
        {
            balance.transform.SetParent(isHome ? point1 : point2, false);
            balance.transform.localPosition = Vector3.zero;
            CoinAnchorChanged?.Invoke();
        }
        public void WalletChanged(int wallet) => balance.WalletChanged(wallet);
        public void HoldWallet() => balance.Hold();
        public void PrepareCompletion(GlitterCompletionReceipt receipt, int wallet) => balance.Setup(receipt, wallet);

        public void BeginCollection(string receiptId)
        {
            collectingId = receiptId; collectionLayerRaised = true;
            ApplySorting(); lastCoinAnchor = CoinScreenCenter;
        }
        public void ReceiveCoin(string receiptId, int amount)
        { if (receiptId == collectingId) balance.AddArrival(amount); }
        public void FinishCollection(string receiptId, int wallet)
        {
            if (receiptId != collectingId) return;
            collectingId = null; balance.Release(wallet); ApplySorting();
        }
        public void CancelCollection(int wallet)
        {
            collectingId = null; collectionLayerRaised = false; balance.Release(wallet); ApplySorting();
        }
        public void BeginSpend() { spending = true; balance.PlayPulse(); ApplySorting(); }
        public void FinishSpend() { spending = false; ApplySorting(); }
        void ApplySorting()
        {
            if (!goldCanvas) return;
            goldCanvas.overrideSorting = true;
            goldCanvas.sortingOrder = GoldRaised ? 750 : 610;
        }

        void LateUpdate()
        {
            // Follow the destination only while the coin animation is running.
            if (collectingId == null) return;
            var anchor = CoinScreenCenter;
            if ((anchor - lastCoinAnchor).sqrMagnitude < .01f) return;
            lastCoinAnchor = anchor; CoinAnchorChanged?.Invoke();
        }
        protected override void OnDisable()
        {
            collectingId = null; spending = collectionLayerRaised = false; ApplySorting();
            if (balance) balance.ResetPresentation();
            base.OnDisable();
        }
    }
}
