using System.Collections.Generic;
using UnityEngine;

namespace GlitterPixel
{
    public sealed partial class GlitterGameplayPanel
    {
        [System.NonSerialized] public GlitterReferenceGuide idleZoomGuide;
        readonly HashSet<int> idleTouches=new HashSet<int>(),idleButtons=new HashSet<int>();
        bool idleEnabled,idleVisible;
        float idleSeconds,idleDelay,idleScaleLimit;
        Vector2 idleMouse;
        bool IdleHintBlocked=>!idleEnabled||!applicationFocused||applicationPaused||!gameObject.activeInHierarchy||State.Complete||Completing||board.Zoom>=idleScaleLimit||board.MaxZoom<=board.Zoom+.0001f||Modal||FirstTutorialShowing||ToolTutorialActive||idleTouches.Count>0||idleButtons.Count>0||navigationKind!=NavigationKind.None||hardIntroActive||skinSwitching||NavigationMotion||Armed.Length>0||presenting||bombWaves.Count>0||judgmentFeedback.Playing||progressView.Processing;
        void SetupIdleHint(bool gameplay)
        {
            idleEnabled=gameplay;idleDelay=Config.IdleZoomHintDelaySeconds;idleScaleLimit=Config.IdleZoomHintScale;
            idleTouches.Clear();idleButtons.Clear();idleMouse=Input.mousePosition;ResetIdleHint();
        }
        internal void ResetIdleHint(){idleSeconds=0;idleVisible=false;idleZoomGuide.Hide();}
        internal void IdleKeyboardInput()=>ResetIdleHint();
        void IdleMouseMotion(Vector2 point){if(point!=idleMouse){idleMouse=point;ResetIdleHint();}}
        void IdleMouseButton(int button,bool pressed)
        {if(pressed)idleButtons.Add(button);else idleButtons.Remove(button);ResetIdleHint();}
        void IdleTouchEvent(int id,TouchPhase phase)
        {
            if(phase==TouchPhase.Began)idleTouches.Add(id);else if(phase==TouchPhase.Ended||phase==TouchPhase.Canceled)idleTouches.Remove(id);
            if(phase!=TouchPhase.Stationary)ResetIdleHint();
        }
        internal void TrackIdleHintInput()
        {
            for(int i=0;i<GlitterTouchInput.TouchCount;i++){var touch=GlitterTouchInput.GetTouch(i);IdleTouchEvent(touch.fingerId,touch.phase);}
            if(GlitterTouchInput.MouseAllowed)
            {
                for(int button=0;button<3;button++)
                {if(Input.GetMouseButtonDown(button))IdleMouseButton(button,true);if(Input.GetMouseButtonUp(button))IdleMouseButton(button,false);}
                IdleMouseMotion(Input.mousePosition);
                if(Input.mouseScrollDelta!=Vector2.zero)ResetIdleHint();
            }
            for(int button=0;button<20;button++)
            {var key=(KeyCode)((int)KeyCode.JoystickButton0+button);if(Input.GetKeyDown(key)||Input.GetKeyUp(key))ResetIdleHint();}
        }
        void TickIdleHint(float delta)
        {
            if(levelStartGuidesHeld)return;
            if(idleDelay!=Config.IdleZoomHintDelaySeconds||idleScaleLimit!=Config.IdleZoomHintScale)
            {idleDelay=Config.IdleZoomHintDelaySeconds;idleScaleLimit=Config.IdleZoomHintScale;ResetIdleHint();}
            if(IdleHintBlocked){ResetIdleHint();return;}idleSeconds+=delta;if(idleSeconds<=idleDelay)return;
            if(!idleVisible)
            {
                idleZoomGuide.PinchLoopSeconds=.89f;idleZoomGuide.opacity.alpha=1;idleZoomGuide.Present(GlitterReferenceGuide.Gesture.Pinch,"",Vector2.zero,Vector2.zero);idleZoomGuide.panel.gameObject.SetActive(false);idleVisible=true;
            }
            idleZoomGuide.SetGeometry(ScreenRect(board.viewport).center,Vector2.zero);
        }
        void IdleHintApplicationChanged(bool foreground)
        {if(!foreground){idleTouches.Clear();idleButtons.Clear();}idleMouse=Input.mousePosition;ResetIdleHint();}
    }
}
