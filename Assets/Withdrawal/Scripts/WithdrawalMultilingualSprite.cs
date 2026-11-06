using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace GlitterPixel.Withdrawal
{
    [Serializable] public sealed class WithdrawalMultilingualSpriteInfo
    {
        public WithdrawalLanguage Key;
        public Sprite Value;
    }
    [RequireComponent(typeof(Image))]
    public sealed class WithdrawalMultilingualSprite : MonoBehaviour
    {
        public List<WithdrawalMultilingualSpriteInfo> spriteList;
        void OnEnable() { WithdrawalLocalization.Changed += UpdateText; UpdateText(); }
        void OnDisable() => WithdrawalLocalization.Changed -= UpdateText;
        public void UpdateText()
        {
            var image = GetComponent<Image>(); if (!image || spriteList == null) return;
            foreach (var entry in spriteList)
                if (entry != null && entry.Key == WithdrawalLocalization.Language && entry.Value)
                { image.sprite = entry.Value; image.SetNativeSize(); break; }
        }
    }
}
