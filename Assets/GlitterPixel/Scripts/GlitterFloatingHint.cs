using System;
using UnityEngine;
using UnityEngine.UI;

namespace GlitterPixel
{
    // Only presentation is timed here. Eligibility, cooldowns, progress and granting live in the session.
    [RequireComponent(typeof(CanvasGroup))]
    public sealed class GlitterFloatingHint : MonoBehaviour
    {
        public enum Phase {Cooldown,Entering,Visible,Exiting,Disabled}
        public RectTransform card,icon;
        public GlitterFloatingGraphic ring;
        public Text amountLabel;
        public event Action ClaimRequested,Expired,ExitFinished;
        public Phase CurrentPhase {get;private set;}=Phase.Disabled;
        public float VisibleElapsed {get;private set;}
        public float PhaseElapsed {get;private set;}
        public bool CanClaim => !paused && !suspended && CurrentPhase == Phase.Visible && !claimed;
        float duration,exitIconScale=1;
        Vector2 screenAnchor;
        bool claimed,paused,suspended;
        CanvasGroup opacity;
        int generation;
        void Awake()=>opacity=GetComponent<CanvasGroup>();
        public void Show(int amount,float visibleSeconds,Vector2 anchor)
        {
            generation++;duration=Mathf.Max(1,visibleSeconds);screenAnchor=anchor;claimed=false;
            SetSuspended(false);
            VisibleElapsed=PhaseElapsed=0;CurrentPhase=Phase.Entering;
            if(amountLabel)amountLabel.text="+"+amount;Apply(-168,1,0);
        }
        public void UpdateAnchor(Vector2 anchor)=>screenAnchor=anchor;
        public void SetSuspended(bool value)
        {
            suspended=value;
            if(!opacity)opacity=GetComponent<CanvasGroup>();
            opacity.alpha=value?0:1;opacity.interactable=opacity.blocksRaycasts=!value;
        }
        public void Tick(float delta)
        {
            if(paused||suspended||CurrentPhase==Phase.Disabled||CurrentPhase==Phase.Cooldown)return;
            PhaseElapsed+=delta;
            switch(CurrentPhase)
            {
                case Phase.Entering:
                    float entry=Mathf.Clamp01(PhaseElapsed/.5f);Apply(Mathf.Lerp(-168,0,entry),1,0);
                    if(entry>=1){CurrentPhase=Phase.Visible;PhaseElapsed=VisibleElapsed=0;}
                    break;
                case Phase.Visible:
                    VisibleElapsed+=delta;float pulse=VisibleElapsed%.9f;
                    float scale=pulse<=.45f?Mathf.Lerp(1,1.2f,pulse/.45f):Mathf.Lerp(1.2f,1,(pulse-.45f)/.45f);
                    Apply(0,scale,Mathf.Clamp01(VisibleElapsed/duration));
                    if(VisibleElapsed>=duration){int current=generation;Expired?.Invoke();if(current==generation)StartExit();}
                    break;
                case Phase.Exiting:
                    float exit=Mathf.Clamp01(PhaseElapsed/.3f);Apply(Mathf.Lerp(0,-168,exit),Mathf.Lerp(exitIconScale,1,exit),ring.progress);
                    if(exit>=1){CurrentPhase=Phase.Disabled;ExitFinished?.Invoke();}
                    break;
            }
        }
        void Update()=>Tick(Time.unscaledDeltaTime);
        void OnApplicationPause(bool value)=>paused=value;
        void Apply(float offset,float scale,float progress)
        {
            var parent=card.parent as RectTransform;if(!parent)parent=card;
            var point=GlitterPanelGeometry.Point(parent,screenAnchor);
            GlitterUILayout.SetPivotPosition(card,new Vector2(point.x+27+offset,point.y+27));
            card.localScale=Vector3.one;icon.localScale=Vector3.one*scale;ring.progress=progress;ring.SetVerticesDirty();
        }
        void StartExit()
        {
            if(CurrentPhase==Phase.Exiting||CurrentPhase==Phase.Disabled)return;
            CurrentPhase=Phase.Exiting;PhaseElapsed=0;exitIconScale=icon.localScale.x;
        }
        public void Claim()
        {
            if(!CanClaim)return;
            claimed=true;StartExit();ClaimRequested?.Invoke();
        }
        public void Stop(){generation++;CurrentPhase=Phase.Disabled;VisibleElapsed=PhaseElapsed=0;SetSuspended(false);}
        void OnDisable()=>Stop();
    }
}
