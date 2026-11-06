using System;
using System.Globalization;
using DG.Tweening;
using UnityEngine;
using UnityEngine.UI;
using Random = UnityEngine.Random;

namespace GlitterPixel.Withdrawal
{
    [Serializable]
    public class TxInfoData
    {
        public int todayPeople;
        public float mCnt;
        public float avgCnt;
        public string todayStr;
    }

    public sealed class TxElementPanel : GlitterUIPanel
    {
        public Transform root;
        public Button hideBtn;
        public Button selectTypeEnterBtn;
        public Image typeIcon;
        public Text accountText;
        public Transform bobaoTrans;
        public Text bobaoText;
        public Text goldCnt;
        public Text onlyLeftText;
        public Slider slider;
        public Text progressText;
        public Text ex;
        public Button btn;
        public Text btnStr;
        public CanvasGroup canvasGroup;
        public Text str1, cnt1, str2, cnt2, str3, cnt3;

        TxElementMananger manager;
        Sequence broadcast;
        bool connected, presented, closing, isOk;
        string bobaoStr, wh, unit, ppStr;

        void Awake() => ConnectButtons();
        void ConnectButtons()
        {
            if (connected) return;
            btn.onClick.AddListener(OnActionClicked); hideBtn.onClick.AddListener(OnCloseClicked);
            selectTypeEnterBtn.onClick.AddListener(OnSelectTypeClicked); connected = true;
        }
        void BindManager()
        {
            var current = TxElementMananger.Instance;
            if (manager == current) return;
            if (manager) manager.Changed -= RefreshValues;
            manager = current;
            if (manager) manager.Changed += RefreshValues;
        }
        void UnbindManager() { if (manager) manager.Changed -= RefreshValues; manager = null; }
        protected override void OnEnable() { base.OnEnable(); BindManager(); }
        public override void Refresh(object data = null)
        {
            ConnectButtons(); BindManager();
            if (!manager) throw new InvalidOperationException("Withdrawal requires its configured manager.");
            presented = true; closing = false;
            ppStr = WithdrawalLocalization.GetEncrypted("pp");
            bobaoStr = WithdrawalLocalization.Get("TxPanel_BoBao");
            wh = WithdrawalLocalization.GetEncrypted("wh");
            unit = WithdrawalLocalization.GetEncrypted("Special_Diamond__unit");
            RefreshValues(); PlayBoBao();
        }
        void RefreshValues()
        {
            if (!presented || !isActiveAndEnabled || !manager) return;
            UpdateAccountTypeIcon();
            goldCnt.text = WithdrawalLocalization.FormatCents(manager.WalletCents);
            int progress = Mathf.Clamp(manager.GetJIndu(), 0, 10000);
            string left = ((10000 - progress) / 100m).ToString("0.##", CultureInfo.InvariantCulture) + "%";
            onlyLeftText.text = string.Format(WithdrawalLocalization.Get("TxPanel_onlyleft"), left);
            slider.value = progress / 10000f;
            progressText.text = (progress / 100m).ToString("0.##", CultureInfo.InvariantCulture) + "%";
            ex.text = string.Format(WithdrawalLocalization.Get("TxPanel_ex"), wh);
            isOk = progress >= 10000;
            btnStr.text = isOk ? WithdrawalLocalization.GetEncrypted("WD") : WithdrawalLocalization.Get("PLAY");
            btn.interactable = !closing; canvasGroup.alpha = 1f;
            var daily = GetTxData();
            str1.text = WithdrawalLocalization.Get("TxPanel_1Str");
            str2.text = string.Format(WithdrawalLocalization.Get("TxPanel_2Str"), WithdrawalLocalization.GetEncrypted("Wh"));
            str3.text = WithdrawalLocalization.Get("TxPanel_3Str");
            cnt1.text = daily.todayPeople.ToString(CultureInfo.InvariantCulture);
            cnt2.text = unit + daily.mCnt.ToString("N2", CultureInfo.InvariantCulture);
            cnt3.text = daily.avgCnt.ToString(CultureInfo.InvariantCulture);
        }
        void OnActionClicked()
        {
            if (closing || !manager) return;
            manager.PlayClickSound();
            if (isOk) UIManager.Instance.OpenUI<TxElementFinalStepPanel>();
            else { AddCallback(manager.RequestPlay); Hide(); }
        }
        void OnCloseClicked()
        {
            if (closing) return;
            if (manager) manager.PlayClickSound();
            if (AdManager.Instance) AdManager.Instance.OnClickInterstitialAd(nameof(TxElementPanel));
            Hide();
        }
        void OnSelectTypeClicked()
        {
            if (closing) return;
            if (manager) manager.PlayClickSound();
            UIManager.Instance.OpenUI<TxElementTypeSelectPanel>();
        }
        public TxInfoData GetTxData() => manager.GetDailyData();
        void PlayBoBao()
        {
            StopBoBao();
            // Preserve the source's local showcase announcement; it performs no payment operation.
            int cents = Random.Range(1000, 10000);
            bobaoText.text = string.Format(bobaoStr, GenerateText(), WithdrawalLocalization.FormatCents(cents), wh);
            var position = bobaoTrans.localPosition; position.x = 475f; bobaoTrans.localPosition = position;
            broadcast = DOTween.Sequence().SetUpdate(true).SetTarget(bobaoTrans)
                .Append(bobaoTrans.DOLocalMoveX(-2000f, 10f).SetEase(Ease.Linear)).AppendInterval(3f)
                .AppendCallback(ContinueBoBao);
        }
        void ContinueBoBao() { if (presented && !closing && isActiveAndEnabled) PlayBoBao(); }
        void StopBoBao() { broadcast?.Kill(false); broadcast = null; if (bobaoTrans) bobaoTrans.DOKill(); }
        public void UpdateAccountTypeIcon()
        {
            var current = manager ? manager : TxElementMananger.Instance;
            if (!current || current.info == null || current.info.accountInfo == null) return;
            int index = (int)current.info.accountInfo.type;
            if (index >= 0 && index < current.accountTypeSprites.Count)
            { typeIcon.sprite = current.accountTypeSprites[index]; typeIcon.SetNativeSize(); }
            accountText.text = string.IsNullOrEmpty(current.info.accountInfo.email)
                ? WithdrawalLocalization.Get("selectType_explain") : current.info.accountInfo.email;
        }
        public string GenerateText()
        {
            return ((char)Random.Range(65, 91)).ToString() + (char)Random.Range(97, 123) + "*****" +
                (char)Random.Range(97, 123) + (char)Random.Range(97, 123) + "@" + ppStr + ".com";
        }
        public override void Hide() { if (closing) return; closing = true; StopBoBao(); base.Hide(); }
        protected override void OnDisable() { presented = false; closing = true; StopBoBao(); UnbindManager(); base.OnDisable(); }
        protected override void OnDestroy()
        {
            StopBoBao(); UnbindManager();
            if (connected)
            {
                if (btn) btn.onClick.RemoveListener(OnActionClicked);
                if (hideBtn) hideBtn.onClick.RemoveListener(OnCloseClicked);
                if (selectTypeEnterBtn) selectTypeEnterBtn.onClick.RemoveListener(OnSelectTypeClicked);
            }
            connected = false; base.OnDestroy();
        }
    }
}
