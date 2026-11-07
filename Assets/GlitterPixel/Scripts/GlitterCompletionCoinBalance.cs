using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

namespace GlitterPixel
{
    [Serializable] public sealed class GlitterCoinFontFit {public string text;public float width;public bool fits;}
    [Serializable] public sealed class GlitterCompletionCoinCatalog {public GlitterRibbonParticleEffect[] effects;public GlitterCoinFontFit[] balanceFits;}
    public static class GlitterCoinBalanceFormat
    {
        static readonly long[] Divisors={1000,1000000,1000000000,1000000000000,1000000000000000,1000000000000000000};
        static readonly string[] Suffixes={"K","M","B","T","Qa","Qi"};
        static HashSet<string> fits;
        public static string Compact(long value)
        {
            value=Math.Max(0,value);if(value<10000)return value.ToString();
            if(fits==null)fits=new HashSet<string>(JsonUtility.FromJson<GlitterCompletionCoinCatalog>(Resources.Load<TextAsset>("Effects/CompletionCoins").text).balanceFits.Where(f=>f.fits).Select(f=>f.text));
            int unit=0;for(int i=0;i<Divisors.Length;i++)if(value>=Divisors[i])unit=i;
            while(unit<Divisors.Length)
            {
                long divisor=Divisors[unit],whole=value/divisor,tenth=value%divisor/(divisor/10);string suffix=Suffixes[unit],exact=whole+suffix,template=whole>=10&&whole<20?"18":new string('8',whole.ToString().Length);
                if(whole<20&&tenth>0&&fits.Contains(template+".8"+suffix))return whole+"."+tenth+suffix;
                if(fits.Contains(template+suffix))return exact;unit++;
            }
            return value/Divisors[Divisors.Length-1]+"Qi";
        }
    }

    public sealed class GlitterCompletionCoinBalance : MonoBehaviour
    {
        public RectTransform background,icon,amountClip;
        public Text amount;
        [SerializeField, Min(1)] int amountFontSize = 48;
        public bool Held {get;private set;}
        public int Balance {get;private set;}
        public float Pulse {get;private set;}
        readonly TextGenerator measure=new TextGenerator();
        public Vector2 CoinScreenCenter => GlitterUICoordinates.WorldToScreenPoint(icon, icon.TransformPoint(icon.rect.center));
        public Vector2 CoinCenter=>CoinScreenCenter;
        public void Setup(GlitterCompletionReceipt receipt,int wallet)
        {ResetPresentation();Held=receipt!=null&&!receipt.settled;SetBalance(Held?receipt.BeforeCollection(wallet):wallet);}
        public void WalletChanged(int wallet){if(!Held)SetBalance(wallet);}
        public void Hold(){Held=true;}
        public void Release(int wallet){Held=false;SetBalance(wallet);}
        public void AddArrival(int value){SetBalance(Balance+Math.Max(0,value));PlayPulse();}
        public void PlayPulse(){Pulse=1;}
        public void SetBalance(int value){Balance=Math.Max(0,value);amount.text=GlitterMoneyFormat.Cents(Balance);FitAmount();}
        public void ResetPresentation(){Held=false;Pulse=0;icon.localScale=amount.transform.localScale=Vector3.one;}
        void Update()
        {
            if (Pulse <= 0) return;
            Pulse = Mathf.Max(0, Pulse - Time.unscaledDeltaTime / .18f);
            float wave = Mathf.Sin(Pulse * Mathf.PI);
            icon.localScale = Vector3.one * (1 + .13f * wave);
            amount.transform.localScale = Vector3.one * (1 + .055f * wave);
        }
        void OnRectTransformDimensionsChange() => FitAmount();
        void FitAmount()
        {
            if (!amount || !amountClip || amountClip.rect.width <= 0) return;
            var settings = amount.GetGenerationSettings(new Vector2(15000, 15000));
            settings.fontSize = amountFontSize;
            settings.scaleFactor = 1;
            float width = measure.GetPreferredWidth(amount.text, settings);
            float fit = Mathf.Min(1, amountClip.rect.width / (1.055f * Mathf.Max(1, width)));
            amount.fontSize = Mathf.Max(1, Mathf.FloorToInt(amountFontSize * fit));
        }
    }
}
