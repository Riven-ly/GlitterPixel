using System;
using System.Collections.Generic;
using DG.Tweening;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace GlitterPixel.Withdrawal
{
    public sealed class TxElementTypeSelectPanel : GlitterUIPanel
    {
        public Text explain;
        public InputField inputField1, inputField2;
        public List<Button> buttons;
        public Transform selectBtnIcon;
        public CanvasGroup errorTrans;
        public Text errorTransStr;
        public Button hideBtn, submitBtn;
        int index;
        bool connected, closing;
        UnityAction[] selectActions;
        Sequence errorSequence;
        void Awake() => ConnectButtons();
        void ConnectButtons()
        {
            if (connected) return;
            hideBtn.onClick.AddListener(OnCloseClicked); submitBtn.onClick.AddListener(SubmitOnClick);
            selectActions = new UnityAction[] { Select0, Select1, Select2, Select3, Select4, Select5, Select6, Select7 };
            for (int i = 0; i < buttons.Count && i < selectActions.Length; i++) if (buttons[i]) buttons[i].onClick.AddListener(selectActions[i]);
            connected = true;
        }
        public override void Refresh(object data = null)
        {
            ConnectButtons(); closing = false; StopError();
            explain.text = WithdrawalLocalization.Get("TxElementTypeSelectPanel_explain");
            string wh = WithdrawalLocalization.GetEncrypted("wh");
            inputField1.placeholder.GetComponent<Text>().text = string.Format(WithdrawalLocalization.Get("TxElementTypeSelectPanel_input1"), wh);
            inputField2.placeholder.GetComponent<Text>().text = string.Format(WithdrawalLocalization.Get("TxElementTypeSelectPanel_input2"), wh);
            inputField1.text = inputField2.text = "";
            for (int i = 0; i < buttons.Count; i++) if (buttons[i]) buttons[i].interactable = i == 0;
            index = 0; UpdateselectBtnIconPos(); errorTrans.alpha = 0;
        }
        void Select0() => SelectType(0);
        void Select1() => SelectType(1);
        void Select2() => SelectType(2);
        void Select3() => SelectType(3);
        void Select4() => SelectType(4);
        void Select5() => SelectType(5);
        void Select6() => SelectType(6);
        void Select7() => SelectType(7);
        void SelectType(int selection)
        {
            if (closing || selection >= buttons.Count || !buttons[selection] || !buttons[selection].interactable) return;
            if (TxElementMananger.Instance) TxElementMananger.Instance.PlayClickSound();
            index = selection; UpdateselectBtnIconPos();
        }
        void UpdateselectBtnIconPos()
        {
            if (index < 0 || index >= buttons.Count || !buttons[index]) return;
            var position = buttons[index].transform.localPosition; position.y += 5f; selectBtnIcon.localPosition = position;
        }
        public void SubmitOnClick()
        {
            if (closing) return;
            var manager = TxElementMananger.Instance;
            if (!manager) throw new InvalidOperationException("Withdrawal requires its configured manager.");
            manager.PlayClickSound();
            string first = inputField1.text.Trim(), second = inputField2.text.Trim();
            if (string.IsNullOrEmpty(first)) ShowError("TxElementTypeSelectPanel_Error2");
            else if (first != second) ShowError("TxElementTypeSelectPanel_Error");
            else if (!manager.TrySetAccount((TxElementAccountType)index, first)) ShowError("TxElementTypeSelectPanel_Error2");
            else Hide();
        }
        void ShowError(string key) { errorTransStr.text = WithdrawalLocalization.Get(key); ErrorAnim(); }
        public void ErrorAnim()
        {
            StopError(); errorTrans.alpha = 1; errorTrans.transform.localScale = Vector3.one;
            errorSequence = DOTween.Sequence().SetUpdate(true).SetTarget(this)
                .Append(errorTrans.transform.DOScale(1.1f, .1f)).Append(errorTrans.transform.DOScale(1f, .1f))
                .AppendInterval(1.1f).Append(errorTrans.DOFade(0, .2f));
        }
        void StopError() { errorSequence?.Kill(false); errorSequence = null; }
        void OnCloseClicked() { if (TxElementMananger.Instance) TxElementMananger.Instance.PlayClickSound(); Hide(); }
        public override void Hide() { if (closing) return; closing = true; StopError(); base.Hide(); }
        protected override void OnDisable() { closing = true; StopError(); base.OnDisable(); }
        protected override void OnDestroy()
        {
            StopError();
            if (connected)
            {
                if (hideBtn) hideBtn.onClick.RemoveListener(OnCloseClicked);
                if (submitBtn) submitBtn.onClick.RemoveListener(SubmitOnClick);
                for (int i = 0; i < buttons.Count && i < selectActions.Length; i++) if (buttons[i]) buttons[i].onClick.RemoveListener(selectActions[i]);
            }
            connected = false; base.OnDestroy();
        }
    }
}
