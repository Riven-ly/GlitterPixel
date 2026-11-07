using System;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace GlitterPixel
{
    public sealed class GlitterFloatingHintPanel : GlitterUIPanel
    {
        enum RewardAdState { Idle, Pending, Earned }

        [SerializeField] GlitterFloatingHint view;
        public event Action<string,float> ClaimRequested;
        public event Action<string> Expired;
        public event Action<string,float> SoundRequested;
        string offerId;
        Button claimButton;
        Transform adIcon;
        bool useRewardedAd, suspended, applicationPaused;
        int offerVersion;
        RewardAdState rewardAdState;
        Coroutine claimAfterResume;
        void Awake()
        {
            view.ClaimRequested+=OnClaim;view.Expired+=OnExpired;view.ExitFinished+=OnExit;
            claimButton=GetComponent<Button>();claimButton.onClick.AddListener(OnClaimButton);
            adIcon = view.card.Find("adIocn");

            RectTransform rect = GetComponent<RectTransform>();
            float topBlockHeight = Screen.height - Screen.safeArea.yMax;
            rect.offsetMax = new Vector2(0, -topBlockHeight);
        }
        public override void Refresh(object data=null)
        {
            if(!(data is GlitterFloatingPanelData snapshot))throw new ArgumentException("FloatingHint requires an offered reward snapshot.");
            ResetAdRequest();
            suspended = false;
            offerId = snapshot.OfferId;
            useRewardedAd = snapshot.UseRewardedAd;
            if (adIcon) adIcon.gameObject.SetActive(useRewardedAd && AdManager.ShowAdIcon);
            view.Show(snapshot.Amount, snapshot.Duration, snapshot.ScreenAnchor);
        }
        public void UpdateAnchor(Vector2 screen)=>view.UpdateAnchor(screen);
        public void SetSuspended(bool value)
        {
            suspended = value;
            view.SetSuspended(suspended || rewardAdState != RewardAdState.Idle);
            QueueEarnedClaim();
        }

        public void OnClaimButton()
        {
            if (!isOpen || !view.CanClaim || rewardAdState != RewardAdState.Idle) return;
            SoundRequested?.Invoke("assets/audio/sfx/ui_tap", .7f);
            if (!useRewardedAd)
            {
                view.Claim();
                return;
            }

            var ads = AdManager.Instance;
            if (!ads) return;
            int version = ++offerVersion;
            rewardAdState = RewardAdState.Pending;
            view.SetSuspended(true);
            ads.ShowRewardedAd(nameof(GlitterFloatingHintPanel),
                () => OnAdFinished(version, true), () => OnAdFinished(version, false));
        }

        void OnAdFinished(int version, bool earned)
        {
            if (!this || version != offerVersion || rewardAdState != RewardAdState.Pending) return;
            rewardAdState = earned ? RewardAdState.Earned : RewardAdState.Idle;
            SetSuspended(suspended);
        }

        void OnApplicationFocus(bool focused)
        {
            if (focused) QueueEarnedClaim();
        }

        void OnApplicationPause(bool paused)
        {
            applicationPaused = paused;
            if (!paused) QueueEarnedClaim();
        }

        void QueueEarnedClaim()
        {
            if (rewardAdState == RewardAdState.Earned && !suspended && isActiveAndEnabled && claimAfterResume == null)
                claimAfterResume = StartCoroutine(ClaimEarnedReward());
        }

        IEnumerator ClaimEarnedReward()
        {
            // The ad can finish before the game session receives the app resume event.
            yield return null;
            claimAfterResume = null;
            if (applicationPaused || !Application.isFocused || suspended) yield break;
            rewardAdState = RewardAdState.Idle;
            view.SetSuspended(false);
            view.Claim();
        }

        void ResetAdRequest()
        {
            offerVersion++;
            rewardAdState = RewardAdState.Idle;
            if (claimAfterResume == null) return;
            StopCoroutine(claimAfterResume);
            claimAfterResume = null;
        }

        void OnClaim()=>ClaimRequested?.Invoke(offerId,view.VisibleElapsed);
        void OnExpired()=>Expired?.Invoke(offerId);
        void OnExit()=>Hide();
        protected override void OnDisable()
        {
            ResetAdRequest();
            if(view)view.Stop();
            base.OnDisable();
        }
        protected override void OnDestroy()
        {
            if(claimButton)claimButton.onClick.RemoveListener(OnClaimButton);
            if(view){view.ClaimRequested-=OnClaim;view.Expired-=OnExpired;view.ExitFinished-=OnExit;}
            base.OnDestroy();
        }
    }
}
