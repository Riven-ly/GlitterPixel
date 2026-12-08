using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace GlitterPixel
{
    public sealed class GlitterStageProgress : MonoBehaviour
    {
        public RectTransform layoutSpace;
        public Image track,fill,feedbackImage;
        public RectTransform badgeGem;
        public Image[] nodes,dividers;
        public Sprite[] locked,reached,feedback;
        public Text caption;
        public event Action<int> MilestoneReached;
        public float Progress {get;private set;}
        public float Displayed {get;private set;}
        public int ReachedMask {get;private set;}
        public int LitMask {get;private set;}
        public int DeferredMask {get;private set;}
        public bool Animating {get;private set;}
        public bool Processing {get;private set;}
        public float[] Pulses {get;}=new float[3];
        const float FeedbackSeconds = 1.45f;
        const float BadgePulseSeconds = .65f;
        readonly Queue<int> pendingFeedback = new Queue<int>();
        float from,age,duration=.42f;int feedbackIndex=-1;
        float feedbackRemaining;
        bool rendering;
        static readonly Rect[] Ink={new Rect(12,13.5f,49.5f,40.5f),new Rect(18,0,46.5f,48),new Rect(19.5f,9,55.5f,43.5f)};
        static readonly float[] Milestones={.3f,.6f,.9f};
        public void SetProgress(float value,bool animate=true,float seconds=.42f)
        {
            value=Mathf.Clamp01(value);
            if(!animate)
            {
                Progress=Displayed=value;ReachedMask=DeferredMask=0;Array.Clear(Pulses,0,3);feedbackIndex=-1;Animating=Processing=false;
                pendingFeedback.Clear();feedbackRemaining=0;
                for(int i=0;i<3;i++)if(value>=Milestones[i])ReachedMask|=1<<i;LitMask=ReachedMask;Render();return;
            }
            if(Progress==value||Mathf.Abs(Progress-value)<.00001f)return;
            Progress=value;from=Displayed;age=0;duration=Mathf.Max(seconds,.001f);Animating=Processing=true;
        }
        public void Defer(int index){DeferredMask|=1<<index;}
        public void Reveal(int index,bool animate=true)
        {
            int bit=1<<index;if((ReachedMask&bit)==0)return;DeferredMask&=~bit;if((LitMask&bit)!=0)return;LitMask|=bit;
            if(animate){Pulses[index]=BadgePulseSeconds;Processing=true;}Render();
        }
        public void CompleteFlight(int index){if((DeferredMask&(1<<index))!=0)Reveal(index);}
        public void SettleFlights(){LitMask|=DeferredMask;DeferredMask=0;Render();}
        public void Tick(float delta)
        {
            if(!Processing)return;
            if (feedbackIndex >= 0)
            {
                feedbackRemaining -= delta;
                if (feedbackRemaining <= 0)
                {
                    feedbackIndex = pendingFeedback.Count > 0 ? pendingFeedback.Dequeue() : -1;
                    feedbackRemaining = feedbackIndex >= 0 ? FeedbackSeconds : 0;
                }
            }
            if(Animating){age+=delta;float t=Mathf.Min(age/duration,1);Displayed=Mathf.LerpUnclamped(from,Progress,1-Mathf.Pow(1-t,3));Animating=t<1;}
            bool active=Animating;
            for(int i=0;i<3;i++)
            {
                int bit=1<<i;
                if(Displayed>=Milestones[i]&&(ReachedMask&bit)==0)
                {
                    ReachedMask|=bit;
                    if (feedbackIndex < 0)
                    {
                        feedbackIndex = i;
                        feedbackRemaining = FeedbackSeconds;
                    }
                    else pendingFeedback.Enqueue(i);
                    MilestoneReached?.Invoke(i);
                    if((DeferredMask&bit)==0)Reveal(i);
                }
                Pulses[i]=Mathf.Max(0,Pulses[i]-delta);
                active|=Pulses[i]>0;
            }
            Processing=active||feedbackIndex>=0;
            Render();
        }
        float Unit
        {
            get
            {
                return layoutSpace!=null?Mathf.Min(layoutSpace.rect.width/1080,layoutSpace.rect.height/1920):1;
            }
        }
        public Vector2 MilestoneScreen(int index)
        {
            if(badgeGem)return GlitterUICoordinates.WorldToScreenPoint(badgeGem,badgeGem.TransformPoint(badgeGem.rect.center));
            var rect=(RectTransform)transform;float u=Unit,width=Mathf.Max(rect.rect.width-42*u,1);
            var point=new Vector2(rect.rect.xMin+21*u+width*Milestones[index],rect.rect.yMax-(58.125f-Ink[index].height*.5f)*u);return GlitterUICoordinates.WorldToScreenPoint(rect,rect.TransformPoint(point));
        }
        public bool ContainsScreenPoint(Vector2 point)
        {
            if(!gameObject.activeInHierarchy)return false;
            var rect=(RectTransform)transform;
            if(!GlitterUICoordinates.ScreenPointToLocalPointInRectangle(rect,point,out Vector2 local))return false;
            if(badgeGem)return rect.rect.Contains(local);
            float u=Unit;return new Rect(rect.rect.xMin+3*u,rect.rect.yMax-141*u,Mathf.Max(rect.rect.width-6*u,1),126*u).Contains(local);
        }
        void OnRectTransformDimensionsChange()=>Render();
        static void RectAt(RectTransform rect,Vector2 position,Vector2 size)
        {GlitterUILayout.SetRect(rect,new Rect(position,size));}
        public void Render()
        {
            // Rect changes can settle ribbon flights and request another render synchronously.
            if(rendering||layoutSpace==null||!layoutSpace.gameObject.activeInHierarchy||track==null||fill==null||feedbackImage==null||caption==null||
               nodes==null||nodes.Length<3||dividers==null||dividers.Length<3||locked==null||locked.Length<3||reached==null||reached.Length<3||feedback==null||feedback.Length<3)return;
            for(int i=0;i<3;i++)if(nodes[i]==null||dividers[i]==null)return;
            rendering=true;
            try
            {
            caption.text=Mathf.FloorToInt(Displayed*100+.00001f)+"%";
            float u=Unit;
            RenderFeedback();
            if(badgeGem)
            {
                float phase=Mathf.Max(Pulses[0],Mathf.Max(Pulses[1],Pulses[2]))/BadgePulseSeconds;
                badgeGem.localScale=Vector3.one*(phase>0?1+Mathf.Sin((1-phase)*Mathf.PI)*.18f:1);
                return;
            }
            float progressWidth=Mathf.Max(((RectTransform)transform).rect.width,1);
            float width=Mathf.Max(((RectTransform)transform).rect.width-42*u,1);RectAt(track.rectTransform,new Vector2(21,57)*u,new Vector2(width,45*u));RectAt(fill.rectTransform,new Vector2(21,57)*u,new Vector2(width,45*u));fill.fillAmount=Displayed;
            for(int i=0;i<3;i++)
            {
                float phase=Pulses[i]/BadgePulseSeconds,k=phase>0?1+Mathf.Sin((1-phase)*Mathf.PI)*.18f:1;nodes[i].sprite=(LitMask&(1<<i))!=0?reached[i]:locked[i];
                Vector2 anchor=new Vector2(21*u+width*Milestones[i],58.125f*u),inkAnchor=new Vector2(Ink[i].center.x,Ink[i].yMax)*u*k;RectAt(nodes[i].rectTransform,anchor-inkAnchor,new Vector2(75,54)*u*k);
                RectAt(dividers[i].rectTransform,new Vector2(anchor.x-1.5f*u,63*u),new Vector2(3,33)*u);
            }
            int fontSize=Mathf.Max(18,Mathf.RoundToInt(37.5f*u));caption.fontSize=fontSize;RectAt(caption.rectTransform,new Vector2(0,132*u-fontSize*1.1f),new Vector2(progressWidth,fontSize*1.5f));var outline=caption.GetComponent<GlitterTextOutline>();if(outline!=null)outline.radius=Mathf.Max(1,Mathf.RoundToInt(6*u));
            }
            finally{rendering=false;}
        }
        void RenderFeedback()
        {
            bool show=feedbackIndex>=0;
            feedbackImage.gameObject.SetActive(show);
            if(!show)return;

            float entrance = Mathf.Clamp01((FeedbackSeconds - feedbackRemaining) / .22f);
            float scale = Mathf.Lerp(.72f, 1f, entrance) + .18f * Mathf.Sin(entrance * Mathf.PI);
            feedbackImage.sprite = feedback[feedbackIndex];
            feedbackImage.rectTransform.localScale = Vector3.one * scale;
            feedbackImage.color = new Color(1, 1, 1, Mathf.Clamp01(feedbackRemaining / .28f));
        }
    }
}
