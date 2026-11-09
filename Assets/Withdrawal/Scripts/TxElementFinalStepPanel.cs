using System;
using UnityEngine;
using UnityEngine.UI;

namespace GlitterPixel.Withdrawal
{
    public sealed class TxElementFinalStepPanel : GlitterUIPanel
    {
        public Button hideBtn;
        public Text explain, countText, explain2, goldText;
        public GameObject z1, z1_have, z2, z2_have, z3, z3_have, z4, z4_have, z5, z5_have;
        TxElementMananger manager;
        bool connected, presented, closing;
        void Awake() => ConnectButtons();
        void ConnectButtons() { if (connected) return; hideBtn.onClick.AddListener(OnCloseClicked); connected = true; }
        void BindManager()
        {
            var current = TxElementMananger.Instance; if (manager == current) return;
            if (manager) manager.Changed -= RefreshValues;
            manager = current; if (manager) manager.Changed += RefreshValues;
        }
        void UnbindManager() { if (manager) manager.Changed -= RefreshValues; manager = null; }
        protected override void OnEnable() { base.OnEnable(); BindManager(); }
        public override void Refresh(object data = null)
        {
            ConnectButtons(); BindManager();
            if (!manager) throw new InvalidOperationException("Withdrawal requires its configured manager.");
            presented = true; closing = false;
            explain.text = WithdrawalLocalization.Get("FinalStep_explain");
            explain2.text = string.Format(WithdrawalLocalization.Get("FinalStep_explain2"), WithdrawalLocalization.GetEncrypted("CH"));
            RefreshValues();
            OtherSdkManager.Instance.CustomEvent("withdraw_two_show", "show", "");
        }
        void RefreshValues()
        {
            if (!presented || !isActiveAndEnabled || !manager) return;
            // countText aliases goldText in the imported prefab.
            goldText.text = WithdrawalLocalization.FormatCents(manager.WalletCents);
            var task = manager.info.taskInfo;
            SetTask(z1, z1_have, task.isHave_1); SetTask(z2, z2_have, task.isHave_2); SetTask(z3, z3_have, task.isHave_3);
            SetTask(z4, z4_have, task.isHave_4); SetTask(z5, z5_have, task.isHave_5);
        }
        static void SetTask(GameObject pending, GameObject complete, bool done) { pending.SetActive(!done); complete.SetActive(done); }
        void OnCloseClicked() { if (manager) manager.PlayClickSound(); Hide(); }
        public override void Hide() { if (closing) return; closing = true; base.Hide(); }
        protected override void OnDisable() { presented = false; closing = true; UnbindManager(); base.OnDisable(); }
        protected override void OnDestroy()
        {
            UnbindManager(); if (connected && hideBtn) hideBtn.onClick.RemoveListener(OnCloseClicked);
            connected = false; base.OnDestroy();
        }
    }
}
