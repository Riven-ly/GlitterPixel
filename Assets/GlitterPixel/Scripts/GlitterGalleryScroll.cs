using UnityEngine;
using UnityEngine.EventSystems;

namespace GlitterPixel
{
    // Godot 4.7 ScrollContainer touch-drag and ScrollBar page/handle behavior.
    // MIT: ThirdPartyNotices/Godot.txt. No Unity ScrollRect inertia/elasticity.
    [DefaultExecutionOrder(-60)]
    public sealed class GlitterGalleryScroll : MonoBehaviour,IScrollHandler
    {
        public RectTransform content;
        public bool Ready,InputBlocked;
        public event System.Action<float> OffsetChanged;
        public RectTransform bar,thumb;
        public GlitterGalleryPanel thumbGraphic;
        public float Offset {get;private set;}
        public float Page {get;private set;}
        public float Total {get;private set;}
        public float MaxOffset=>Mathf.Max(0,Total-Page);
        public bool Touching {get;private set;}
        public bool BeyondDeadzone {get;private set;}
        public bool Decelerating {get;private set;}
        public float Speed {get;private set;}
        public bool ClickAllowed=>!clickCanceled;
        float accum,lastAccum,dragFrom,sinceMotion,barStart,barRatio;
        Vector2 lastPointer;
        int pointerId=-2;
        bool clickCanceled,barDragging,barPressed;
#if UNITY_EDITOR
        [System.NonSerialized] public bool ObservationInputHeld;
#endif
        RectTransform View=>(RectTransform)transform;
        float Area=>Mathf.Max(0,Page-12);
        float ThumbSize=>Total>0?Page/Total*Area+12:Page;
        float ThumbOffset=>Total>0?Area*Offset/Total:0;
        public void SetRange(float total,float page)
        {Total=total;Page=page;bar.gameObject.SetActive(total>page);SetOffset(Offset);RefreshBar();}
        public void SetOffset(float offset)
        {float value=Mathf.Clamp(offset,0,MaxOffset);bool changed=value!=Offset;Offset=value;GlitterUILayout.SetPivotPosition(content,new Vector2(content.rect.width*content.pivot.x,-Offset+content.rect.height*(1-content.pivot.y)));RefreshBar();if(changed)OffsetChanged?.Invoke(Offset);}
        public void Wheel(float amount)=>SetOffset(Offset-Page/8*amount);
        public void OnScroll(PointerEventData data){if(Ready&&!InputBlocked)Wheel(data.scrollDelta.y);}
        Vector2 Local(Vector2 screen){GlitterUICoordinates.ScreenPointToLocalPointInRectangle(View,screen,out var value);return value;}
        public void BeginPointer(Vector2 screen,int id)
        {
            CancelDrag();clickCanceled=false;pointerId=id;lastPointer=Local(screen);
            Touching=true;dragFrom=Offset;sinceMotion=0;
        }
        public void MovePointer(Vector2 screen)
        {
            if(!Touching||Decelerating)return;var local=Local(screen);var delta=local-lastPointer;if(delta==Vector2.zero)return;float motion=delta.y;lastPointer=local;accum+=motion;
            if(BeyondDeadzone||Mathf.Abs(accum)>15)
            {
                if(!BeyondDeadzone){BeyondDeadzone=true;clickCanceled=true;accum=motion;}
                SetOffset(dragFrom+accum);sinceMotion=0;
            }
        }
        public void EndPointer()
        {if(!Touching)return;if(Speed==0)CancelDrag();else Decelerating=true;pointerId=-2;}
        public void Advance(float delta)
        {
            if(!Touching)return;
            if(Decelerating)
            {
                float position=Offset+Speed*delta;bool stop=position<0||position>MaxOffset;SetOffset(position);
                float speed=Mathf.Abs(Speed)-1500*delta;if(speed<0)stop=true;Speed=(Speed<0?-1:1)*speed;if(stop)CancelDrag();
            }
            else
            {if(sinceMotion==0||sinceMotion>.1f){Speed=(accum-lastAccum)/delta;lastAccum=accum;}sinceMotion+=delta;}
        }
        void CancelDrag(){Touching=Decelerating=BeyondDeadzone=false;Speed=accum=lastAccum=dragFrom=0;pointerId=-2;}
        public void ResetMotion(){CancelDrag();barDragging=barPressed=false;clickCanceled=false;}
        bool Inside(Vector2 screen)=>GlitterUICoordinates.RectangleContainsScreenPoint(View,screen);
        void Press(Vector2 screen,int id,bool allowTouch)
        {
            if(!Inside(screen))return;
            if(bar.gameObject.activeSelf&&GlitterUICoordinates.RectangleContainsScreenPoint(bar,screen))
            {
                ResetMotion();clickCanceled=true;barPressed=true;pointerId=id;float y=View.rect.yMax-Local(screen).y;
                if(y<ThumbOffset)SetOffset(Offset-Page);
                else if(y>ThumbOffset+ThumbSize)SetOffset(Offset+Page);
                else{barDragging=true;barStart=y;barRatio=Total>0?Offset/Total:0;}
            }
            else if(allowTouch)BeginPointer(screen,id);
            else clickCanceled=false;
        }
        void Motion(Vector2 screen)
        {
            if(barDragging){float y=View.rect.yMax-Local(screen).y;SetOffset((barRatio+(y-barStart)/Area)*Total);}
            else MovePointer(screen);
        }
        void Release(){if(barPressed){barDragging=barPressed=false;pointerId=-2;}else EndPointer();}
        void ReadInput()
        {
            if(GlitterTouchInput.TouchCount>0)
            {
                for(int i=0;i<GlitterTouchInput.TouchCount;i++)
                {
                    var touch=GlitterTouchInput.GetTouch(i);
                    if(touch.phase==TouchPhase.Began&&pointerId==-2)Press(touch.position,touch.fingerId,true);
                    else if(touch.fingerId==pointerId)
                    {if(touch.phase==TouchPhase.Moved)Motion(touch.position);else if(touch.phase==TouchPhase.Ended||touch.phase==TouchPhase.Canceled)Release();}
                }
                return;
            }
            if(!GlitterTouchInput.MouseAllowed)return;
            var mouse=(Vector2)Input.mousePosition;
            bool touchDrag=GlitterTouchInput.TouchSupported;
#if UNITY_EDITOR
            touchDrag=true; // Editor mouse previews the Android touchscreen path.
#endif
            if(Input.GetMouseButtonDown(0))Press(mouse,-1,touchDrag);
            if(pointerId==-1)
            {if(Input.GetMouseButton(0))Motion(mouse);if(Input.GetMouseButtonUp(0))Release();}
        }
        void Update()
        {
            if(!Ready||InputBlocked){CancelDrag();barDragging=barPressed=false;RefreshBar();return;}
#if UNITY_EDITOR
            if(!ObservationInputHeld)
#endif
            ReadInput();
            Advance(Time.unscaledDeltaTime);RefreshBar();
        }
        void RefreshBar()
        {
            if(Page<=0)return;GlitterUILayout.SetRect(bar,new Rect(View.rect.width-12,0,12,Page));
            GlitterUILayout.SetRect(thumb,new Rect(0,ThumbOffset,12,ThumbSize));
            bool hover=GlitterTouchInput.MouseAllowed&&!GlitterTouchInput.TouchSupported&&GlitterUICoordinates.RectangleContainsScreenPoint(thumb,Input.mousePosition);
            thumbGraphic.color=barDragging?new Color(.75f,.75f,.75f,.75f):hover?new Color(1,1,1,.75f):new Color(1,1,1,.4f);
        }
        void OnDisable(){Ready=false;InputBlocked=true;ResetMotion();}
        void OnApplicationPause(bool paused){if(paused)ResetMotion();}
        void OnApplicationFocus(bool focused){if(!focused)ResetMotion();}
    }
}
