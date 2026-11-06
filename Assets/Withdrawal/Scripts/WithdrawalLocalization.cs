using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using UnityEngine;

namespace GlitterPixel.Withdrawal
{
    public enum WithdrawalLanguage { English, Portuguese, Indonesian }
    public static class WithdrawalLocalization
    {
        public static event Action Changed;
        static WithdrawalLanguage language = Application.systemLanguage == SystemLanguage.Portuguese ? WithdrawalLanguage.Portuguese : Application.systemLanguage == SystemLanguage.Indonesian ? WithdrawalLanguage.Indonesian : WithdrawalLanguage.English;
        public static WithdrawalLanguage Language => language;
        public static bool IsPortuguese => language == WithdrawalLanguage.Portuguese;
        public static void SetLanguage(WithdrawalLanguage value)
        {
            if (language == value) return; language = value; Changed?.Invoke();
        }
        static Dictionary<string, string> Current => language == WithdrawalLanguage.Portuguese ? WithdrawalPortugueseLanguageConfig.currentTexts : language == WithdrawalLanguage.Indonesian ? WithdrawalIndonesianLanguageConfig.currentTexts : WithdrawalEnglishLanguageConfig.currentTexts;
        public static string Get(string key)
        {
            if (key == null) return "";
            if (Current.TryGetValue(key, out var value) || WithdrawalEnglishLanguageConfig.currentTexts.TryGetValue(key, out value)) return value;
            Debug.LogError("Withdrawal localization key not found: " + key); return "";
        }
        public static string GetEncrypted(string key)
        {
            string value = Get(key); return string.IsNullOrEmpty(value) ? "" : Encoding.UTF8.GetString(Convert.FromBase64String(value));
        }
        public static string FormatCents(long cents) => GetEncrypted("Special_Diamond__unit") + (Math.Max(0, cents) / 100m).ToString("F2", CultureInfo.InvariantCulture);
    }
}
