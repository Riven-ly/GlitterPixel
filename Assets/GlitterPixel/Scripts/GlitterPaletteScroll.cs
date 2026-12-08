using System;
using UnityEngine;

namespace GlitterPixel
{
    public sealed class GlitterPaletteScroll : MonoBehaviour
    {
        public GlitterPaletteItem[] items=Array.Empty<GlitterPaletteItem>();
        public int Selected {get;set;}=-1;
        public bool Blocked {get;set;}=true;
        public event Action<int> GroupSelected;
        public RectTransform content;
        public GlitterPaletteEdgeGraphic edgeGraphic;
        public float Offset { get; private set; }
        public float EdgePull { get; private set; }
        public bool PointerDown { get; private set; }
        public bool Dragging { get; private set; }
        public bool FlingActive { get; private set; }
#if UNITY_EDITOR
        [NonSerialized] public bool ObservationInputHeld;
#endif
        public bool TutorialTransitionActive
        {
            get
            {
                if(PointerDown||Dragging||autoPending||autoActive||FlingActive)return true;
                foreach(var item in items)if(item.gameObject.activeInHierarchy&&item.TutorialTransitionActive)return true;return false;
            }
        }
        public float LeftStrength { get; private set; }
        public float RightStrength { get; private set; }
        float velocity,edgeVelocity,autoVelocity,autoTarget,flingStart,flingDistance,flingDuration,flingElapsed;
        double lastSample;
        Vector2 previousPointer,pendingDelta;
        int activePointer=-1,pressedGroup=-1,lastSelected=-2,lastSlot=-2;
        bool clickCanceled,autoActive,autoPending;
        static float[] spline;
        RectTransform View=>(RectTransform)transform;
        float PhysicalPerLogical=>GlitterUICoordinates.PixelsPerUnit(View);
        float Density=>(Screen.dpi>0?Screen.dpi:160)/160f;
        public float MaxOffset=>Mathf.Max(0,216+165*Mathf.Max(0,VisibleCount-1)-View.rect.width);
        int VisibleCount
        {
            get{int count=0;for(int g=0;g<items.Length;g++)if(Visible(g))count++;return count;}
        }
        bool Visible(int group)=>!items[group].Hidden||items[group].Removing;
        void Update()
        {
            if(items==null||items.Length==0)return;
            if(Blocked){if(PointerDown)CancelPointer();}
            else
            {
#if UNITY_EDITOR
                if(!ObservationInputHeld)
#endif
                ReadInput();
            }
            float dt=Time.unscaledDeltaTime;UpdateEdge(dt);
            if(!PointerDown)
            {
                float decay=Mathf.Exp(-Mathf.Max(dt,0)/.16f);LeftStrength*=decay;RightStrength*=decay;
                if(LeftStrength<.01f)LeftStrength=0;if(RightStrength<.01f)RightStrength=0;
                if(FlingActive)UpdateFling(dt);else if(autoActive)UpdateAuto(dt);
            }
            content.anchoredPosition=new Vector2(-Offset+EdgePull,-12);
            edgeGraphic.SetStrength(LeftStrength,RightStrength);
        }
        void ReadInput()
        {
            int touchCount = GlitterTouchInput.TouchCount;
            if (touchCount > 0)
            {
                if (PointerDown && activePointer == -1) CancelPointer();
                for (int i = 0; i < touchCount; i++)
                {
                    var touch=GlitterTouchInput.GetTouch(i);
                    if(touch.phase==TouchPhase.Began&&!PointerDown&&Contains(touch.position))BeginPointer(touch.position,touch.fingerId);
                    else if(PointerDown&&touch.fingerId==activePointer)
                    {
                        if(touch.phase==TouchPhase.Moved)MovePointer(touch.position);
                        else if(touch.phase==TouchPhase.Ended)EndPointer(touch.position,touch.fingerId);
                        else if(touch.phase==TouchPhase.Canceled)CancelPointer();
                    }
                }
                return;
            }
            if(!GlitterTouchInput.MouseAllowed)return;
            var mouse=(Vector2)Input.mousePosition;
            if(Input.GetMouseButtonDown(0)&&Contains(mouse))BeginPointer(mouse,-1);
            if(PointerDown&&activePointer==-1)
            {
                if(Input.GetMouseButton(0)&&mouse!=previousPointer)MovePointer(mouse);
                if(Input.GetMouseButtonUp(0))EndPointer(mouse,-1);
            }
        }
        bool Contains(Vector2 screen)
        {
            if(!GlitterUICoordinates.ScreenPointToLocalPointInRectangle(View,screen,out var local))return false;
            var bounds=View.rect;
            return local.x>=bounds.xMin&&local.x<bounds.xMax&&local.y<=bounds.yMax+9&&local.y>=bounds.yMin;
        }
        int Hit(Vector2 screen)
        {
            for(int g=0;g<items.Length;g++)if(Visible(g)&&GlitterUICoordinates.RectangleContainsScreenPoint((RectTransform)items[g].transform,screen))return g;
            return -1;
        }
        public void BeginPointer(Vector2 screen,int pointer)
        {
            if(PointerDown)return;
            PointerDown=true;Dragging=false;pendingDelta=Vector2.zero;clickCanceled=false;activePointer=pointer;
            autoActive=FlingActive=false;autoVelocity=edgeVelocity=velocity=0;
            previousPointer=screen;pressedGroup=Hit(screen);lastSample=Time.realtimeSinceStartupAsDouble;
        }
        public void MovePointer(Vector2 screen)
        {
            var delta=(screen-previousPointer)/PhysicalPerLogical;previousPointer=screen;
            double now=Time.realtimeSinceStartupAsDouble,seconds=now-lastSample;
            if(seconds>.0001&&seconds<=.1)velocity=Mathf.Lerp(velocity,delta.x/(float)seconds,1-Mathf.Exp(-(float)seconds/.04f));
            lastSample=now;
            if(Dragging){ApplyScroll(delta.x);return;}
            pendingDelta+=delta;float slop=8*Density/PhysicalPerLogical;
            if(!clickCanceled&&pendingDelta.magnitude>=slop){clickCanceled=true;pressedGroup=-1;}
            if(Mathf.Abs(pendingDelta.x)<slop)return;
            Dragging=true;pressedGroup=-1;ApplyScroll(pendingDelta.x);pendingDelta=Vector2.zero;
        }
        public void EndPointer(Vector2 screen,int pointer)
        {
            if(!PointerDown||pointer!=activePointer)return;
            if(!Dragging&&!clickCanceled&&pressedGroup>=0){GroupSelected?.Invoke(pressedGroup);autoPending=true;}
            bool fling=Dragging;float idle=(float)(Time.realtimeSinceStartupAsDouble-lastSample);velocity*=Mathf.Exp(-idle/.04f);
            float release=-velocity;PointerDown=Dragging=clickCanceled=false;activePointer=pressedGroup=-1;pendingDelta=Vector2.zero;lastSample=0;
            if(fling&&Mathf.Abs(EdgePull)<=.75f)StartFling(release);
            else if(autoPending)RefreshLayout();
        }
        void CancelPointer()
        {PointerDown=Dragging=clickCanceled=false;activePointer=pressedGroup=-1;pendingDelta=Vector2.zero;lastSample=0;}
        void ApplyScroll(float delta)
        {
            autoActive=autoPending=false;autoVelocity=edgeVelocity=0;float remaining=delta;
            if(EdgePull>0&&remaining<0){float consumed=Mathf.Min(EdgePull,-remaining);EdgePull-=consumed;remaining+=consumed;}
            else if(EdgePull<0&&remaining>0){float consumed=Mathf.Min(-EdgePull,remaining);EdgePull+=consumed;remaining-=consumed;}
            if(EdgePull>0&&remaining>0){AddPull(true,remaining);Pulse(true,Mathf.Abs(EdgePull)/51);return;}
            if(EdgePull<0&&remaining<0){AddPull(false,-remaining);Pulse(false,Mathf.Abs(EdgePull)/51);return;}
            float requested=Offset-remaining,max=MaxOffset;
            if(requested<0){AddPull(true,-requested);Pulse(true,Mathf.Abs(EdgePull)/51);}
            else if(requested>max){AddPull(false,requested-max);Pulse(false,Mathf.Abs(EdgePull)/51);}
            Offset=Mathf.Clamp(requested,0,max);
        }
        void AddPull(bool left,float distance)
        {
            float normalized=Mathf.Clamp01(Mathf.Abs(EdgePull)/51),resistance=.36f*(1-normalized)*(1-normalized);
            EdgePull=Mathf.Clamp(EdgePull+(left?1:-1)*Mathf.Max(distance,0)*resistance,-51,51);
        }
        void Kick(bool left,float overflow)
        {
            float direction=left?1:-1,kick=Mathf.Min(51*.48f,Mathf.Max(10.5f,overflow*.2f));
            EdgePull=direction*Mathf.Max(Mathf.Abs(EdgePull),kick);edgeVelocity=direction*Mathf.Min(210,overflow*.35f);
        }
        void Pulse(bool left,float amount)
        {
            float v=Mathf.Clamp(amount,.08f,1);
            if(left)LeftStrength=Mathf.Min(1,Mathf.Max(LeftStrength,v)+v*.12f);
            else RightStrength=Mathf.Min(1,Mathf.Max(RightStrength,v)+v*.12f);
        }
        void UpdateEdge(float dt)
        {
            if(PointerDown)return;
            if(Mathf.Abs(EdgePull)<=.015f&&Mathf.Abs(edgeVelocity)<=.015f){EdgePull=edgeVelocity=0;return;}
            float step=Mathf.Clamp(dt,0,.05f),omega=Mathf.Sqrt(760),combined=edgeVelocity+omega*EdgePull,decay=Mathf.Exp(-omega*step);
            EdgePull=(EdgePull+combined*step)*decay;edgeVelocity=(edgeVelocity-omega*combined*step)*decay;
            float strength=Mathf.Clamp01(Mathf.Abs(EdgePull)/51)*.75f;
            if(EdgePull>0)LeftStrength=Mathf.Max(LeftStrength,strength);else if(EdgePull<0)RightStrength=Mathf.Max(RightStrength,strength);
        }
        static void PrepareSpline()
        {
            if(spline!=null)return;spline=new float[101];
            const double p1=.5*.35,p2=1-(1-.35);
            for(int i=0;i<100;i++)
            {
                double alpha=i/100.0,lo=0,hi=1,x=0,c=0;
                while(true)
                {
                    x=(lo+hi)*.5;c=3*x*(1-x);double t=c*((1-x)*p1+x*p2)+x*x*x;
                    if(Math.Abs(t-alpha)<.00001)break;if(t>alpha)hi=x;else lo=x;
                }
                spline[i]=(float)(c*((1-x)*.5+x)+x*x*x);
            }
            spline[100]=1;
        }
        static float Spline(float t)
        {PrepareSpline();float position=Mathf.Clamp01(t)*100;int i=Mathf.Min((int)Mathf.Floor(position),99);return Mathf.Lerp(spline[i],spline[i+1],position-i);}
        void StartFling(float speed)
        {
            float physical=speed*PhysicalPerLogical,density=Density;
            if(Mathf.Abs(physical)<50*density){FlingActive=false;return;}
            physical=Mathf.Clamp(physical,-8000*density,8000*density);
            double coefficient=9.80665*39.37*(density*160)*.84,deceleration=Math.Log(.35*Math.Abs(physical)/(.015*coefficient));
            flingDuration=(float)Math.Exp(deceleration/(2.358201815-1));
            flingDistance=Mathf.Sign(physical)*(float)(.015*coefficient*Math.Exp(2.358201815/(2.358201815-1)*deceleration))/PhysicalPerLogical;
            flingStart=Offset;flingElapsed=0;FlingActive=flingDuration>0&&Mathf.Abs(flingDistance)>.75f;
        }
        void UpdateFling(float dt)
        {
            flingElapsed+=Mathf.Max(dt,0);float t=Mathf.Clamp01(flingElapsed/Mathf.Max(flingDuration,.0001f));
            float requested=flingStart+flingDistance*Spline(t);Offset=Mathf.Clamp(requested,0,MaxOffset);
            if(t>=1||!GlitterRules.GodotEqual(requested,Offset))
            {
                if(requested<0){Pulse(true,.85f);Kick(true,Offset-requested);}
                else if(requested>MaxOffset){Pulse(false,.85f);Kick(false,requested-Offset);}
                FlingActive=false;
            }
        }
        void UpdateAuto(float dt)
        {
            float step=Mathf.Clamp(dt,0,.05f),omega=Mathf.Sqrt(1500),error=Offset-autoTarget,combined=autoVelocity+omega*error,decay=Mathf.Exp(-omega*step);
            Offset=Mathf.Clamp(autoTarget+(error+combined*step)*decay,0,MaxOffset);autoVelocity=(autoVelocity-omega*combined*step)*decay;
            if(Mathf.Abs(Offset-autoTarget)<=.375f&&Mathf.Abs(autoVelocity)<=1.5f){Offset=autoTarget;autoVelocity=0;autoActive=false;}
        }
        void StartAuto(int slot)
        {
            float center=108+slot*165-Offset,width=View.rect.width;
            if(center-82.5f>=0&&center+82.5f<=width){autoActive=false;autoVelocity=0;return;}
            autoTarget=Mathf.Clamp(108+slot*165-width*.5f,0,MaxOffset);
            if(Mathf.Abs(Offset-autoTarget)<=.375f){Offset=autoTarget;autoActive=false;autoVelocity=0;}
            else{FlingActive=false;autoVelocity=0;autoActive=true;}
        }
        public void EnsureSelectedVisible(){autoPending=true;RefreshLayout();}
        public void ResetMotion(bool preserveOffset)
        {
            CancelPointer();autoActive=autoPending=FlingActive=false;autoVelocity=edgeVelocity=0;EdgePull=LeftStrength=RightStrength=0;
            if(!preserveOffset)Offset=0;else Offset=Mathf.Clamp(Offset,0,MaxOffset);
            lastSelected=preserveOffset?Selected:-2;lastSlot=-2;
            content.anchoredPosition=new Vector2(-Offset,-12);
        }
        public void RefreshLayout()
        {
            bool changed=Selected!=lastSelected;
            if(changed){lastSelected=Selected;autoActive=false;autoPending=true;}
            int slot=0,selectedSlot=-1;
            for(int g=0;g<items.Length;g++)if(Visible(g))
            {items[g].SetSlot(slot);if(g==Selected)selectedSlot=slot;slot++;}
            content.sizeDelta=new Vector2(Mathf.Max(View.rect.width,216+165*Mathf.Max(0,slot-1)),273);
            Offset=Mathf.Clamp(Offset,0,MaxOffset);
            if(selectedSlot!=lastSlot){lastSlot=selectedSlot;autoPending=true;}
            if(selectedSlot<0)autoPending=false;
            if(autoPending&&!Dragging&&selectedSlot>=0){StartAuto(selectedSlot);autoPending=false;}
        }
        void OnRectTransformDimensionsChange(){if(content&&items!=null)RefreshLayout();}
        void OnDisable(){CancelPointer();}
        void OnApplicationFocus(bool focused){if(!focused)CancelPointer();}
    }
}
