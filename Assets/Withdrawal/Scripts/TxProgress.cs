using System.Globalization;
using UnityEngine;
using UnityEngine.UI;

namespace GlitterPixel.Withdrawal
{
    public sealed class TxProgress : MonoBehaviour
    {
        public Button btn;
        public Text btnText, tipsText, progressText;
        public Slider Slider;
        TxElementMananger manager;
        bool connected;
        void OnEnable()
        {
            if (!connected && btn) { btn.onClick.AddListener(OpenMain); connected = true; }
            TxElementMananger.Available += Bind; WithdrawalLocalization.Changed += RefreshProgressUI;
            Bind(TxElementMananger.Instance);
        }
        public void Bind(TxElementMananger value)
        {
            if (manager) manager.Changed -= RefreshProgressUI;
            manager = value; if (manager) manager.Changed += RefreshProgressUI;
            RefreshProgressUI();
        }
        public void RefreshProgressUI()
        {
            if (btnText) btnText.text = WithdrawalLocalization.GetEncrypted(WithdrawalLocalization.IsPortuguese ? "CHT" : "WD");
            if (tipsText) tipsText.text = string.Format(WithdrawalLocalization.Get("TxProgress_Tips"), WithdrawalLocalization.GetEncrypted("wd"));
            int progress = manager && manager.IsInitialized ? manager.GetJIndu() : 0;
            if (Slider) Slider.value = progress / 10000f;
            if (progressText) progressText.text = (progress / 100m).ToString("0.##", CultureInfo.InvariantCulture) + "%";
        }
        void OpenMain() { if (manager) { manager.PlayClickSound(); manager.OpenMain(); } }
        void OnDisable()
        {
            if (connected && btn) btn.onClick.RemoveListener(OpenMain); connected = false;
            TxElementMananger.Available -= Bind; WithdrawalLocalization.Changed -= RefreshProgressUI;
            if (manager) manager.Changed -= RefreshProgressUI; manager = null;
        }
    }
}
