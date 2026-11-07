using System;
using DG.Tweening;
using RoyalSmash.Reconstruction;
using UnityEngine;
using UnityEngine.UI;

public sealed class LevelSuccessPanelData
{
    public int LevelNumber;
    public int FullRewardAmount;
    public int NormalRewardAmount;
    public bool ShowNormalClaim;
    public bool UseRewardedAd;
    public bool Pending = true;
    public Action<LevelSuccessClaim> OnClaim;
}

public readonly struct LevelSuccessClaim
{
    public readonly bool FullReward;
    public LevelSuccessClaim(bool fullReward) { FullReward = fullReward; }
}

/// <summary>RoyalSmash's authored success presentation; the UI flow owns settlement and navigation.</summary>
public sealed class LevelSuccessPanel : GlitterPixel.GlitterUIPanel
{
    public RecoveredSuccessPresentation Presentation;
    public RewardAdButton RewardButton;
    public Button CollectButton;
    public Text RewardButtonText, CollectText;
    public Image RewardIcon;
    public Transform CollectRoot;
    public Button ContinueButton;

    public event Action<string, float> SoundRequested;
    public event Action Closed;
    public bool IsClaiming => claiming;
    public bool ShowsNormalClaim => snapshot != null && snapshot.ShowNormalClaim;
    public Text FullRewardText => Presentation && Presentation.OriginalPopup
        ? Presentation.OriginalPopup.m_rewardAmountText as Text : null;
    public Vector2 MoneySourceScreenCenter
    {
        get
        {
            var source = RewardIcon.rectTransform;
            return GlitterPixel.GlitterUICoordinates.WorldToScreenPoint(source, source.TransformPoint(source.rect.center));
        }
    }

    LevelSuccessPanelData snapshot;
    Action continueRetry;
    Sequence showSequence;
    Tween breath;
    Vector3 rewardScale = Vector3.one, collectScale = Vector3.one;
    bool scalesCached, connected, claiming, closing;

    void Awake() => ConnectButtons();

    void ConnectButtons()
    {
        if (connected) return;
        if (!Presentation || !RewardButton || !RewardButton.adsBtn || !CollectButton ||
            !RewardButtonText || !CollectText || !CollectRoot || !FullRewardText || !RewardIcon)
            throw new InvalidOperationException("LevelSuccessPanel is missing its authored claim controls.");
        ContinueButton = CollectButton;
        Presentation.SuppressFeedbackSfx = true;
        CollectButton.onClick.AddListener(ClaimNormalReward);
        RewardButton.adsBtn.onClick.AddListener(PlayClickSound);
        connected = true;
    }

    public override void Refresh(object data = null)
    {
        if (!(data is LevelSuccessPanelData request))
            throw new ArgumentException("LevelSuccessPanel requires reward data.", nameof(data));
        ConnectButtons();
        continueRetry = null;
        snapshot = request;
        claiming = closing = false;
        FullRewardText.text = FormatCash(request.FullRewardAmount);
        string captionKey = request.LevelNumber >= 1 && request.LevelNumber <= 2
            ? "Claim" : "ClaimAll";
        RewardButtonText.text = LanguageManager.Instance.GetText(captionKey);
        CollectText.text = LanguageManager.Instance.GetText("OnlyClaim") + " " + FormatCash(request.NormalRewardAmount);
        if (request.UseRewardedAd) RewardButton.Init(ClaimFullReward, nameof(LevelSuccessPanel));
        else RewardButton.InitDirectClaim(ClaimFullReward);
        CollectButton.interactable = request.ShowNormalClaim;
        PlayClaimButtons();
        SoundRequested?.Invoke("assets/audio/sfx/LevelComplete", .7f);
    }

    static string FormatCash(int cents) => GlitterPixel.GlitterMoneyFormat.Cents(cents);

    bool CanClaim() => snapshot != null && isOpen && isActiveAndEnabled && !claiming && !closing &&
        Presentation && !Presentation.InputLocked && !Presentation.ContinueConsumed;

    bool CanContinueRetry() => continueRetry != null && claiming && isOpen && isActiveAndEnabled && !closing;

    public void ShowContinueRetry(Action onContinue)
    {
        if (onContinue == null) throw new ArgumentNullException(nameof(onContinue));
        ConnectButtons();
        continueRetry = onContinue;
        claiming = true;
        StopAnimations();
        CollectButton.interactable = false;
        CollectRoot.gameObject.SetActive(false);
        RewardButton.gameObject.SetActive(true);
        RewardButtonText.text = LanguageManager.Instance.GetText("RETRY");
        RewardButton.InitDirectClaim(ContinueRetry);
    }

    void ContinueRetry()
    {
        if (!CanContinueRetry()) return;
        var onContinue = continueRetry;
        continueRetry = null;
        RewardButton.CancelPendingRequest();
        onContinue.Invoke();
    }

    public void ClaimNormalReward()
    {
        if (!ShowsNormalClaim || !CollectRoot.gameObject.activeInHierarchy || !CanClaim()) return;
        PlayClickSound();
        Claim(false);
    }

    void ClaimFullReward() { if (CanClaim()) Claim(true); }

    void Claim(bool full)
    {
        var onClaim = snapshot.OnClaim;
        Presentation.TryContinue(() =>
        {
            claiming = true;
            CollectButton.interactable = false;
            RewardButton.CancelPendingRequest();
            StopBreath();
            onClaim?.Invoke(new LevelSuccessClaim(full));
        });
    }

    void PlayClickSound()
    {
        if (CanClaim() || CanContinueRetry()) SoundRequested?.Invoke("assets/audio/sfx/ui_tap", .7f);
    }

    void PlayClaimButtons()
    {
        StopAnimations();
        if (!scalesCached)
        {
            rewardScale = RewardButton.transform.localScale;
            collectScale = CollectRoot.localScale;
            scalesCached = true;
        }
        RewardButton.gameObject.SetActive(false);
        CollectRoot.gameObject.SetActive(false);
        showSequence = DOTween.Sequence().SetTarget(this).SetUpdate(true)
            .AppendInterval(1.2f)
            .AppendCallback(() => ShowAtZero(RewardButton.transform))
            .Append(RewardButton.transform.DOScale(rewardScale, .35f).SetEase(Ease.OutBack))
            .AppendInterval(.25f);
        if (ShowsNormalClaim)
            showSequence.AppendCallback(() => ShowAtZero(CollectRoot))
                .Append(CollectRoot.DOScale(collectScale, .35f).SetEase(Ease.OutBack))
                .AppendInterval(.25f);
        showSequence.OnComplete(() =>
        {
            showSequence = null;
            if (!isOpen || claiming || closing) return;
            breath = RewardButton.transform.DOScale(rewardScale * 1.1f, .5f)
                .SetEase(Ease.InOutSine).SetLoops(-1, LoopType.Yoyo).SetTarget(this).SetUpdate(true);
        });
    }

    static void ShowAtZero(Transform target)
    {
        target.gameObject.SetActive(true);
        target.localScale = Vector3.zero;
    }

    void StopBreath()
    {
        breath?.Kill(false);
        breath = null;
        if (scalesCached && RewardButton) RewardButton.transform.localScale = rewardScale;
    }

    void StopAnimations()
    {
        showSequence?.Kill(false);
        showSequence = null;
        StopBreath();
        if (scalesCached && CollectRoot) CollectRoot.localScale = collectScale;
    }

    public override void Hide()
    {
        continueRetry = null;
        closing = true;
        if (RewardButton) RewardButton.CancelPendingRequest();
        base.Hide();
    }

    protected override void OnDisable()
    {
        continueRetry = null;
        closing = true;
        StopAnimations();
        if (RewardButton) RewardButton.CancelPendingRequest();
        snapshot = null;
        base.OnDisable();
        Closed?.Invoke();
    }

    protected override void OnDestroy()
    {
        continueRetry = null;
        StopAnimations();
        if (connected)
        {
            if (CollectButton) CollectButton.onClick.RemoveListener(ClaimNormalReward);
            if (RewardButton && RewardButton.adsBtn) RewardButton.adsBtn.onClick.RemoveListener(PlayClickSound);
        }
        connected = false;
        snapshot = null;
        base.OnDestroy();
    }
}
