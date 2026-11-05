using UnityEngine;
using UnityEngine.EventSystems;

namespace GlitterPixel
{
    public sealed class GlitterBoardInput : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IDragHandler
    {
        public GlitterApp app;
        Vector2 down,last,startCenter,lastCenter;bool dragged,hadPinch,pinchStarted,pointerActive,touchBlocked,touchGesture;
        float lastDistance,startDistance,downAt;
        public bool PointerActive=>pointerActive;
        public bool GestureDragged=>pointerActive&&dragged;
        public Vector2 PointerDownScreen=>down;
        public void CancelTutorialTap(){dragged=true;app.ClearDoubleTap();}
        public void CancelTutorialPointer()=>CancelGesture();
        public void OnTutorialPointerUp(PointerEventData e,bool cancelled)
        {
            if(!pointerActive)return;
            if(!cancelled&&!dragged&&!hadPinch&&!touchBlocked)app.Tap(e.position,Time.unscaledTime-downAt<.3f);
            pointerActive=touchGesture=false;app.board.EndPan();
        }
        public void OnPointerDown(PointerEventData e)
        {
            if(e.button!=PointerEventData.InputButton.Left||app.InputBlocked)return;
            if(!pointerActive){down=last=e.position;dragged=hadPinch=touchBlocked=false;downAt=Time.unscaledTime;}
            pointerActive=true;touchGesture=e.pointerId>=0;app.board.BeginPan();app.LastInteraction=Time.unscaledTime;
        }
        public void OnPointerUp(PointerEventData e)
        {
            if(e.button!=PointerEventData.InputButton.Left||!pointerActive)return;
            if(!dragged&&!hadPinch&&!touchBlocked&&Input.touchCount<2)app.Tap(e.position,Time.unscaledTime-downAt<.3f);
            if(Input.touchCount<=1){pointerActive=false;app.board.EndPan();}
        }
        public void OnDrag(PointerEventData e)
        {
            if(!pointerActive||Input.touchCount>1||app.GesturesBlocked||touchBlocked)return;
            if((e.position-down).magnitude>12*app.CanvasScale)dragged=true;
            if(dragged){app.board.Drag((e.position-last)/app.CanvasScale);app.ClearDoubleTap();}last=e.position;
        }
        void Update()
        {
            if(Input.touchCount<2)
            {
                if(lastDistance>0)app.board.EndPan();lastDistance=0;pinchStarted=false;
                if(Input.touchCount==0&&touchGesture){touchBlocked=false;pointerActive=false;touchGesture=false;}return;
            }
            if(!pointerActive||app.GesturesBlocked||touchBlocked)return;
            var a=Input.GetTouch(0).position;var b=Input.GetTouch(1).position;float distance=Vector2.Distance(a,b);var center=(a+b)*.5f;
            foreach(var touch in new[]{Input.GetTouch(0),Input.GetTouch(1)})
                if(touch.phase==TouchPhase.Began&&!OverBoard(touch.position)){touchBlocked=true;app.ClearDoubleTap();return;}
            if(lastDistance<=0){startDistance=lastDistance=distance;startCenter=lastCenter=center;hadPinch=dragged=true;app.ClearDoubleTap();return;}
            if(!pinchStarted)
            {
                float ratio=distance/Mathf.Max(startDistance,.0001f);
                if((center-startCenter).magnitude<=12*app.CanvasScale&&Mathf.Abs(ratio-1)<=.01f)return;
                pinchStarted=true;app.board.Pinch(ratio,center,(center-startCenter)/app.CanvasScale);
            }
            else app.board.Pinch(distance/Mathf.Max(lastDistance,.0001f),center,(center-lastCenter)/app.CanvasScale);
            lastDistance=distance;lastCenter=center;app.OnManualZoom();hadPinch=dragged=true;
        }
        bool OverBoard(Vector2 position)
        {
            var data=new PointerEventData(EventSystem.current){position=position};var hits=new System.Collections.Generic.List<RaycastResult>();
            EventSystem.current.RaycastAll(data,hits);return hits.Count>0&&(hits[0].gameObject.transform==transform||hits[0].gameObject.transform.IsChildOf(transform));
        }
        void OnApplicationFocus(bool focused){if(!focused)CancelGesture();}
        void OnDisable(){CancelGesture();}
        public void CancelForStyle()
        {pointerActive=dragged=hadPinch=pinchStarted=touchBlocked=touchGesture=false;lastDistance=0;app.ClearDoubleTap();}
        void CancelGesture()
        {pointerActive=dragged=hadPinch=pinchStarted=touchBlocked=touchGesture=false;lastDistance=0;if(app!=null&&app.board!=null&&app.State!=null){app.ClearDoubleTap();app.board.EndPan();}}
    }
}
