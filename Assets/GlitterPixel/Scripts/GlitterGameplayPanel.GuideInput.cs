using System.Collections.Generic;
using UnityEngine;

namespace GlitterPixel
{
    public sealed partial class GlitterGameplayPanel
    {
        readonly HashSet<int> forcedTouches=new HashSet<int>();
        readonly HashSet<int> navigationTouches=new HashSet<int>();bool navigationHeldMouse;
        bool NavigationPointerHeld=>navigationInput.PointerActive||paletteMotion.PointerDown||navigationHeldMouse||navigationTouches.Count>0;
        int forcedTouchId=-1;bool forcedPressed,forcedCancelled;
        float forcedDownAt=-1,forcedTapAt=-1;Vector2 forcedDownPosition,forcedTapPosition;
        void SetGuideCapture(bool capture)
        {forcedGuideBlocker.gameObject.SetActive(capture);referenceGuide.opacity.blocksRaycasts=capture;if(capture){SetLocalActive(guidePanel,true);if(ForcedDoubleGuide&&navigationKind==NavigationKind.None)referenceGuide.SetVisualVisible(false);}}
        void ResetForcedPointer()
        {forcedTouches.Clear();forcedTouchId=-1;forcedPressed=forcedCancelled=false;forcedTapAt=-1;}
        public void CaptureGuideInput()
        {
            if(levelStartGuidesHeld||!gameObject.activeInHierarchy)return;ReserveDoubleHandoff();
            bool capture=ForcedDoubleGuide&&!Modal&&applicationFocused&&!applicationPaused;SetGuideCapture(capture||ToolIntroCaptureInput);if(!capture){if(ForcedDoubleGuide)ResetForcedPointer();ProcessToolGuideInput();TrackNavigationInput();return;}
            if(GlitterTouchInput.TouchCount>0)
            {
                for(int i=0;i<GlitterTouchInput.TouchCount;i++)
                {
                    var touch=GlitterTouchInput.GetTouch(i);
                    if(touch.phase==TouchPhase.Began)
                    {
                        forcedTouches.Add(touch.fingerId);
                        if(forcedTouches.Count==1&&!forcedPressed){forcedTouchId=touch.fingerId;ForcedGuidePress(touch.position);}
                        else{forcedCancelled=true;forcedTapAt=-1;}
                    }
                    else if(touch.phase==TouchPhase.Ended||touch.phase==TouchPhase.Canceled)
                    {
                        if(touch.fingerId==forcedTouchId)ForcedGuideRelease(touch.position,touch.phase==TouchPhase.Canceled);
                        forcedTouches.Remove(touch.fingerId);if(forcedTouches.Count==0)forcedTouchId=-1;
                    }
                    else if(forcedPressed&&(touch.position-forcedDownPosition).magnitude>12){forcedCancelled=true;forcedTapAt=-1;}
                }
                return;
            }
            if(!GlitterTouchInput.MouseAllowed)return;
            Vector2 point=Input.mousePosition;
            if(Input.GetMouseButtonDown(0))
            {if(forcedTouches.Count>0||forcedPressed){forcedCancelled=true;forcedTapAt=-1;}else ForcedGuidePress(point);}
            if(Input.GetMouseButtonUp(0))ForcedGuideRelease(point);
            if(forcedPressed&&(point-forcedDownPosition).magnitude>12){forcedCancelled=true;forcedTapAt=-1;}
            if(Input.mouseScrollDelta!=Vector2.zero||Input.GetMouseButtonDown(1)||Input.GetMouseButtonDown(2)){forcedTapAt=-1;}
        }
        void TrackNavigationInput()
        {
            if(!GlitterTouchInput.MouseAllowed||!Input.GetMouseButton(0))navigationHeldMouse=false;
            bool available=!Completing&&!Modal&&!board.ButtonZoomActive&&!board.IsHintMove&&!skinSwitching&&applicationFocused&&!applicationPaused;
            for(int i=0;i<GlitterTouchInput.TouchCount;i++)
            {
                var touch=GlitterTouchInput.GetTouch(i);if(touch.phase==TouchPhase.Ended||touch.phase==TouchPhase.Canceled)navigationTouches.Remove(touch.fingerId);
                else if(available&&touch.phase==TouchPhase.Began&&(!ToolIntroCaptureInput||ToolGuideEntryPass(touch.position))){navigationTouches.Add(touch.fingerId);NavigationPointerPressed();}
            }
            if(!available)return;
            if(GlitterTouchInput.MouseAllowed&&GlitterTouchInput.TouchCount==0&&Input.GetMouseButtonDown(0)&&(!ToolIntroCaptureInput||ToolGuideEntryPass(Input.mousePosition))){navigationHeldMouse=true;NavigationPointerPressed();}
            if(GlitterTouchInput.MouseAllowed&&Input.mouseScrollDelta!=Vector2.zero&&!ToolIntroCaptureInput)NavigationScrollInput();
        }
        void ForcedGuidePress(Vector2 point)
        {forcedPressed=true;forcedCancelled=!DoubleTargetContains(point);forcedDownPosition=point;forcedDownAt=GlitterTouchInput.UnscaledTime;if(forcedCancelled)forcedTapAt=-1;}
        void ForcedGuideRelease(Vector2 point,bool cancelled=false)
        {
            bool accept=forcedPressed&&!forcedCancelled&&!cancelled&&(point-forcedDownPosition).magnitude<=12&&GlitterTouchInput.UnscaledTime-forcedDownAt<.3f;forcedPressed=false;
            if(accept)HandleForcedDoubleTap(point);else forcedTapAt=-1;
        }
    }
}
