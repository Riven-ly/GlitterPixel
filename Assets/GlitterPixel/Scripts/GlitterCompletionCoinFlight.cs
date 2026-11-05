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
        public GlitterApp app;
        public Texture2D coinSheet;
        public RectTransform source;
        public GlitterCompletionCoinBalance target;
        public GlitterRibbonParticleGraphic[] arrivals=Array.Empty<GlitterRibbonParticleGraphic>();
        public float coinSize=64;
        public event Action<int> Arrived;
        public override Texture mainTexture=>coinSheet;
        public bool Running {get;private set;}
        public double Elapsed {get;private set;}
        public IReadOnlyList<GlitterCompletionCoin> Coins=>coins;
        public int SentCount {get;private set;}
        public int AliveParticles {get{int count=0;foreach(var emitter in arrivals)count+=emitter.AliveCount;return count;}}
        readonly List<GlitterCompletionCoin> coins=new List<GlitterCompletionCoin>();
        static readonly Vector2[] Offsets={new Vector2(-24,10),new Vector2(0,14),new Vector2(24,10),new Vector2(-32,-6),new Vector2(-9,-4),new Vector2(15,-5),new Vector2(33,-7),new Vector2(-20,-20),new Vector2(3,-22),new Vector2(23,-23)};
        public float Unit {get{var size=((RectTransform)app.canvas.transform).rect.size;return Mathf.Min(size.x/720,size.y/1280);}}
        public Vector2 Origin=>app.DesignPoint(RectTransformUtility.WorldToScreenPoint(null,source.TransformPoint(source.rect.center)));
        public void Play(int amount)
        {
            Stop();int count=Math.Min(10,Math.Max(1,amount));for(int i=0;i<count;i++)coins.Add(new GlitterCompletionCoin{birth=i*.008,launch=.4+(count-1-i)*.065,offset=Offsets[i],frameOffset=UnityEngine.Random.Range(0,20),amount=(int)Math.Floor((double)amount*(i+1)/count)-(int)Math.Floor((double)amount*i/count)});
            Running=true;app.PlaySound("assets/audio/sfx/palette_tick2",.63f);SetVerticesDirty();
        }
        public void Stop(){Running=false;Elapsed=0;SentCount=0;coins.Clear();foreach(var emitter in arrivals)emitter.Stop();SetVerticesDirty();}
        protected override void OnDisable(){Stop();base.OnDisable();}
        void Update()
        {
            if(Running)
            {
                Elapsed+=Time.unscaledDeltaTime;
                for(int i=coins.Count-1;i>=0;i--)
                {
                    var coin=coins[i];if(coin.sent||Elapsed<coin.launch+.42)continue;coin.sent=true;SentCount++;arrivals[i].Play(target.CoinCenter,Unit,false);
                    if(app.CompletionForeground&&target.gameObject.activeInHierarchy)app.VibrateCompletionCoinArrival();Arrived?.Invoke(coin.amount);
                }
                SetVerticesDirty();if(Elapsed>=.4+.42+(coins.Count-1)*.065)Running=false;
            }
            foreach(var emitter in arrivals)if(emitter.AliveCount>0)emitter.Tick(Time.unscaledDeltaTime);
        }
        public GlitterCompletionCoinPose[] Poses()
        {
            var result=new List<GlitterCompletionCoinPose>();if(!Running)return result.ToArray();float u=Unit;Vector2 origin=Origin,destination=target.CoinCenter;
            for(int i=0;i<coins.Count;i++)
            {
                var coin=coins[i];double age=Elapsed-coin.birth;if(age<0||coin.sent)continue;Vector2 settled=origin+coin.offset*u;float phase=Mathf.Clamp01((float)(age/.16));Vector2 center=settled+new Vector2(0,-18*u*(1-phase)*(1-phase));float travel=Mathf.Clamp01((float)((Elapsed-coin.launch)/.42));
                if(travel>0){float t=travel*travel;var control=new Vector2(settled.x-110*u,Mathf.Lerp(settled.y,destination.y,.3f));center=settled*(1-t)*(1-t)+control*2*(1-t)*t+destination*t*t;}
                float grow=Mathf.Clamp01((float)(age/.12));grow=grow*grow*(3-2*grow);float diameter=coinSize*u*Mathf.Lerp(.5f,1,grow)*Mathf.Lerp(1,.85f,travel);int frame=(coin.frameOffset+(int)Math.Floor(age*20))%20;
                result.Add(new GlitterCompletionCoinPose{index=i,frame=frame,center=center,size=Vector2.one*128*(diameter/75),age=age,travel=travel});
            }
            return result.ToArray();
        }
        Vector2 Local(Vector2 point)
        {var canvas=(RectTransform)app.canvas.transform;return rectTransform.InverseTransformPoint(canvas.TransformPoint(new Vector2(canvas.rect.xMin+point.x,canvas.rect.yMax-point.y)));}
        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();if(!Running)return;foreach(var pose in Poses())
            {
                int n=vh.currentVertCount,column=pose.frame%5,row=pose.frame/5;float left=column/5f,right=(column+1)/5f,top=1-row/4f,bottom=1-(row+1)/4f;Vector2 half=pose.size*.5f;
                vh.AddVert(Local(pose.center-half),Color.white,new Vector2(left,top));vh.AddVert(Local(pose.center+new Vector2(half.x,-half.y)),Color.white,new Vector2(right,top));vh.AddVert(Local(pose.center+half),Color.white,new Vector2(right,bottom));vh.AddVert(Local(pose.center+new Vector2(-half.x,half.y)),Color.white,new Vector2(left,bottom));vh.AddTriangle(n,n+1,n+2);vh.AddTriangle(n,n+2,n+3);
            }
        }
    }
}
