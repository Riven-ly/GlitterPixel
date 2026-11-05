using System;
using UnityEngine;
using UnityEngine.UI;

namespace GlitterPixel
{
    public sealed class GlitterStageProgress : MonoBehaviour
    {
        public GlitterApp app;
        public Image track,fill,feedbackImage;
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
        float from,age,duration=.42f;int feedbackIndex=-1;
        bool rendering;
        static readonly Rect[] Ink={new Rect(8,9,33,27),new Rect(12,0,31,32),new Rect(13,6,37,29)};
        static readonly float[] Milestones={.3f,.6f,.9f};
        public void SetProgress(float value,bool animate=true,float seconds=.42f)
        {
            value=Mathf.Clamp01(value);
            if(!animate)
            {
                Progress=Displayed=value;ReachedMask=DeferredMask=0;Array.Clear(Pulses,0,3);feedbackIndex=-1;Animating=Processing=false;
                for(int i=0;i<3;i++)if(value>=Milestones[i])ReachedMask|=1<<i;LitMask=ReachedMask;Render();return;
            }
            if(Progress==value||Mathf.Abs(Progress-value)<.00001f)return;
            Progress=value;from=Displayed;age=0;duration=Mathf.Max(seconds,.001f);Animating=Processing=true;
        }
        public void Defer(int index){DeferredMask|=1<<index;}
        public void Reveal(int index,bool animate=true)
        {
            int bit=1<<index;if((ReachedMask&bit)==0)return;DeferredMask&=~bit;if((LitMask&bit)!=0)return;LitMask|=bit;
            if(animate){Pulses[index]=.65f;feedbackIndex=index;Processing=true;}Render();
        }
        public void CompleteFlight(int index){if((DeferredMask&(1<<index))!=0)Reveal(index);}
        public void SettleFlights(){LitMask|=DeferredMask;DeferredMask=0;Render();}
        public void Tick(float delta)
        {
            if(!Processing)return;
            if(Animating){age+=delta;float t=Mathf.Min(age/duration,1);Displayed=Mathf.LerpUnclamped(from,Progress,1-Mathf.Pow(1-t,3));Animating=t<1;}
            bool active=Animating;
            for(int i=0;i<3;i++)
            {
                int bit=1<<i;if(Displayed>=Milestones[i]&&(ReachedMask&bit)==0){ReachedMask|=bit;MilestoneReached?.Invoke(i);if((DeferredMask&bit)==0)Reveal(i);}
                Pulses[i]=Mathf.Max(0,Pulses[i]-delta);
                active|=Pulses[i]>0;
            }
            Processing=active;
            Render();
        }
        float Unit
        {
            get
            {
                var canvas=GetComponentInParent<Canvas>(true);
                var rect=canvas!=null?canvas.transform as RectTransform:null;
                return rect!=null?Mathf.Min(rect.rect.width/720,rect.rect.height/1280):1;
            }
        }
        public Vector2 MilestoneScreen(int index)
        {
            var rect=(RectTransform)transform;float u=Unit,width=Mathf.Max(rect.rect.width-28*u,1);
            var point=new Vector2(rect.rect.xMin+14*u+width*Milestones[index],rect.rect.yMax-(38.75f-Ink[index].height*.5f)*u);return RectTransformUtility.WorldToScreenPoint(null,rect.TransformPoint(point));
        }
        public bool ContainsScreenPoint(Vector2 point)
        {
            if(!gameObject.activeInHierarchy)return false;var rect=(RectTransform)transform;RectTransformUtility.ScreenPointToLocalPointInRectangle(rect,point,null,out Vector2 local);float u=Unit;return new Rect(rect.rect.xMin+2*u,rect.rect.yMax-94*u,Mathf.Max(rect.rect.width-4*u,1),84*u).Contains(local);
        }
        static void RectAt(RectTransform rect,Vector2 position,Vector2 size)
        {rect.sizeDelta=size;rect.anchoredPosition=new Vector2(position.x,-position.y);}
        public void Render()
        {
            // Rect changes can settle ribbon flights and request another render synchronously.
            if(rendering||app==null||app.canvas==null||!app.canvas.isActiveAndEnabled||track==null||fill==null||feedbackImage==null||caption==null||
               nodes==null||nodes.Length<3||dividers==null||dividers.Length<3||locked==null||locked.Length<3||reached==null||reached.Length<3||feedback==null||feedback.Length<3)return;
            for(int i=0;i<3;i++)if(nodes[i]==null||dividers[i]==null)return;
            rendering=true;
            try
            {
            var canvasRect=(RectTransform)app.canvas.transform;float unit=Mathf.Min(canvasRect.rect.width/720,canvasRect.rect.height/1280);Rect safe=Screen.safeArea;Vector2 safeTop=app.DesignPoint(new Vector2(safe.xMin,safe.yMax)),safeBottom=app.DesignPoint(new Vector2(safe.xMax,safe.yMin));float center=(safeTop.x+safeBottom.x)*.5f;
            float progressWidth=Mathf.Min(Mathf.Clamp((safeBottom.x-safeTop.x-320*unit)*.75f,1,276*unit),Mathf.Max(2*Mathf.Min(center-safeTop.x-116*unit,safeBottom.x-204*unit-center),1));RectAt((RectTransform)transform,new Vector2(center-progressWidth*.5f,safeTop.y),new Vector2(progressWidth,102*unit));
            float u=Unit,width=Mathf.Max(((RectTransform)transform).rect.width-28*u,1);RectAt(track.rectTransform,new Vector2(14,38)*u,new Vector2(width,30*u));RectAt(fill.rectTransform,new Vector2(14,38)*u,new Vector2(width,30*u));fill.fillAmount=Displayed;
            for(int i=0;i<3;i++)
            {
                float phase=Pulses[i]/.65f,k=phase>0?1+Mathf.Sin((1-phase)*Mathf.PI)*.18f:1;nodes[i].sprite=(LitMask&(1<<i))!=0?reached[i]:locked[i];
                Vector2 anchor=new Vector2(14*u+width*Milestones[i],38.75f*u),inkAnchor=new Vector2(Ink[i].center.x,Ink[i].yMax)*u*k;RectAt(nodes[i].rectTransform,anchor-inkAnchor,new Vector2(50,36)*u*k);
                RectAt(dividers[i].rectTransform,new Vector2(anchor.x-u,42*u),new Vector2(2,22)*u);
            }
            bool show=feedbackIndex>=0&&Pulses[feedbackIndex]>0;feedbackImage.gameObject.SetActive(show);
            if(show)
            {
                float phase=Pulses[feedbackIndex]/.65f;Vector2 size=new Vector2(208,144)*u*.7f*(.9f+Mathf.Sin((1-phase)*Mathf.PI)*.1f),anchor=new Vector2(((RectTransform)transform).rect.width*.5f,(145-(1-phase)*22)*u);feedbackImage.sprite=feedback[feedbackIndex];feedbackImage.color=new Color(1,1,1,Mathf.Min(phase*4,1));RectAt(feedbackImage.rectTransform,anchor-size*.5f,size);
            }
            caption.text=Mathf.FloorToInt(Displayed*100+.00001f)+"%";
            int fontSize=Mathf.Max(12,Mathf.RoundToInt(25*u));caption.fontSize=fontSize;RectAt(caption.rectTransform,new Vector2(0,88*u-fontSize*1.1f),new Vector2(progressWidth,fontSize*1.5f));var outline=caption.GetComponent<GlitterTextOutline>();if(outline!=null)outline.radius=Mathf.Max(1,Mathf.RoundToInt(4*u));
            }
            finally{rendering=false;}
        }
    }
}
