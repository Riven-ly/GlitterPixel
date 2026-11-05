using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace GlitterPixel
{
    [Serializable] public sealed class GlitterCompletionCoin
    {public double birth,launch;public Vector2 offset;public int frameOffset,amount;public bool sent;}
    [Serializable] public sealed class GlitterCompletionCoinPose
    {public int index,frame;public Vector2 center,size;public double age;public float travel;}

    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class GlitterCompletionCoinFlight : MaskableGraphic
    {
        [SerializeField] Texture2D coinSheet;
        [SerializeField] GlitterRibbonParticleGraphic[] arrivals=Array.Empty<GlitterRibbonParticleGraphic>();
        [SerializeField] float coinSize=96;
        public event Action<int> Arrived;
        public event Action Finished;
        public event Action<string,float> SoundRequested;
        public override Texture mainTexture=>coinSheet;
        public bool Running {get;private set;}
        public double Elapsed {get;private set;}
        public IReadOnlyList<GlitterCompletionCoin> Coins=>coins;
        public int SentCount {get;private set;}
        public int AliveParticles {get{int count=0;foreach(var emitter in arrivals)if(emitter)count+=emitter.AliveCount;return count;}}
        readonly List<GlitterCompletionCoin> coins=new List<GlitterCompletionCoin>();
        static readonly Vector2[] Offsets={new Vector2(-36,15),new Vector2(0,21),new Vector2(36,15),new Vector2(-48,-9),new Vector2(-13.5f,-6),new Vector2(22.5f,-7.5f),new Vector2(49.5f,-10.5f),new Vector2(-30,-30),new Vector2(4.5f,-33),new Vector2(34.5f,-34.5f)};
        Vector2 screenFrom,screenTo;
        bool finished;
        int generation;
        public float Unit=>GlitterPanelGeometry.Unit(rectTransform);
        public Vector2 Origin=>GlitterPanelGeometry.Point(rectTransform,screenFrom);
        public Vector2 Destination=>GlitterPanelGeometry.Point(rectTransform,screenTo);

        public void Play(int amount,Vector2 fromScreen,Vector2 toScreen)
        {
            Stop();screenFrom=fromScreen;screenTo=toScreen;
            if(amount<=0){finished=true;Finished?.Invoke();return;}
            int count=Math.Min(10,amount);
            for(int i=0;i<count;i++)coins.Add(new GlitterCompletionCoin{birth=i*.008,launch=.4+(count-1-i)*.065,offset=Offsets[i],frameOffset=UnityEngine.Random.Range(0,20),amount=(int)Math.Floor((double)amount*(i+1)/count)-(int)Math.Floor((double)amount*i/count)});
            Running=true;finished=false;SoundRequested?.Invoke("assets/audio/sfx/palette_tick2",.63f);SetVerticesDirty();
        }
        public void UpdateDestination(Vector2 screen)=>screenTo=screen;
        public void UpdateAnchors(Vector2 from,Vector2 to){screenFrom=from;screenTo=to;}
        public void Stop()
        {
            generation++;Running=false;finished=false;Elapsed=0;SentCount=0;coins.Clear();
            if(arrivals!=null)foreach(var emitter in arrivals)if(emitter)emitter.Stop();
            SetVerticesDirty();
        }
        protected override void OnDisable(){Stop();base.OnDisable();}
        void Update()=>Tick(Time.unscaledDeltaTime);
        public void Tick(float delta)
        {
            int currentGeneration=generation;
            if(Running)
            {
                Elapsed+=Mathf.Max(0,delta);
                for(int i=coins.Count-1;i>=0;i--)
                {
                    var coin=coins[i];if(coin.sent||Elapsed<coin.launch+.42)continue;
                    coin.sent=true;SentCount++;
                    if(i<arrivals.Length&&arrivals[i])arrivals[i].Play(Destination,Unit,false);
                    Arrived?.Invoke(coin.amount);
                    if(currentGeneration!=generation)return;
                }
                SetVerticesDirty();
                if(Elapsed>=.4+.42+(coins.Count-1)*.065)
                {
                    Running=false;
                }
            }
            if(arrivals!=null)foreach(var emitter in arrivals)if(emitter&&emitter.AliveCount>0)emitter.Tick(Mathf.Max(0,delta));
            if(!Running&&!finished&&coins.Count>0&&AliveParticles==0){finished=true;Finished?.Invoke();}
        }
        public GlitterCompletionCoinPose[] Poses()
        {
            var result=new List<GlitterCompletionCoinPose>();if(!Running)return result.ToArray();
            float u=Unit;Vector2 origin=Origin,destination=Destination;
            for(int i=0;i<coins.Count;i++)
            {
                var coin=coins[i];double age=Elapsed-coin.birth;if(age<0||coin.sent)continue;
                Vector2 settled=origin+coin.offset*u;float phase=Mathf.Clamp01((float)(age/.16));
                Vector2 center=settled+new Vector2(0,-27*u*(1-phase)*(1-phase));float travel=Mathf.Clamp01((float)((Elapsed-coin.launch)/.42));
                if(travel>0){float t=travel*travel;var control=new Vector2(settled.x-165*u,Mathf.Lerp(settled.y,destination.y,.3f));center=settled*(1-t)*(1-t)+control*2*(1-t)*t+destination*t*t;}
                float grow=Mathf.Clamp01((float)(age/.12));grow=grow*grow*(3-2*grow);
                float diameter=coinSize*u*Mathf.Lerp(.5f,1,grow)*Mathf.Lerp(1,.85f,travel);int frame=(coin.frameOffset+(int)Math.Floor(age*20))%20;
                result.Add(new GlitterCompletionCoinPose{index=i,frame=frame,center=center,size=Vector2.one*128*(diameter/75),age=age,travel=travel});
            }
            return result.ToArray();
        }
        Vector2 Local(Vector2 point)=>new Vector2(rectTransform.rect.xMin+point.x,rectTransform.rect.yMax-point.y);
        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();if(!Running)return;
            foreach(var pose in Poses())
            {
                int n=vh.currentVertCount,column=pose.frame%5,row=pose.frame/5;
                float left=column/5f,right=(column+1)/5f,top=1-row/4f,bottom=1-(row+1)/4f;Vector2 half=pose.size*.5f;
                vh.AddVert(Local(pose.center-half),Color.white,new Vector2(left,top));
                vh.AddVert(Local(pose.center+new Vector2(half.x,-half.y)),Color.white,new Vector2(right,top));
                vh.AddVert(Local(pose.center+half),Color.white,new Vector2(right,bottom));
                vh.AddVert(Local(pose.center+new Vector2(-half.x,half.y)),Color.white,new Vector2(left,bottom));
                vh.AddTriangle(n,n+1,n+2);vh.AddTriangle(n,n+2,n+3);
            }
        }
    }
}
