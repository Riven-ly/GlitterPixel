using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace GlitterPixel
{
    [Serializable] public sealed class GlitterShimmerLandingSlot
    {public GlitterParticleGraphic[] emitters;[NonSerialized] public float until=-1;}

    public sealed class GlitterShimmerFill : MonoBehaviour
    {
        GlitterBoardVisualFrame frame;
        public void Present(GlitterBoardVisualFrame value){frame=value;foreach(var slot in landingSlots)foreach(var g in slot.emitters)if(g.FollowCell>=0)g.SetAnchor(frame.ScreenCenter(g.FollowCell),frame.Zoom);}
        public Material liquidTemplate;
        public Image[] liquidSlots;
        public GlitterShimmerLandingSlot[] landingSlots;
        sealed class Event
        {
            public float at,size;public int order,cursor,group;public bool launch;
            public List<int> cells;public Vector2 source;public Color color;
        }
        sealed class Flight
        {public Event origin;public int cell,slot;public bool landed;}
        readonly List<Event> events=new List<Event>();
        readonly List<Flight> flights=new List<Flight>();
        readonly Stack<int> free=new Stack<int>();
        int order,candidateCursor;
        float credit=1,budgetAt=-1;
        Material[] ownedMaterials;
        bool initialized;
        public int PendingCount
        {get {int n=0;foreach(var e in events)if(!e.launch)n+=e.cells.Count-e.cursor;return n;}}
        public int VisibleCount=>flights.Count;
        public void InitializeAfterUIBinding()
        {
            if(initialized)return;
            if(liquidSlots==null||landingSlots==null||liquidTemplate==null)throw new InvalidOperationException("Bind shimmer UI slots and material before initialization.");
            for(int i=0;i<liquidSlots.Length;i++)if(liquidSlots[i]==null)throw new InvalidOperationException("A shimmer UI slot is missing.");
            ownedMaterials=new Material[liquidSlots.Length];free.Clear();
            for(int i=0;i<liquidSlots.Length;i++){ownedMaterials[i]=new Material(liquidTemplate);liquidSlots[i].material=ownedMaterials[i];liquidSlots[i].gameObject.SetActive(false);free.Push(i);}
            initialized=true;
        }
        public void EnsureInitialized()=>InitializeAfterUIBinding();
        public void Schedule(List<int> targets,int count,int group,float at,float interval,int batch,Vector2 source,float size,Color color)
        {
            EnsureInitialized();
            for(int start=0;start<count;start+=batch)
            {
                var cells=targets.GetRange(start,Math.Min(batch,count-start));float launchAt=at+(start/batch)*interval;
                events.Add(new Event{at=launchAt,order=order++,launch=true,cells=cells,group=group,source=source,size=size,color=color});
                events.Add(new Event{at=launchAt+.3f,order=order++,cells=cells,group=group,source=source,size=size,color=color});
            }
            events.Sort((a,b)=>a.at==b.at?a.order.CompareTo(b.order):a.at.CompareTo(b.at));
        }
        public void Tick(float now,List<int> arrived,ref Vector2 source)
        {
            EnsureInitialized();
            foreach(var land in landingSlots)if(land.until>=0&&now>=land.until){foreach(var g in land.emitters)g.Stop();land.until=-1;}
            for(int i=flights.Count-1;i>=0;i--)if(now-flights[i].origin.at>=.44f)
            {liquidSlots[flights[i].slot].gameObject.SetActive(false);free.Push(flights[i].slot);flights.RemoveAt(i);}
            int consumed=0;var candidates=new List<Event>();
            while(events.Count>0&&consumed<256)
            {
                var e=events[0];if(e.at>now)break;int take=Math.Min(e.cells.Count-e.cursor,256-consumed);
                var cells=e.cells.GetRange(e.cursor,take);
                if(e.launch)
                {
                    if(now<e.at+.3f)candidates.Add(new Event{at=e.at,cells=cells,source=e.source,size=e.size,color=e.color,group=e.group});
                }
                else foreach(int i in cells){arrived.Add(i);source=e.source;}
                e.cursor+=take;consumed+=take;if(e.cursor==e.cells.Count)events.RemoveAt(0);
            }
            LaunchSamples(candidates,now);UpdateFlights(now);
        }
        void LaunchSamples(List<Event> candidates,float now)
        {
            if(candidates.Count==0||!gameObject.activeInHierarchy)return;
            if(budgetAt<0)budgetAt=now;credit=Mathf.Min(4,credit+Mathf.Max(now-budgetAt,0)*128);budgetAt=now;
            int budget=Math.Min(Mathf.FloorToInt(credit),64-flights.Count);if(budget<=0)return;
            int[] counts=new int[candidates.Count];int assigned=0,cursor=candidateCursor%candidates.Count,misses=0;
            while(assigned<budget&&misses<candidates.Count)
            {
                if(counts[cursor]<candidates[cursor].cells.Count){counts[cursor]++;assigned++;misses=0;}else misses++;
                cursor=(cursor+1)%candidates.Count;
            }
            candidateCursor++;credit-=assigned;
            for(int i=0;i<candidates.Count;i++)for(int j=0;j<counts[i];j++)
            {
                var e=candidates[i];int index=Math.Min(e.cells.Count-1,Mathf.FloorToInt((j+.5f)*e.cells.Count/counts[i]));int slot=free.Pop();
                liquidSlots[slot].material.SetColor("liquid_color",e.color);liquidSlots[slot].gameObject.SetActive(true);flights.Add(new Flight{origin=e,cell=e.cells[index],slot=slot});
            }
        }
        Vector2 Local(Vector2 screen,RectTransform layer)
        {GlitterUICoordinates.ScreenPointToLocalPointInRectangle(layer,screen,out var local);return local;}
        void UpdateFlights(float now)
        {
            foreach(var f in flights)
            {
                var image=liquidSlots[f.slot];var r=image.rectTransform;var layer=(RectTransform)r.parent;
                float elapsed=now-f.origin.at,t=Mathf.Clamp01(elapsed/.3f),ease=t*t*(3-2*t),motion=Mathf.Sin(t*Mathf.PI),settle=Mathf.Clamp01((elapsed-.3f)/.14f);
                Vector2 start=Local(f.origin.source,layer),target=Local(frame.ScreenCenter(f.cell),layer),bend=Vector2.up*Mathf.Min(54,Vector2.Distance(start,target)*.08f);
                Vector2 center=Vector2.Lerp(start,target,ease)+4*ease*(1-ease)*bend,tangent=target-start+4*(1-2*ease)*bend;
                float side=Mathf.Lerp(f.origin.size*.52f,frame.CellSize,ease);var proportions=new Vector2(1-.12f*motion,1+.32f*motion);
                if(elapsed>=.3f)
                {
                    if(!f.landed){f.landed=true;Landing(f.cell,f.origin.color,now);}
                    center=target;proportions=new Vector2(1,1-.12f*Mathf.Sin(settle*Mathf.PI));
                }
                r.sizeDelta=proportions*side;r.localPosition=new Vector3(center.x,center.y,0);
                float turn=Mathf.SmoothStep(0,1,Mathf.InverseLerp(.65f,1,t));r.localRotation=Quaternion.Euler(0,0,Mathf.LerpAngle(Mathf.Atan2(tangent.y,tangent.x)*Mathf.Rad2Deg+90,0,turn));
                image.material.SetFloat("tail",motion*.9f);image.material.SetFloat("settle",settle);
            }
        }
        void Landing(int cell,Color color,float now)
        {
            foreach(var slot in landingSlots)if(slot.until<0)
            {
                float duration=0;foreach(var graphic in slot.emitters)
                {graphic.color=color;graphic.Play(frame.ScreenCenter(cell),frame.BaseCell/96,cell,true);duration=Mathf.Max(duration,graphic.preset.lifetime);}
                slot.until=now+duration+.1f;break;
            }
        }
        public void Clear()
        {
            events.Clear();foreach(var f in flights){if(liquidSlots!=null&&f.slot<liquidSlots.Length&&liquidSlots[f.slot]!=null)liquidSlots[f.slot].gameObject.SetActive(false);free.Push(f.slot);}flights.Clear();
            if(landingSlots!=null)foreach(var slot in landingSlots){if(slot==null)continue;if(slot.emitters!=null)foreach(var graphic in slot.emitters)if(graphic!=null)graphic.Stop();slot.until=-1;}
            credit=1;budgetAt=-1;candidateCursor=order=0;
        }
        void OnDestroy()
        {
            if(ownedMaterials==null)return;
            foreach(var material in ownedMaterials)if(material!=null)
            {if(Application.isPlaying)Destroy(material);else DestroyImmediate(material);}
        }
    }
}
