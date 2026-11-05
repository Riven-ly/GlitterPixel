using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace GlitterPixel
{
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class GlitterCompletionFireworks : MaskableGraphic
    {
        sealed class Ray {public Vector2 center;public float angle,age,life,length;public Color color;}
        sealed class Piece {public Vector2 position,velocity;public float age,life,rotation,angular,size;public Color color;}
        sealed class Star {public Vector2 center;public float age,life,radius;public Color color;}
        readonly List<Ray> rays=new List<Ray>();readonly List<Piece> pieces=new List<Piece>();readonly List<Star> stars=new List<Star>();
        readonly System.Random random=new System.Random();
        static readonly float[] BurstTimes={0,.28f,.58f,.92f,1.3f,1.72f};
        static readonly Vector2[] Offsets={new Vector2(-208,-62),new Vector2(208,-82),new Vector2(-115,-210),new Vector2(135,-190),new Vector2(-235,105),new Vector2(225,130)};
        static readonly Color[] Colors={new Color32(255,139,12,255),new Color32(255,65,132,255),new Color32(76,211,201,255),new Color32(255,207,42,255),new Color32(150,91,220,255),new Color32(120,223,64,255)};
        Vector2 origin;double started;float accumulator;int spawned;
        public bool Playing {get;private set;}
        public double Elapsed=>Now-started;
        public int BurstCount=>spawned;
        public int ConfettiCount=>pieces.Count;
        static double Now=>Math.Floor(Time.realtimeSinceStartupAsDouble*1000)/1000;
        float Range(float min,float max)=>(float)(min+(max-min)*random.NextDouble());
        public void Play(Vector2 sourceScreen)
        {
            RectTransformUtility.ScreenPointToLocalPointInRectangle(rectTransform,sourceScreen,null,out var local);origin=new Vector2(local.x-rectTransform.rect.xMin,rectTransform.rect.yMax-local.y);rays.Clear();pieces.Clear();stars.Clear();accumulator=0;spawned=0;started=Now;Playing=true;SpawnDue(0);gameObject.SetActive(true);SetVerticesDirty();
        }
        public void Stop(){Playing=false;rays.Clear();pieces.Clear();stars.Clear();gameObject.SetActive(false);SetVerticesDirty();}
        void SpawnDue(float elapsed)
        {
            while(spawned<BurstTimes.Length&&elapsed>=BurstTimes[spawned])
            {
                int index=spawned;Vector2 center=origin+Offsets[index];
                for(int i=0;i<24;i++)rays.Add(new Ray{center=center,angle=2*Mathf.PI*i/24+index*.31f,age=0,life=.56f,length=28+(i*17+index*11)%25,color=Colors[(i+index)%6]});
                for(int i=0;i<10;i++){float angle=2*Mathf.PI*i/10+index*.47f,distance=34+i%3*15;stars.Add(new Star{center=center+new Vector2(Mathf.Cos(angle),Mathf.Sin(angle))*distance,age=0,life=.72f+i%2*.13f,color=Colors[(i*2+index)%6],radius=6+i%3*2});}
                spawned++;
            }
        }
        void SpawnPiece()
        {pieces.Add(new Piece{position=origin+new Vector2(Range(-285,285),Range(-295,-95)),velocity=new Vector2(Range(-78,78),Range(-125,-45)),age=0,life=Range(1.35f,2.1f),color=Colors[random.Next(0,6)],rotation=Range(-Mathf.PI,Mathf.PI),angular=Range(-8,8),size=Range(6,11)});}
        void Update()
        {
            if(!Playing)return;float delta=Time.unscaledDeltaTime,elapsed=(float)Elapsed;SpawnDue(elapsed);
            if(elapsed<1.65f){accumulator+=delta*82;while(accumulator>=1){SpawnPiece();accumulator--;}}
            foreach(var ray in rays)ray.age+=delta;foreach(var piece in pieces){piece.velocity.y+=330*delta;piece.position+=piece.velocity*delta;piece.age+=delta;piece.rotation+=piece.angular*delta;}foreach(var star in stars)star.age+=delta;
            SetVerticesDirty();if(elapsed>=3.15f)Stop();
        }
        static float Smooth(float first,float last,float value){float t=Mathf.Clamp01((value-first)/(last-first));return t*t*(3-2*t);}
        Vector2 Local(Vector2 p)=>new Vector2(rectTransform.rect.xMin+p.x,rectTransform.rect.yMax-p.y);
        void Quad(VertexHelper vh,Vector2 a,Vector2 b,Vector2 c,Vector2 d,Color color)
        {int n=vh.currentVertCount;vh.AddVert(Local(a),color,Vector2.zero);vh.AddVert(Local(b),color,Vector2.zero);vh.AddVert(Local(c),color,Vector2.zero);vh.AddVert(Local(d),color,Vector2.zero);vh.AddTriangle(n,n+1,n+2);vh.AddTriangle(n,n+2,n+3);}
        void Line(VertexHelper vh,Vector2 a,Vector2 b,float width,Color color)
        {
            var tangent=(b-a).normalized;var normal=new Vector2(tangent.y,-tangent.x);float half=width*.5f;float[] offsets={-half-.5f,-half,half,half+.5f};int n=vh.currentVertCount;
            for(int i=0;i<4;i++){var c=color;if(i==0||i==3)c.a=0;vh.AddVert(Local(a+normal*offsets[i]),c,Vector2.zero);vh.AddVert(Local(b+normal*offsets[i]),c,Vector2.zero);}
            for(int i=0;i<3;i++){int p=n+i*2;vh.AddTriangle(p,p+1,p+2);vh.AddTriangle(p+2,p+1,p+3);}
        }
        void Circle(VertexHelper vh,Vector2 center,float radius,Color color)
        {
            int n=vh.currentVertCount;vh.AddVert(Local(center),color,Vector2.zero);for(int i=0;i<=24;i++){float t=i*2*Mathf.PI/24;vh.AddVert(Local(center+new Vector2(Mathf.Cos(t),Mathf.Sin(t))*radius),color,Vector2.zero);if(i>0)vh.AddTriangle(n,n+i,n+i+1);}
        }
        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();if(!Playing)return;
            foreach(var ray in rays)
            {
                float t=ray.age/ray.life;if(t>=1)continue;var direction=new Vector2(Mathf.Cos(ray.angle),Mathf.Sin(ray.angle));var center=ray.center+direction*(12+26*Smooth(0,.52f,t));var color=ray.color;color.a=1-Smooth(.62f,1,t);Line(vh,center,center+direction*ray.length*Mathf.Sin(t*Mathf.PI),3.2f,color);
            }
            foreach(var piece in pieces)
            {
                float t=piece.age/piece.life;if(t>=1)continue;var color=piece.color;color.a=1-Smooth(.72f,1,t);float half=piece.size*.5f;var axis=new Vector2(Mathf.Cos(piece.rotation),Mathf.Sin(piece.rotation));var side=new Vector2(axis.y,-axis.x)*Mathf.Max(1.6f,half*.42f);var along=axis*half;var c=piece.position;Quad(vh,c-along-side,c+along-side,c+along+side,c-along+side,color);
            }
            foreach(var star in stars)
            {
                float t=star.age/star.life;if(t>=1)continue;float pulse=Mathf.Sin(t*Mathf.PI),radius=star.radius*pulse;if(radius<=.5f)continue;var color=star.color;color.a=pulse;var c=star.center;float diagonal=radius*.55f;
                Line(vh,c+new Vector2(0,-radius),c+new Vector2(0,radius),2.2f,color);Line(vh,c+new Vector2(-radius,0),c+new Vector2(radius,0),2.2f,color);Line(vh,c+new Vector2(-diagonal,-diagonal),c+new Vector2(diagonal,diagonal),1.4f,color);Line(vh,c+new Vector2(diagonal,-diagonal),c+new Vector2(-diagonal,diagonal),1.4f,color);Circle(vh,c,1.5f,color);
            }
        }
    }
}
