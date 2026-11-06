using System;
using System.Globalization;
using DG.Tweening;
using UnityEngine.UI;

namespace GlitterPixel.Withdrawal
{
    public sealed class TxElementGameStartPanel : GlitterUIPanel
    {
        public Text t1, t2, t3;
        public Button btn;
        Sequence autoHide;
        bool connected, closing;
        void Awake() => ConnectButtons();
        void ConnectButtons() { if (connected) return; btn.onClick.AddListener(OnContinueClicked); connected = true; }
        public override void Refresh(object data = null)
        {
            ConnectButtons(); StopTimer(); closing = false;
            var manager = TxElementMananger.Instance;
            if (!manager) throw new InvalidOperationException("Withdrawal requires its configured manager.");
            t1.text = WithdrawalLocalization.Get("TxElementGameStartPanel_t1");
            t2.text = string.Format(WithdrawalLocalization.Get("TxElementGameStartPanel_t2"), WithdrawalLocalization.GetEncrypted("Wh"), WithdrawalLocalization.GetEncrypted("CH"));
            string progress = (manager.GetProbByLevel(manager.CurrentLevel) / 100m).ToString("0.##", CultureInfo.InvariantCulture) + "%";
            t3.text = string.Format(WithdrawalLocalization.Get("TxElementGameStartPanel_t3"), progress);
            autoHide = DOTween.Sequence().SetUpdate(true).SetTarget(this).AppendInterval(5f).AppendCallback(Hide);
        }
        void OnContinueClicked() { if (TxElementMananger.Instance) TxElementMananger.Instance.PlayClickSound(); Hide(); }
        void StopTimer() { autoHide?.Kill(false); autoHide = null; }
        public override void Hide() { if (closing) return; closing = true; StopTimer(); base.Hide(); }
        protected override void OnDisable() { closing = true; StopTimer(); base.OnDisable(); }
        protected override void OnDestroy() { StopTimer(); if (connected && btn) btn.onClick.RemoveListener(OnContinueClicked); connected = false; base.OnDestroy(); }
    }
}
