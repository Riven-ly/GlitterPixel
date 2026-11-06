using System;
using System.Globalization;

namespace GlitterPixel
{
    public static class GlitterMoneyFormat
    {
        public static string Cents(long amount)
        {
            string unit = LanguageManager.Instance ? LanguageManager.Instance.GetText_Encrypt("Special_Diamond__unit") : null;
            if (string.IsNullOrEmpty(unit)) unit = "$";
            return unit + (Math.Max(0, amount) / 100m).ToString("N2", CultureInfo.InvariantCulture);
        }
    }
}
