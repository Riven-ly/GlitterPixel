using System;
using UnityEngine;

namespace GlitterPixel
{
    public sealed class GlitterFloatingHintPanel : GlitterUIPanel
    {
        [SerializeField] GlitterFloatingHint view;
        public event Action<string,float> ClaimRequested;
        public event Action<string> Expired;
        string offerId;
        void Awake(){view.ClaimRequested+=OnClaim;view.Expired+=OnExpired;view.ExitFinished+=OnExit;}
        public override void Refresh(object data=null)
        {
            if(!(data is GlitterFloatingPanelData snapshot))throw new ArgumentException("FloatingHint requires an offered reward snapshot.");
            offerId=snapshot.OfferId;view.Show(snapshot.Amount,snapshot.Duration,snapshot.ScreenAnchor);
        }
        public void UpdateAnchor(Vector2 screen)=>view.UpdateAnchor(screen);
        public void SetSuspended(bool value)=>view.SetSuspended(value);
        public void OnClaimButton()=>view.Claim();
        void OnClaim()=>ClaimRequested?.Invoke(offerId,view.VisibleElapsed);
        void OnExpired()=>Expired?.Invoke(offerId);
        void OnExit()=>Hide();
        protected override void OnDisable(){if(view)view.Stop();base.OnDisable();}
        protected override void OnDestroy()
        {if(view){view.ClaimRequested-=OnClaim;view.Expired-=OnExpired;view.ExitFinished-=OnExit;}base.OnDestroy();}
    }
}
