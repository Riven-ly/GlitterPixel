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
        public bool Held {get;private set;}
        public int Balance {get;private set;}
        public float Pulse {get;private set;}
        readonly TextGenerator measure=new TextGenerator();
        RectTransform Root=>(RectTransform)transform;
        public Vector2 CoinScreenCenter=>GlitterUICoordinates.WorldToScreenPoint(Root,Root.TransformPoint(new Vector2(Root.rect.xMin,Root.rect.yMax)+new Vector2(42,-34.5f)*(Root.rect.height/69)));
        public Vector2 CoinCenter=>CoinScreenCenter;
        public void Setup(GlitterCompletionReceipt receipt,int wallet)
        {ResetPresentation();Held=receipt!=null&&!receipt.settled;SetBalance(Held?receipt.BeforeCollection(wallet):wallet);}
        public void WalletChanged(int wallet){if(!Held)SetBalance(wallet);}
        public void Hold(){Held=true;}
        public void Release(int wallet){Held=false;SetBalance(wallet);}
        public void AddArrival(int value){SetBalance(Balance+Math.Max(0,value));PlayPulse();}
        public void PlayPulse(){Pulse=1;}
        public void SetBalance(int value){Balance=Math.Max(0,value);amount.text=GlitterMoneyFormat.Cents(Balance);Layout();}
        public void ResetPresentation(){Held=false;Pulse=0;icon.localScale=amount.transform.localScale=Vector3.one;}
        void Update(){if(Pulse<=0)return;Pulse=Mathf.Max(0,Pulse-Time.unscaledDeltaTime/.18f);Layout();}
        void OnRectTransformDimensionsChange(){if(background&&icon&&amountClip&&amount)Layout();}
        public void Layout()
        {
            float u=Root.rect.height/69,w=Mathf.Max(1,Root.rect.width-102*u),wave=Mathf.Sin(Pulse*Mathf.PI);
            GlitterUILayout.SetRect(background,new Rect(39*u,0,Root.rect.width-39*u,Root.rect.height));
            icon.pivot=new Vector2(.5f,.5f);GlitterUILayout.SetSize(icon,Vector2.one*81*u);GlitterUILayout.SetPivotPosition(icon,new Vector2(42,34.5f)*u);icon.localScale=Vector3.one*(1+.13f*wave);
            GlitterUILayout.SetRect(amountClip,new Rect(82.5f*u,-3.75f*u,w,Root.rect.height));
            amount.rectTransform.pivot=new Vector2(.5f,.5f);GlitterUILayout.SetSize(amount.rectTransform,amountClip.rect.size);GlitterUILayout.SetPivotPosition(amount.rectTransform,new Vector2(w*.5f,Root.rect.height*.5f));
            int fontSize=Mathf.Max(1,Mathf.RoundToInt(48*u));var settings=amount.GetGenerationSettings(new Vector2(15000,15000));settings.fontSize=fontSize;settings.scaleFactor=1;
            float needed=measure.GetPreferredWidth(amount.text,settings);amount.fontSize=Mathf.Max(1,Mathf.FloorToInt(fontSize*Mathf.Min(1,w/1.055f/Mathf.Max(1,needed))));amount.transform.localScale=Vector3.one*(1+.055f*wave);
        }
    }
}
