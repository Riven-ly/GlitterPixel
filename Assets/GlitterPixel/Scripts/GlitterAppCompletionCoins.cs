using System;
using System.Collections;
using UnityEngine;

namespace GlitterPixel
{
    public sealed partial class GlitterApp
    {
        public GlitterCompletionCoinBalance completionCoinBalance;
        public GlitterCompletionCoinFlight completionCoins;
        Coroutine completionCollectionRoutine;
        long lastCoinArrivalMs=-1000,lastCoinVibrationMs=-1000;
        public bool CompletionForeground=>applicationFocused&&!applicationPaused;
#if UNITY_EDITOR
        public event Action<int,bool> CompletionCoinArrived;
        public int CompletionCoinHapticRequests {get;private set;}
#endif
        void OnCompletionCoinArrived(int amount)
        {
            completionCoinBalance.AddArrival(amount);long now=(long)Math.Floor(Time.realtimeSinceStartupAsDouble*1000);bool audio=Player.sound&&now-lastCoinArrivalMs>=90;
            if(audio){lastCoinArrivalMs=now;PlaySound("assets/audio/sfx/palette_tick3",.63f);}
#if UNITY_EDITOR
            CompletionCoinArrived?.Invoke(amount,audio);
#endif
        }
        public void VibrateCompletionCoinArrival()
        {
            if(!Player.vibration)return;long now=(long)Math.Floor(Time.realtimeSinceStartupAsDouble*1000);if(now-lastCoinVibrationMs<60)return;lastCoinVibrationMs=now;
#if UNITY_EDITOR
            CompletionCoinHapticRequests++;
#elif UNITY_ANDROID
            using(var unity=new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
            using(var activity=unity.GetStatic<AndroidJavaObject>("currentActivity"))
            using(var vibrator=activity.Call<AndroidJavaObject>("getSystemService","vibrator"))
            using(var version=new AndroidJavaClass("android.os.Build$VERSION"))
            {
                if(version.GetStatic<int>("SDK_INT")>=26)
                {using(var effectClass=new AndroidJavaClass("android.os.VibrationEffect"))using(var effect=effectClass.CallStatic<AndroidJavaObject>("createOneShot",12L,Mathf.RoundToInt(.16f*255)))vibrator.Call("vibrate",effect);}
                else vibrator.Call("vibrate",12L);
            }
#endif
        }
        void BeginCompletionCollection(int amount)=>completionCollectionRoutine=StartCoroutine(CollectCoins(amount));
        IEnumerator CollectCoins(int amount)
        {
            var receipt=levelSave.CompletionReceipt;receipt.settled=true;levelSave.coinsCollected=true;Player.Save();collecting=true;completionView.BeginCoinCollection(amount);completionCoins.Play(amount);
            while(completionCoins.Running)yield return null;completionCoinBalance.Release(Player.coins);yield return new WaitForSecondsRealtime(.18f);collecting=false;completionCollectionRoutine=null;ContinueAfterCompletion();
        }
        public void CancelCompletionCollection()
        {if(completionCollectionRoutine!=null){StopCoroutine(completionCollectionRoutine);completionCollectionRoutine=null;}collecting=false;completionCoins.Stop();completionCoinBalance.ResetPresentation();}
    }
}
