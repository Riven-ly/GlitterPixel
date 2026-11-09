using AdjustSdk;
using SolarEngine;
using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class ApplovinMaxRewardOperator : MonoBehaviour
{
    private string _androidRewardedAdUnitId = "374036cdc44726bf";
    //private string _androidRewardedAdUnitId = "7853d0583015ae97"; // 安卓测试ID
    private string _iosRewardedAdUnitId = "";     // iOS测试ID
    int retryAttempt;
    //-------------------------------
    protected string RewardedAdUnitId = "";
    Action RewardReceivedCallback;
    Action RewardDisplayErrorCallback;
    bool isShowing;

    public virtual void Init()
    {
        InitializeRewardedAds();
    }
    public void InitializeRewardedAds()
    {
        RewardedAdUnitId = Application.platform == RuntimePlatform.IPhonePlayer ? _iosRewardedAdUnitId : _androidRewardedAdUnitId;

        // Attach callback
        MaxSdkCallbacks.Rewarded.OnAdLoadedEvent += OnRewardedAdLoadedEvent;
        MaxSdkCallbacks.Rewarded.OnAdLoadFailedEvent += OnRewardedAdLoadFailedEvent;
        MaxSdkCallbacks.Rewarded.OnAdDisplayedEvent += OnRewardedAdDisplayedEvent;
        MaxSdkCallbacks.Rewarded.OnAdClickedEvent += OnRewardedAdClickedEvent;
        MaxSdkCallbacks.Rewarded.OnAdRevenuePaidEvent += OnRewardedAdRevenuePaidEvent;
        MaxSdkCallbacks.Rewarded.OnAdHiddenEvent += OnRewardedAdHiddenEvent;
        MaxSdkCallbacks.Rewarded.OnAdDisplayFailedEvent += OnRewardedAdFailedToDisplayEvent;
        MaxSdkCallbacks.Rewarded.OnAdReceivedRewardEvent += OnRewardedAdReceivedRewardEvent;

        // Load the first rewarded ad
        LoadRewardedAd();
    }

    protected void LoadRewardedAd()
    {
        Debug.Log("激励视频加载 :" + RewardedAdUnitId);

        MaxSdk.LoadRewardedAd(RewardedAdUnitId);
    }

    // 展示激励视频（调用此方法触发广告展示）
    public void ShowRewardedAd(Action onReward, Action onDisplayError)
    {
        if (isShowing)
        {
            onDisplayError?.Invoke();
            return;
        }
        if (MaxSdk.IsRewardedAdReady(RewardedAdUnitId))
        {
            RewardReceivedCallback = onReward;
            RewardDisplayErrorCallback = onDisplayError;
            isShowing = true;
            MaxSdk.ShowRewardedAd(RewardedAdUnitId);

        }
        else
        {
            Debug.Log("激励视频未加载完成，无法展示");
            onDisplayError?.Invoke();
            //string str = LanguageManager.Instance.GetText("AdsNotReady");
            //UIManager.Instance.OpenUI<GeneralTipsPanel>(str);
            LoadRewardedAd(); // 重新加载
        }
    }
    private void ExecutionRewardDisplayErrorCallback()
    {
        var callback = RewardDisplayErrorCallback;
        RewardReceivedCallback = null;
        RewardDisplayErrorCallback = null;
        callback?.Invoke();
    }
    private void ExecutionRewardReceivedCallback()
    {
        var callback = RewardReceivedCallback;
        RewardReceivedCallback = null;
        RewardDisplayErrorCallback = null;
        callback?.Invoke();
    }
    private void OnRewardedAdLoadedEvent(string adUnitId, MaxSdk.AdInfo adInfo)
    {
        // Rewarded ad is ready for you to show. MaxSdk.IsRewardedAdReady(adUnitId) now returns 'true'.
        // Reset retry attempt
        retryAttempt = 0;
        Debug.Log("OnRewardedAdLoadedEvent");
    }

    private void OnRewardedAdLoadFailedEvent(string adUnitId, MaxSdk.ErrorInfo errorInfo)
    {
        // Rewarded ad failed to load
        // AppLovin recommends that you retry with exponentially higher delays, up to a maximum delay (in this case 64 seconds).
        retryAttempt++;
        double retryDelay = Math.Pow(2, Math.Min(6, retryAttempt));

        Debug.Log("OnRewardedAdLoadFailedEvent :" + errorInfo.Message);
        Invoke("LoadRewardedAd", (float)retryDelay);
    }

    private void OnRewardedAdDisplayedEvent(string adUnitId, MaxSdk.AdInfo adInfo) 
    {
        Debug.Log("OnRewardedAdDisplayedEvent");
        OtherSdkManager.Instance.SendPixalateRequest(adUnitId);
    }

    private void OnRewardedAdFailedToDisplayEvent(string adUnitId, MaxSdk.ErrorInfo errorInfo, MaxSdk.AdInfo adInfo)
    {
        // Rewarded ad failed to display. AppLovin recommends that you load the next ad.

        Debug.Log("OnRewardedAdFailedToDisplayEvent");
        isShowing = false;
        ExecutionRewardDisplayErrorCallback();
        LoadRewardedAd();
    }

    private void OnRewardedAdClickedEvent(string adUnitId, MaxSdk.AdInfo adInfo) 
    {
        Debug.Log("OnRewardedAdClickedEvent");
        if (!OtherSdkManager.IsInit)
        {
            return;
        }
        AdClickAttributes AdClickAttributes = new AdClickAttributes();
        AdClickAttributes.ad_platform = adInfo.NetworkName;
        AdClickAttributes.mediation_platform = "max";
        AdClickAttributes.ad_id = adInfo.AdUnitIdentifier;
        AdClickAttributes.ad_type = 1; 
        SolarEngine.Analytics.trackAdClick(AdClickAttributes);
    }

    private void OnRewardedAdHiddenEvent(string adUnitId, MaxSdk.AdInfo adInfo)
    {
        // Rewarded ad is hidden. Pre-load the next ad

        Debug.Log("OnRewardedAdHiddenEvent  ");
        isShowing = false;
        ExecutionRewardDisplayErrorCallback();
        LoadRewardedAd();
    }

    private void OnRewardedAdReceivedRewardEvent(string adUnitId, MaxSdk.Reward reward, MaxSdk.AdInfo adInfo)
    {
        // The rewarded ad displayed and the user should receive the reward.
        Debug.Log("OnRewardedAdReceivedRewardEvent  ");
        ExecutionRewardReceivedCallback();
    }

    private void OnRewardedAdRevenuePaidEvent(string adUnitId, MaxSdk.AdInfo adInfo)
    {
        OnRewardedAdRevenuePaidEvent(adInfo);

    }
    //广告成功展示且产生有效收益
    private void OnRewardedAdRevenuePaidEvent(MaxSdk.AdInfo adInfo)
    {
        // Ad revenue paid. Use this callback to track user revenue.
        //----------------Adjust------------------------------
        var adRevenue = new AdjustAdRevenue("applovin_max_sdk");
        adRevenue.SetRevenue(adInfo.Revenue, "USD");
        adRevenue.AdRevenueNetwork = adInfo.NetworkName;
        adRevenue.AdRevenueUnit = adInfo.AdUnitIdentifier;
        adRevenue.AdRevenuePlacement = adInfo.Placement;
        Adjust.TrackAdRevenue(adRevenue);
        //----------------热力---------------------------
        if (!OtherSdkManager.IsInit)
        {
            return;
        }
        ImpressionAttributes impressionAttributes = new ImpressionAttributes();
        impressionAttributes.ad_platform = adInfo.NetworkName;
        impressionAttributes.ad_id = adInfo.AdUnitIdentifier;
        impressionAttributes.ad_type = 1;
        impressionAttributes.ad_ecpm = adInfo.Revenue * 1000;
        impressionAttributes.currency_type = "USD";
        impressionAttributes.mediation_platform = "max";//填入您所使用的聚合平台
        impressionAttributes.is_rendered = true;
        SolarEngine.Analytics.trackAdImpression(impressionAttributes);
    }
}
