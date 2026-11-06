// using DG.Tweening;
using System;
using UnityEngine;

public class AdManager : MonoBehaviour
{
    public static AdManager Instance;

    public static bool ShowAdIcon = true;
    //-----------------------------------------------------------
    public static bool inter_enable = true;
    // True skips the shared interstitial cooldown.
    public static bool mau_inter = false;
    public static float ad_mau_inter_time = 45;
    public static float insertTime = 60;
    public static float startInsertTime = 120;

    public float insertTimer { get; private set; }
    public float insertClickCoolingTime { get; private set; }

    private bool isInit;
    private int interstitialTriggerCount = 0;

    //-------------------------------
    // SDK integration is not included in this project. Keep the original wiring for reconnecting it.
    /*
    public ApplovinMaxRewardOperator applovinMaxRewardOperator;
    public ApplovinMaxInterstitialOperator applovinMaxInterstitialOperator;
    private string SDK_key = "Ln2RV6HJ04ROhFwDvZSZN6m8R3eE0WqG176WFgLJtvswHiS5Ef612kvC7naAKssQp3Ltx8t_Zw1Twoy_PsKgxw";

    */

    private void Awake()
    {
        Instance = this;
        Init();
    }

    public void Init()
    {
        if (isInit) return;

        ResetInterstitialTimer(startInsertTime);
        insertClickCoolingTime = 0f;
        isInit = true;

        /*
        MaxSdkCallbacks.OnSdkInitializedEvent += (MaxSdk.SdkConfiguration sdkConfiguration) =>
        {
            Debug.Log("Max SDK succes");
            applovinMaxRewardOperator.Init();
            applovinMaxInterstitialOperator.Init();
        };

        MaxSdk.SetSdkKey(SDK_key);
        MaxSdk.InitializeSdk();
        */
    }

    private void Update()
    {
        if (!CanProcessInterstitial()) return;

        insertTimer = Mathf.Max(0f, insertTimer - Time.deltaTime);
        insertClickCoolingTime = Mathf.Max(0f, insertClickCoolingTime - Time.deltaTime);

        if (insertTimer <= 0f && insertClickCoolingTime <= 0f)
        {
            ResetInterstitialTimer(insertTime);
            //OnClickInterstitialAd("auto_interstitial_show", false);
        }
    }

    private bool CanProcessInterstitial()
    {
        return isInit && inter_enable; // && !GameLoadingPanel.isOpenStatic;
    }

    public void ResetInterstitialTimer(float delay)
    {
        insertTimer = Mathf.Max(0f, delay);
    }

    public void ResetInterstitialAfterEvaluation()
    {
        insertClickCoolingTime = 0f;
        ResetInterstitialTimer(insertTime);
    }

    public void ShowRewardedAd(string _page_id, Action _rewardCallback, Action _displayErrorCallback)
    {
        /*
        if (!applovinMaxRewardOperator)
        {
            _displayErrorCallback?.Invoke();
            return;
        }
        applovinMaxRewardOperator.ShowRewardedAd(() =>
        {
            _rewardCallback?.Invoke();
        }, _displayErrorCallback);
        return;
        */
        // The current no-SDK placeholder succeeds; replace it with the SDK reward callback when integrating.
        _rewardCallback?.Invoke();
    }
    /// <summary>
    /// 激励广告(有)
    /// </summary>
//    public void ShowRewardedAd(string _page_id, Action _rewardCallback, Action _displayErrorCallback)
//    {
//        if (ShootSdk.Instance == null)
//        {
//            Debug.LogWarning("[AdManager] ShootSdk is not initialized; add ShootSdk to the startup scene.");
//            _displayErrorCallback?.Invoke();
//            return;
//        }

//#if UNITY_ANDROID && !UNITY_EDITOR
//        ShootSdk.Instance.PlayRewardAds(() =>
//        {
//            insertClickCoolingTime = Mathf.Max(0f, ad_mau_inter_time);
//            ResetInterstitialTimer(insertTime);
//            _rewardCallback?.Invoke();
//        }, _page_id, _displayErrorCallback);
//#else
//        Debug.Log("[AdManager] Rewarded ads are available in Android players only.");
//        _displayErrorCallback?.Invoke();
//#endif

//    }

    /// <summary>
    /// 插屏广告
    /// </summary>
    public void OnClickInterstitialAd(string _page_id, bool isClick = true)
    {
        // RoyalSmash-specific gates and SDK request are retained below until integration.
       
        if (!CanProcessInterstitial())
        {
            Debug.Log($"[AdManager] 插屏跳过：基础条件未满足，page_id={_page_id}, isClick={isClick}, initialized={isInit}, inter_enable={inter_enable}");
            return;
        }

        if (!EvaluationGamePanel.HasBeenShown)
        {
            Debug.Log($"[AdManager] 插屏跳过：没出现评分弹窗");
            return;
        }

        int requiredCount = 4;
        interstitialTriggerCount = Mathf.Min(interstitialTriggerCount + 1, requiredCount);
        if (interstitialTriggerCount < requiredCount)
        {
            Debug.Log($"[AdManager] 插屏跳过：次数未达标， count={interstitialTriggerCount}/{requiredCount}");
            return;
        }

        // Both request types obey cooldown unless mau_inter is enabled.
        if (!mau_inter && insertClickCoolingTime > 0f)
        {
            Debug.Log($"[AdManager] 插屏跳过：冷却中， count={interstitialTriggerCount}/{requiredCount}, remaining={insertClickCoolingTime:0.0}s，保留累计次数");
            return;
        }
        //if (ShootSdk.Instance == null || Platform.Instance == null)
        //{
        //    Debug.LogWarning("[AdManager] ShootSdk is not initialized; interstitial request skipped.");
        //    return;
        //}

        interstitialTriggerCount = 0;
        insertClickCoolingTime = Mathf.Max(0f, ad_mau_inter_time);
        Debug.Log($"[AdManager] 插屏请求通过，count={requiredCount}/{requiredCount} -> 0, cooldown={insertClickCoolingTime:0.0}s");

        //applovinMaxInterstitialOperator.OnClickInterstitialAd(isClick);
        //ShootSdk.Instance.PlayInterstitialAds(null);
    }

}
