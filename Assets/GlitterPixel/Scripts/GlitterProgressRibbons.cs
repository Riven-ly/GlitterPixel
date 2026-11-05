using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace GlitterPixel
{
    public sealed class GlitterRibbon
    {
        public Vector2 source,target,control;
        public Vector2[] path=new Vector2[65];public float[] lengths=new float[65];
        public float age,scale,length;public int index;public bool arrived;
        public Vector2 Point(float distance)
        {
            int low=0,high=64;while(high-low>1){int middle=(low+high)/2;if(lengths[middle]<distance)low=middle;else high=middle;}
            return Vector2.LerpUnclamped(path[low],path[high],Mathf.Clamp01((distance-lengths[low])/Mathf.Max(lengths[high]-lengths[low],.001f)));
        }
        public static float Ease(float value){float t=Mathf.Clamp01(value);return t<.5f?4*t*t*t:1-Mathf.Pow(-2*t+2,3)*.5f;}
    }
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class GlitterProgressRibbons : MaskableGraphic
    {
        public RectTransform coordinateSpace;
        readonly List<GlitterRibbon> ribbons=new List<GlitterRibbon>();
        public event Action<int> MilestoneArrived;
        public event Action ClearedForLayout;
        public event Action<string,float> SoundRequested;
        Vector2 DesignPoint(Vector2 screen){GlitterUICoordinates.ScreenPointToLocalPointInRectangle(coordinateSpace,screen,out var p);return new Vector2(p.x-coordinateSpace.rect.xMin,coordinateSpace.rect.yMax-p.y);}
        public GlitterRibbonEffectSlot[] effects;
        readonly Queue<GlitterRibbon> queued=new Queue<GlitterRibbon>();
        public int QueuedCount=>queued.Count;
        public bool Processing=>ribbons.Count>0||queued.Count>0;
        public bool Launch(Vector2 source,Vector2 target,int index)
        {
            if(coordinateSpace==null||!gameObject.activeInHierarchy||!Finite(source)||!Finite(target))return false;
            var canvasRect=coordinateSpace;float u=Mathf.Min(canvasRect.rect.width/1080,canvasRect.rect.height/1920);source=DesignPoint(source);target=DesignPoint(target);
            var trail=new GlitterRibbon{source=source,target=target,control=(source+target)*.5f+new Vector2((index%2==0?-240:240)*u,0),scale=u,index=index};
            for(int i=0;i<=64;i++){float t=i/64f,q=1-t;trail.path[i]=source*q*q+trail.control*2*q*t+target*t*t;if(i>0)trail.length+=Vector2.Distance(trail.path[i-1],trail.path[i]);trail.lengths[i]=trail.length;}
            if(ribbons.Count<12)StartTrail(trail);else queued.Enqueue(trail);SetVerticesDirty();return true;
        }
        static bool Finite(Vector2 p)=>!float.IsInfinity(p.x)&&!float.IsInfinity(p.y)&&!float.IsNaN(p.x)&&!float.IsNaN(p.y);
        void StartTrail(GlitterRibbon trail)
        {
            ribbons.Add(trail);SoundRequested?.Invoke("assets/audio/sfx/progressbar_trail",.7f);
            var slot=Array.Find(effects,e=>e!=null&&!e.active)??Array.Find(effects,e=>e!=null&&e.arrived);if(slot==null)throw new InvalidOperationException("Progress ribbons require twelve effect slots.");slot.trail=trail;slot.active=true;slot.arrived=false;slot.age=0;foreach(var emitter in slot.flight)emitter.Play(trail.source,trail.scale,true);
        }
        public void Clear()
        {
            ribbons.Clear();queued.Clear();
            if(effects!=null)foreach(var slot in effects)
            {
                if(slot==null)continue;slot.active=false;
                if(slot.flight!=null)foreach(var emitter in slot.flight)if(emitter!=null)emitter.Stop();
                if(slot.arrival!=null)foreach(var emitter in slot.arrival)if(emitter!=null)emitter.Stop();
            }
            SetVerticesDirty();
        }
        protected override void OnRectTransformDimensionsChange()
        {
            base.OnRectTransformDimensionsChange();
            if(Application.isPlaying&&isActiveAndEnabled&&coordinateSpace!=null&&coordinateSpace.gameObject.activeInHierarchy)ClearedForLayout?.Invoke();
        }
        public void Tick(float delta)
        {
            foreach(var trail in ribbons)
            {
                trail.age+=delta;if(trail.age>=.7f&&!trail.arrived)
                {
                    trail.arrived=true;var slot=Array.Find(effects,e=>e.active&&e.trail==trail);slot.arrived=true;foreach(var emitter in slot.flight){emitter.Move(trail.target);emitter.StopEmitting();}foreach(var emitter in slot.arrival)emitter.Play(trail.target,trail.scale,false);MilestoneArrived?.Invoke(trail.index);
                }
            }
            ribbons.RemoveAll(t=>t.age>=.85f);while(ribbons.Count<12&&queued.Count>0)StartTrail(queued.Dequeue());SetVerticesDirty();
            foreach(var slot in effects)
            {
                if(!slot.active)continue;slot.age+=delta;var trail=slot.trail;
                var point=trail.arrived?trail.target:trail.Point(trail.length*GlitterRibbon.Ease(trail.age/.7f));foreach(var emitter in slot.flight){emitter.Move(point);emitter.Tick(delta);}if(slot.arrived)foreach(var emitter in slot.arrival)emitter.Tick(delta);
                if(slot.age>=2){slot.active=false;foreach(var emitter in slot.flight)emitter.Stop();foreach(var emitter in slot.arrival)emitter.Stop();}
            }
        }
        Vector2 Local(Vector2 point)
        {
            var canvas=coordinateSpace;var local=new Vector2(canvas.rect.xMin+point.x,canvas.rect.yMax-point.y);return rectTransform.InverseTransformPoint(canvas.TransformPoint(local));
        }
        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();if(coordinateSpace==null)return;
            foreach(var trail in ribbons)
            {
                float head=trail.length*GlitterRibbon.Ease(trail.age/.7f),tail=Mathf.Max(trail.length*GlitterRibbon.Ease((trail.age-.15f)/.7f),head-600*trail.scale),length=head-tail;if(length<.01f)continue;
                var points=new Vector2[21];for(int i=0;i<=20;i++)points[i]=trail.Point(head-length*i/20);
                float fade=1-Mathf.Clamp01((trail.age-.7f)/.15f);float[] across={-1,-.96f,0,.96f,1};int offset=vh.currentVertCount;
                for(int i=0;i<=20;i++)
                {
                    var tangent=(i==0?points[0]-points[1]:i==20?points[19]-points[20]:points[i-1]-points[i+1]).normalized;var normal=new Vector2(tangent.y,-tangent.x);float ratio=i/20f,width=Mathf.Lerp(36,3,ratio)*trail.scale*.5f,t=Mathf.Clamp01((ratio-.45f)/.55f),alpha=.8f*(1-t*t*(3-2*t))*fade;
                    for(int column=0;column<5;column++){Color color=Color.Lerp(new Color32(223,255,170,255),new Color32(255,203,0,255),Mathf.Abs(across[column]));color.a=column==0||column==4?0:alpha;vh.AddVert(Local(points[i]+normal*width*across[column]),color,Vector2.zero);}
                    if(i>0)for(int column=0;column<4;column++){int current=offset+i*5+column,previous=current-5;vh.AddTriangle(previous,current,previous+1);vh.AddTriangle(previous+1,current,current+1);}
                }
            }
        }
    }
}
