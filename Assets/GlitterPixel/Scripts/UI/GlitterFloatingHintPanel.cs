using System;
using UnityEngine;
using UnityEngine.UI;

namespace GlitterPixel
{
    public sealed class GlitterFloatingHintPanel : GlitterUIPanel
    {
        [SerializeField] GlitterFloatingHint view;
        public event Action<string,float> ClaimRequested;
        public event Action<string> Expired;
        public event Action<string,float> SoundRequested;
        string offerId;
        Button claimButton;
        void Awake()
        {
            view.ClaimRequested+=OnClaim;view.Expired+=OnExpired;view.ExitFinished+=OnExit;
            claimButton=GetComponent<Button>();claimButton.onClick.AddListener(OnClaimButton);

            RectTransform rect = GetComponent<RectTransform>();
            float topBlockHeight = Screen.height - Screen.safeArea.yMax;
            rect.offsetMax = new Vector2(0, -topBlockHeight);
        }
        public override void Refresh(object data=null)
        {
            if(!(data is GlitterFloatingPanelData snapshot))throw new ArgumentException("FloatingHint requires an offered reward snapshot.");
            offerId=snapshot.OfferId;view.Show(snapshot.Amount,snapshot.Duration,snapshot.ScreenAnchor);
        }
        public void UpdateAnchor(Vector2 screen)=>view.UpdateAnchor(screen);
        public void SetSuspended(bool value)=>view.SetSuspended(value);
        public void OnClaimButton()=>view.Claim();
        void OnClaim(){SoundRequested?.Invoke("assets/audio/sfx/ui_tap",.7f);ClaimRequested?.Invoke(offerId,view.VisibleElapsed);}
        void OnExpired()=>Expired?.Invoke(offerId);
        void OnExit()=>Hide();
        protected override void OnDisable(){if(view)view.Stop();base.OnDisable();}
        protected override void OnDestroy()
        {
            if(claimButton)claimButton.onClick.RemoveListener(OnClaimButton);
            if(view){view.ClaimRequested-=OnClaim;view.Expired-=OnExpired;view.ExitFinished-=OnExit;}
            base.OnDestroy();
        }
    }
}
