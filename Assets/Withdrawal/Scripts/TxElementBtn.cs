using UnityEngine;
using UnityEngine.UI;

namespace GlitterPixel.Withdrawal
{
    public sealed class TxElementBtn : MonoBehaviour
    {
        public Button clickBtn;
        public Text text;
        bool connected;
        void OnEnable()
        {
            if (!connected && clickBtn) { clickBtn.onClick.AddListener(OpenMain); connected = true; }
            WithdrawalLocalization.Changed += RefreshText; RefreshText();
        }
        void RefreshText() { if (text) text.text = WithdrawalLocalization.GetEncrypted("CHT"); }
        void OpenMain()
        {
            var manager = TxElementMananger.Instance;
            if (manager) { manager.PlayClickSound(); manager.OpenMain(); }
        }
        void OnDisable()
        {
            if (connected && clickBtn) clickBtn.onClick.RemoveListener(OpenMain); connected = false;
            WithdrawalLocalization.Changed -= RefreshText;
        }
    }
}
