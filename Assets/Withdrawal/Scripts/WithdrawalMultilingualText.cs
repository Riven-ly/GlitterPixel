using UnityEngine;
using UnityEngine.UI;

namespace GlitterPixel.Withdrawal
{
    [RequireComponent(typeof(Text))]
    public sealed class WithdrawalMultilingualText : MonoBehaviour
    {
        public string key;
        void OnEnable() { WithdrawalLocalization.Changed += UpdateText; UpdateText(); }
        void OnDisable() => WithdrawalLocalization.Changed -= UpdateText;
        public void UpdateText()
        {
            var label = GetComponent<Text>(); if (label && !string.IsNullOrEmpty(key)) label.text = WithdrawalLocalization.Get(key);
        }
    }
}
