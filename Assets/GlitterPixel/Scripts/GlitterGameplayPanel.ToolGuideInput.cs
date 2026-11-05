using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;

namespace GlitterPixel
{
    public sealed partial class GlitterGameplayPanel
    {
        readonly HashSet<int> toolGuideTouches=new HashSet<int>();
        int toolGuideOwnedPointer=-2,toolGuideEntryFrame=-1;
        void ResetToolGuideInput()
        {
            if(toolGuideOwnedPointer!=-2)navigationInput.CancelTutorialPointer();
            toolGuideTouches.Clear();toolGuideOwnedPointer=-2;toolGuideEntryFrame=-1;
        }
        bool ToolGuideReleaseAt(Vector2 point)
        {
            if(GlitterTouchInput.TouchCount==0)return GlitterTouchInput.MouseAllowed&&Input.GetMouseButtonUp(0);
            for(int i=0;i<GlitterTouchInput.TouchCount;i++){var touch=GlitterTouchInput.GetTouch(i);if((touch.phase==TouchPhase.Ended||touch.phase==TouchPhase.Canceled)&&touch.position==point)return true;}return false;
        }
        public bool GuideBlocksPoint(Vector2 point)
        {
            if(ForcedDoubleGuide)return true;if(!ToolIntroCaptureInput)return false;
            // Target pointers are routed before EventSystem, in native event order, and never delivered twice.
            if(toolIntroTargetMode&&Armed==toolIntroId)return true;
            return !((toolIntroVisible||toolGuideEntryFrame==Time.frameCount||ToolGuideReleaseAt(point))&&ScreenRect(ToolIntroButton.transform).Contains(point));
        }
        bool ToolGuideEntryPass(Vector2 point)=>!(toolIntroTargetMode&&Armed==toolIntroId)&&(toolIntroVisible||toolGuideEntryFrame==Time.frameCount)&&ScreenRect(ToolIntroButton.transform).Contains(point);
        void ProcessToolGuideInput()
        {
            if(!ToolIntroCaptureInput)return;
            if(!toolIntroTargetMode||Armed!=toolIntroId)
            {
                if(GlitterTouchInput.MouseAllowed&&GlitterTouchInput.TouchCount==0&&Input.GetMouseButtonDown(0)&&toolIntroVisible&&ScreenRect(ToolIntroButton.transform).Contains(Input.mousePosition))toolGuideEntryFrame=Time.frameCount;
                for(int i=0;i<GlitterTouchInput.TouchCount;i++)
                {var touch=GlitterTouchInput.GetTouch(i);if(touch.phase==TouchPhase.Began&&toolIntroVisible&&ScreenRect(ToolIntroButton.transform).Contains(touch.position))toolGuideEntryFrame=Time.frameCount;}
                return;
            }
            if(GlitterTouchInput.TouchCount>0)
            {
                for(int i=0;i<GlitterTouchInput.TouchCount;i++)
                {
                    var touch=GlitterTouchInput.GetTouch(i);
                    if(touch.phase==TouchPhase.Began)ToolGuideTargetPress(touch.position,touch.fingerId,true);
                    else if(touch.phase==TouchPhase.Ended||touch.phase==TouchPhase.Canceled)ToolGuideTargetRelease(touch.position,touch.fingerId,touch.phase==TouchPhase.Canceled);
                    else if(toolGuideOwnedPointer==touch.fingerId)ToolGuideTargetMove(touch.position);
                }
                return;
            }
            if(!GlitterTouchInput.MouseAllowed)return;
            Vector2 point=Input.mousePosition;
            if(Input.GetMouseButtonDown(0))ToolGuideTargetPress(point,-1,false);
            if(toolGuideOwnedPointer==-1)ToolGuideTargetMove(point);
            if(Input.GetMouseButtonUp(0))ToolGuideTargetRelease(point,-1,false);
        }
        void ToolGuideTargetPress(Vector2 point,int pointer,bool touch)
        {
            if(touch)toolGuideTouches.Add(pointer);
            if(navigationInput.PointerActive||toolGuideOwnedPointer!=-2||toolGuideTouches.Count>1){navigationInput.CancelTutorialTap();return;}
            if(ResolveToolTutorialTarget(toolIntroId,point,-1)<0)return;
            var e=new PointerEventData(EventSystem.current){button=PointerEventData.InputButton.Left,position=point,pointerId=pointer};navigationInput.OnPointerDown(e);
            if(navigationInput.PointerActive){toolGuideOwnedPointer=pointer;NavigationPointerPressed();}
        }
        void ToolGuideTargetMove(Vector2 point)
        {if(navigationInput.PointerActive&&(point-navigationInput.PointerDownScreen).magnitude>12)navigationInput.CancelTutorialTap();}
        void ToolGuideTargetRelease(Vector2 point,int pointer,bool cancelled)
        {
            toolGuideTouches.Remove(pointer);if(toolGuideOwnedPointer!=pointer)return;toolGuideOwnedPointer=-2;
            var e=new PointerEventData(EventSystem.current){button=PointerEventData.InputButton.Left,position=point,pointerId=pointer};navigationInput.OnTutorialPointerUp(e,cancelled);
        }
    }
}
