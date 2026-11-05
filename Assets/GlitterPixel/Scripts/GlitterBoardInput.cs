using System;
using UnityEngine;
using UnityEngine.EventSystems;

namespace GlitterPixel
{
    public sealed class GlitterBoardInput : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IDragHandler
    {
        [SerializeField] public GlitterBoardView board;
        public bool InputBlocked {get;set;}=true;
        public bool GesturesBlocked {get;set;}=true;
        public event Action<Vector2,bool> Tapped;
        public event Action Interacted,ManualZoomed,TapSequenceResetRequested;
        float CanvasScale=>GlitterUICoordinates.PixelsPerUnit(board!=null?board.viewport:null);
        Vector2 down,last,startCenter,lastCenter;bool dragged,hadPinch,pinchStarted,pointerActive,touchBlocked,touchGesture;
        float lastDistance,startDistance,downAt;
        public bool PointerActive=>pointerActive;
        public bool GestureDragged=>pointerActive&&dragged;
        public Vector2 PointerDownScreen=>down;
        public float PointerDownTime=>downAt;
        public void CancelTutorialTap(){dragged=true;TapSequenceResetRequested?.Invoke();}
        public void CancelTutorialPointer()=>CancelGesture();
        public void OnTutorialPointerUp(PointerEventData e,bool cancelled)
        {
            if(!pointerActive)return;
            if(!cancelled&&!dragged&&!hadPinch&&!touchBlocked)Tapped?.Invoke(e.position,GlitterTouchInput.UnscaledTime-downAt<.3f);
            pointerActive=touchGesture=false;board.EndPan();
        }
        public void OnPointerDown(PointerEventData e)
        {
            if(e.button!=PointerEventData.InputButton.Left||InputBlocked)return;
            if(!pointerActive){down=last=e.position;dragged=hadPinch=touchBlocked=false;downAt=GlitterTouchInput.UnscaledTime;}
            pointerActive=true;touchGesture=e.pointerId>=0;board.BeginPan();Interacted?.Invoke();
        }
        public void OnPointerUp(PointerEventData e)
        {
            if(e.button!=PointerEventData.InputButton.Left||!pointerActive)return;
            bool cancelled=false;
            for(int i=0;i<GlitterTouchInput.TouchCount;i++)
            {var touch=GlitterTouchInput.GetTouch(i);if(touch.fingerId==e.pointerId&&touch.phase==TouchPhase.Canceled){cancelled=true;break;}}
            if(cancelled)TapSequenceResetRequested?.Invoke();
            if(!cancelled&&!dragged&&!hadPinch&&!touchBlocked&&GlitterTouchInput.TouchCount<2)Tapped?.Invoke(e.position,GlitterTouchInput.UnscaledTime-downAt<.3f);
            if(GlitterTouchInput.TouchCount<=1){pointerActive=false;board.EndPan();}
        }
        public void OnDrag(PointerEventData e)
        {
            if(!pointerActive||GlitterTouchInput.TouchCount>1||GesturesBlocked||touchBlocked)return;
            if((e.position-down).magnitude>18*CanvasScale)dragged=true;
            if(dragged){board.Drag((e.position-last)/CanvasScale);TapSequenceResetRequested?.Invoke();}last=e.position;
        }
        void Update()
        {
            if(GlitterTouchInput.TouchCount<2)
            {
                if(lastDistance>0)board.EndPan();lastDistance=0;pinchStarted=false;
                if(GlitterTouchInput.TouchCount==0&&touchGesture){touchBlocked=false;pointerActive=false;touchGesture=false;board.EndPan();}return;
            }
            if(!pointerActive||GesturesBlocked||touchBlocked)return;
            var a=GlitterTouchInput.GetTouch(0).position;var b=GlitterTouchInput.GetTouch(1).position;float distance=Vector2.Distance(a,b);var center=(a+b)*.5f;
            foreach(var touch in new[]{GlitterTouchInput.GetTouch(0),GlitterTouchInput.GetTouch(1)})
                if(touch.phase==TouchPhase.Began&&!OverBoard(touch.position)){touchBlocked=true;TapSequenceResetRequested?.Invoke();return;}
            if(lastDistance<=0){startDistance=lastDistance=distance;startCenter=lastCenter=center;hadPinch=dragged=true;TapSequenceResetRequested?.Invoke();return;}
            if(!pinchStarted)
            {
                float ratio=distance/Mathf.Max(startDistance,.0001f);
                if((center-startCenter).magnitude<=18*CanvasScale&&Mathf.Abs(ratio-1)<=.01f)return;
                pinchStarted=true;board.Pinch(ratio,center,(center-startCenter)/CanvasScale);
            }
            else board.Pinch(distance/Mathf.Max(lastDistance,.0001f),center,(center-lastCenter)/CanvasScale);
            lastDistance=distance;lastCenter=center;ManualZoomed?.Invoke();hadPinch=dragged=true;
        }
        bool OverBoard(Vector2 position)
        {
            if(EventSystem.current==null)return false;
            var data=new PointerEventData(EventSystem.current){position=position};var hits=new System.Collections.Generic.List<RaycastResult>();
            EventSystem.current.RaycastAll(data,hits);return hits.Count>0&&(hits[0].gameObject.transform==transform||hits[0].gameObject.transform.IsChildOf(transform));
        }
        void OnApplicationFocus(bool focused){if(!focused)CancelGesture();}
        void OnDisable(){CancelGesture();}
        public void CancelForStyle()
        {pointerActive=dragged=hadPinch=pinchStarted=touchBlocked=touchGesture=false;lastDistance=0;TapSequenceResetRequested?.Invoke();}
        void CancelGesture()
        {pointerActive=dragged=hadPinch=pinchStarted=touchBlocked=touchGesture=false;lastDistance=0;if(board!=null&&board.State!=null){TapSequenceResetRequested?.Invoke();board.EndPan();}}
    }
}
