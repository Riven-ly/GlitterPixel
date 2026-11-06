using System;
using UnityEngine;
using UnityEngine.UI;

public class RewardAdButton : MonoBehaviour
{
    public Button adsBtn;
    public CanvasGroup adsCanvasGroup;
    public Transform adIcon;

    bool rewardClaimed;
    bool pending;
    bool requiresAd = true;
    Action rewardCallback;
    string pageId;
    // 当前请求编号：重新初始化或重试后，旧请求的迟到回调自动失效。
    int requestVersion;
    Button boundButton;

    public void Init(Action onReward, string pageId)
    {
        Init(onReward, pageId, true);
    }

    public void Init(Action onReward, string pageId, bool showIcon)
    {
        Initialize(onReward, pageId, true, showIcon);
    }

    public void InitDirectClaim(Action onReward)
    {
        Initialize(onReward, string.Empty, false, false);
    }

    void Initialize(Action onReward, string pageId, bool requiresAd, bool showIcon)
    {
        requestVersion++;
        pending = false;
        rewardClaimed = false;
        rewardCallback = onReward;
        this.pageId = pageId;
        this.requiresAd = requiresAd;
        if (boundButton) boundButton.onClick.RemoveListener(AdsOnClick);
        boundButton = adsBtn;
        if (boundButton) boundButton.onClick.AddListener(AdsOnClick);
        if (adIcon) adIcon.gameObject.SetActive(requiresAd && showIcon && AdManager.ShowAdIcon);
        SetButtonState(true);
    }

    void AdsOnClick()
    {
        if (pending || rewardClaimed || !adsBtn || !adsBtn.interactable) return;
        // RoyalSmash-only TxGameBridge.PlaySfx(); click audio belongs to the host project's UI binding.
        pending = true;
        int version = ++requestVersion;
        SetButtonState(false);
        if (!requiresAd)
            CompleteRequest(version, true);
        else if (AdManager.Instance)
            AdManager.Instance.ShowRewardedAd(pageId,
                () => CompleteRequest(version, true), () => CompleteRequest(version, false));
        else
        {
            CompleteRequest(version, false);
            // RoyalSmash's GeneralTipsPanel/LanguageManager are not dependencies of this reusable button.
            Debug.Log("[RewardAdButton] The video is not ready, please try again later.", this);
        }
    }

    void CompleteRequest(int version, bool rewarded)
    {
        if (!this || version != requestVersion || !pending) return;
        pending = false;
        rewardClaimed = rewarded;
        SetButtonState(!rewarded);
        if (!rewarded) return;
        var reward = rewardCallback;
        rewardCallback = null;
        reward?.Invoke();
    }

    void SetButtonState(bool enabled)
    {
        if (adsBtn) adsBtn.interactable = enabled;
        if (adsCanvasGroup) adsCanvasGroup.alpha = enabled ? 1f : .5f;
    }

    public void CancelPendingRequest()
    {
        requestVersion++;
        pending = false;
        rewardCallback = null;
        SetButtonState(false);
    }

    void OnDisable()
    {
        if (pending) CancelPendingRequest();
    }

    void OnDestroy()
    {
        rewardCallback = null;
        if (boundButton) boundButton.onClick.RemoveListener(AdsOnClick);
    }
}
