using DG.Tweening;
using System;
using System.Globalization;
using UnityEngine;
using UnityEngine.UI;

public sealed class GameWinPanelData
{
    public int AdRewardAmount = 600;
    public int CollectRewardAmount = 60;
    public Sprite RewardIcon;
    public bool ShowCollect = true;
    public bool UseRewardedAd = true;
    public bool ShowAdIcon = true;
    public string AdCaptionKey = "CLAIM";
    public string CollectCaptionKey = "ONLY";
    public Action<GameWinClaim> OnClaim;
}

public readonly struct GameWinClaim
{
    public readonly int Amount;
    public readonly bool Rewarded;
    public GameWinClaim(int amount, bool rewarded) { Amount = amount; Rewarded = rewarded; }
}

/// <summary>Independent imported win presentation. Its owner handles reward requests and navigation.</summary>
public sealed class GameWinPanel : GlitterPixel.GlitterUIPanel
{
    public Transform root;
    public Transform itemRoot;
    public RewardAdButton rewardAdButton;
    public Button collectBtn;
    public Text ad_text;
    public Text c_text;

    public Image rewardIcon;
    public Text rewardAmountText;

    [Header("Show Animation")]
    public RectTransform titleRoot;
    public Transform caidaiRoot;
    [Min(0.01f)] public float scaleDuration = 0.35f;
    [Min(0f)] public float stepInterval = 0.25f;
    public Ease scaleEase = Ease.OutBack;
    [Min(1f)] public float adBtnBreathScale = 1.1f;
    [Min(0.01f)] public float adBtnBreathDuration = 0.5f;

    public event Action<GameWinClaim> ClaimRequested;
    public event Action<string, float> SoundRequested;
    public event Action Closed;
    public Vector2 CoinSourceScreenCenter
    {
        get
        {
            var source = rewardIcon.rectTransform;
            return GlitterPixel.GlitterUICoordinates.WorldToScreenPoint(source, source.TransformPoint(source.rect.center));
        }
    }
    GameWinPanelData snapshot;
    Sequence showSequence;
    Tween adBtnBreathTween;
    Vector3 titleScale, itemScale, adBtnScale, collectScale;
    bool showScalesCached, collectConnected, rewardSoundConnected, claimed, closing;
    int adReward, collectReward;

    void Awake() { ConnectButtons(); CacheShowScales(); }
    void ConnectButtons()
    {
        if (!collectConnected && collectBtn)
        {
            collectBtn.onClick.AddListener(CollectClick); collectConnected = true;
        }
        if (!rewardSoundConnected && rewardAdButton && rewardAdButton.adsBtn)
        {
            rewardAdButton.adsBtn.onClick.AddListener(PlayClickSound); rewardSoundConnected = true;
        }
    }

    public override void Refresh(object data = null)
    {
        if (data != null && !(data is GameWinPanelData)) throw new ArgumentException("GameWinPanel requires GameWinPanelData.", nameof(data));
        ConnectButtons(); CacheShowScales(); ResetShowContent();
        snapshot = data as GameWinPanelData ?? new GameWinPanelData();
        claimed = closing = false;
        adReward = Math.Max(0, snapshot.AdRewardAmount); collectReward = Math.Max(0, snapshot.CollectRewardAmount);
        if (rewardIcon && snapshot.RewardIcon) rewardIcon.sprite = snapshot.RewardIcon;
        string currencyUnit = LanguageManager.Instance.GetText_Encrypt("Special_Diamond__unit");
        if (rewardAmountText) rewardAmountText.text = currencyUnit + (adReward / 100m).ToString("F2", CultureInfo.InvariantCulture);
        if (ad_text) ad_text.text = LanguageManager.Instance.GetText(snapshot.AdCaptionKey);
        if (c_text) c_text.text = LanguageManager.Instance.GetText(snapshot.CollectCaptionKey) + " " + currencyUnit + (collectReward / 100m).ToString("F2", CultureInfo.InvariantCulture);
        if (collectBtn) collectBtn.interactable = snapshot.ShowCollect;
        if (rewardAdButton)
        {
            if (snapshot.UseRewardedAd) rewardAdButton.Init(AdsCallback, nameof(GameWinPanel), snapshot.ShowAdIcon);
            else rewardAdButton.InitDirectClaim(CollectPrimary);
        }
        PlayShowAnimation();
    }

    // Keep the original title -> reward -> ad button -> collect entrance and confetti restart.
    void PlayShowAnimation()
    {
        CacheShowScales(); showSequence?.Kill(false);
        HideShowTarget(titleRoot, titleScale);
        HideShowTarget(itemRoot as RectTransform, itemScale);
        HideShowTarget(rewardAdButton ? rewardAdButton.transform as RectTransform : null, adBtnScale);
        HideShowTarget(collectBtn ? collectBtn.transform.parent as RectTransform : null, collectScale);
        showSequence = DOTween.Sequence().SetTarget(this);
        if (caidaiRoot)
        {
            caidaiRoot.gameObject.SetActive(false);
            caidaiRoot.gameObject.SetActive(true);
        }
        AppendShow(titleRoot, titleScale);
        AppendShow(itemRoot as RectTransform, itemScale);
        AppendShow(rewardAdButton ? rewardAdButton.transform as RectTransform : null, adBtnScale);
        if (snapshot.ShowCollect && collectBtn) AppendShow(collectBtn.transform.parent as RectTransform, collectScale);
        showSequence.OnComplete(() => { showSequence = null; StartAdButtonBreath(); });
    }
    void StartAdButtonBreath()
    {
        StopAdButtonBreath(); if (!rewardAdButton || claimed || closing) return;
        var target = rewardAdButton.transform; target.localScale = adBtnScale;
        adBtnBreathTween = target.DOScale(adBtnScale * adBtnBreathScale, adBtnBreathDuration)
            .SetEase(Ease.InOutSine).SetLoops(-1, LoopType.Yoyo).SetTarget(this);
    }
    void StopAdButtonBreath()
    {
        adBtnBreathTween?.Kill(false); adBtnBreathTween = null;
        if (rewardAdButton) rewardAdButton.transform.localScale = adBtnScale;
    }
    void HideShowTarget(RectTransform target, Vector3 targetScale)
    {
        if (!target) return;
        target.localScale = targetScale; target.gameObject.SetActive(false);
    }
    void AppendShow(RectTransform target, Vector3 targetScale)
    {
        if (!target) return;
        showSequence.AppendCallback(() => { target.gameObject.SetActive(true); target.localScale = Vector3.zero; });
        showSequence.Append(target.DOScale(targetScale, scaleDuration).SetEase(scaleEase));
        if (stepInterval > 0f) showSequence.AppendInterval(stepInterval);
    }
    void CacheShowScales()
    {
        if (showScalesCached) return;
        showScalesCached = true;
        if (titleRoot) titleScale = titleRoot.localScale;
        if (itemRoot is RectTransform itemRect) itemScale = itemRect.localScale;
        if (rewardAdButton) adBtnScale = rewardAdButton.transform.localScale;
        if (collectBtn && collectBtn.transform.parent) collectScale = collectBtn.transform.parent.localScale;
    }
    void ResetShowContent()
    {
        showSequence?.Kill(false); showSequence = null; StopAdButtonBreath();
        HideShowTarget(titleRoot, titleScale);
        HideShowTarget(itemRoot as RectTransform, itemScale);
        HideShowTarget(rewardAdButton ? rewardAdButton.transform as RectTransform : null, adBtnScale);
        HideShowTarget(collectBtn ? collectBtn.transform.parent as RectTransform : null, collectScale);
        if (caidaiRoot) caidaiRoot.gameObject.SetActive(false);
    }
    void AdsCallback() => RequestClaim(true);
    void CollectPrimary() => RequestClaim(false);
    void CollectClick()
    {
        if (snapshot == null || !snapshot.ShowCollect) return;
        PlayClickSound(); RequestClaim(false);
    }
    void PlayClickSound()
    {
        if (snapshot == null || claimed || closing || !isOpen || !isActiveAndEnabled) return;
        SoundRequested?.Invoke("assets/audio/sfx/ui_tap", .7f);
    }
    void RequestClaim(bool rewarded)
    {
        if (snapshot == null || claimed || closing || !isOpen || !isActiveAndEnabled) return;
        var onClaim = snapshot.OnClaim;
        claimed = true; if (collectBtn) collectBtn.interactable = false;
        if (rewardAdButton) rewardAdButton.CancelPendingRequest();
        StopAdButtonBreath();
        var request = new GameWinClaim(rewarded ? adReward : collectReward, rewarded);
        ClaimRequested?.Invoke(request); onClaim?.Invoke(request);
    }
    public override void Hide()
    {
        closing = true;
        if (rewardAdButton) rewardAdButton.CancelPendingRequest();
        base.Hide();
    }
    protected override void OnDisable()
    {
        closing = true; if (rewardAdButton) rewardAdButton.CancelPendingRequest();
        ResetShowContent(); snapshot = null;
        base.OnDisable();
        Closed?.Invoke();
    }
    protected override void OnDestroy()
    {
        if (collectConnected && collectBtn) collectBtn.onClick.RemoveListener(CollectClick);
        collectConnected = false;
        if (rewardSoundConnected && rewardAdButton && rewardAdButton.adsBtn) rewardAdButton.adsBtn.onClick.RemoveListener(PlayClickSound);
        rewardSoundConnected = false;
        if (rewardAdButton) rewardAdButton.CancelPendingRequest();
        ResetShowContent(); snapshot = null;
        base.OnDestroy();
    }
}
