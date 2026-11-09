using System;
using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace GlitterPixel
{
    public sealed class GlitterLuckyBonusPanelData
    {
        public int FullRewardAmount;
        public int NormalRewardAmount;
        public bool UseRewardedAd;
        public Action<int, bool> OnClaim;
    }

    public sealed class GlitterLuckyBonusPanel : GlitterUIPanel
    {
        const float SingleClaimDownOffset = 50f;

        [SerializeField] RewardAdButton rewardButton;
        [SerializeField] Button collectButton;
        [SerializeField] Text rewardButtonText, amountText;
        [SerializeField] TMP_Text collectText;
        [SerializeField] RectTransform rewardSource;
        [SerializeField] RectTransform[] stars;

        public event Action<string, float> SoundRequested;
        public event Action Closed;
        public Vector2 MoneySourceScreenCenter =>
            GlitterUICoordinates.WorldToScreenPoint(rewardSource, rewardSource.TransformPoint(rewardSource.rect.center));

        GlitterLuckyBonusPanelData snapshot;
        Vector2 rewardButtonPosition;
        Vector3[] starScales;
        bool claiming;

        void Awake()
        {
            rewardButtonPosition = ((RectTransform)rewardButton.transform).anchoredPosition;
            rewardButton.adsBtn.onClick.AddListener(PlayClaimSound);
            collectButton.onClick.AddListener(ClaimNormal);
            starScales = new Vector3[stars.Length];
            for (int i = 0; i < stars.Length; i++)
                starScales[i] = stars[i].localScale;
        }

        public override void Refresh(object data = null)
        {
            if (!(data is GlitterLuckyBonusPanelData request))
                throw new ArgumentException("GlitterLuckyBonusPanel requires reward data.", nameof(data));

            snapshot = request;
            claiming = false;
            var language = LanguageManager.Instance;
            amountText.text = GlitterMoneyFormat.Cents(request.FullRewardAmount);
            rewardButtonText.text = language.GetText(request.UseRewardedAd ? "ClaimAll" : "Claim");
            collectText.text = "<u>" + language.GetText("OnlyClaim") + " " +
                GlitterMoneyFormat.Cents(request.NormalRewardAmount) + "</u>";
            collectButton.gameObject.SetActive(request.UseRewardedAd);
            collectButton.interactable = request.UseRewardedAd;
            ((RectTransform)rewardButton.transform).anchoredPosition = request.UseRewardedAd
                ? rewardButtonPosition
                : rewardButtonPosition + Vector2.down * SingleClaimDownOffset;
            if (request.UseRewardedAd) rewardButton.Init(ClaimFull, nameof(GlitterLuckyBonusPanel));
            else rewardButton.InitDirectClaim(ClaimFull);
            PlayStars();
        }

        bool CanClaim => snapshot != null && isOpen && isActiveAndEnabled && !claiming;

        void ClaimNormal()
        {
            // The ad button is disabled while its request is pending and enabled again on failure.
            if (!CanClaim || !snapshot.UseRewardedAd || !rewardButton.adsBtn.interactable) return;
            PlayClaimSound();
            Claim(snapshot.NormalRewardAmount, normalClaim: true);
        }

        void ClaimFull()
        {
            if (CanClaim) Claim(snapshot.FullRewardAmount, normalClaim: false);
        }

        void Claim(int amount, bool normalClaim)
        {
            claiming = true;
            collectButton.interactable = false;
            rewardButton.CancelPendingRequest();
            snapshot.OnClaim?.Invoke(amount, normalClaim);
        }

        void PlayClaimSound()
        {
            if (CanClaim) SoundRequested?.Invoke("assets/audio/sfx/ui_tap", .7f);
        }

        void PlayStars()
        {
            DOTween.Kill(this);
            for (int i = 0; i < stars.Length; i++)
            {
                var star = stars[i];
                star.localScale = starScales[i] * .25f;
                star.DOScale(starScales[i], .4f + .12f * (i % 3))
                    .SetEase(Ease.InOutSine).SetDelay(.08f * i).SetLoops(-1, LoopType.Yoyo)
                    .SetUpdate(true).SetTarget(this);
            }
        }

        public override void Hide()
        {
            snapshot = null;
            rewardButton.CancelPendingRequest();
            collectButton.interactable = false;
            base.Hide();
        }

        protected override void OnDisable()
        {
            snapshot = null;
            rewardButton.CancelPendingRequest();
            DOTween.Kill(this);
            for (int i = 0; i < stars.Length; i++)
                stars[i].localScale = starScales[i];
            base.OnDisable();
            Closed?.Invoke();
        }

        protected override void OnDestroy()
        {
            if (rewardButton && rewardButton.adsBtn)
                rewardButton.adsBtn.onClick.RemoveListener(PlayClaimSound);
            if (collectButton) collectButton.onClick.RemoveListener(ClaimNormal);
            base.OnDestroy();
        }
    }
}
