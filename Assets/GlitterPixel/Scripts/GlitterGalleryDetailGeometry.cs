using System;
using System.Collections.Generic;
using UnityEngine;

namespace GlitterPixel
{
    // Original GalleryDetailEffect draw commands. Primitive slots are reused each frame.
    public sealed class GlitterGalleryDetailGeometry
    {
        [Serializable] public sealed class Command
        {
            public string type;public Vector2[] points=new Vector2[8];public Color[] colors=new Color[8];public int count;public int[] indices;
            public Vector2 a,b;public Color color;public float width;public bool aa;
        }
        static readonly int[] RayIndices={5,0,1,1,2,3,4,5,1,1,3,4};
        static readonly int[] StarIndices={7,0,1,1,2,3,3,4,5,5,6,7,7,1,3,3,5,7};
        static readonly double[] X={-375,-294,-205.5,-114,-30,63,151.5,235.5,310.5,381},Radius={12,8.25,6.75,10.5,7.5,13.5,8.25,10.5,7.5,6.75},Phase={.1,1.8,4.1,3.2,4.6,.9,2.7,5.9,5.4,3.8};
        readonly List<Command> pool=new List<Command>();
        public readonly List<Command> Commands=new List<Command>();
        Command Next(string type)
        {int index=Commands.Count;if(index==pool.Count)pool.Add(new Command());var command=pool[index];command.type=type;Commands.Add(command);return command;}
        static Vector2 Angle(double value)=>new Vector2(MathF.Cos((float)value),MathF.Sin((float)value));
        static float F(double value)=>(float)value;
        static double Smooth(double from,double to,double value){double t=Math.Max(0,Math.Min(1,(value-from)/(to-from)));return t*t*(3-2*t);}
        void Ray(Vector2 center,double angle,double width,double alpha)
        {
            var command=Next("polygon");command.count=6;command.indices=RayIndices;
            command.points[0]=center+Angle(angle-width*.44)*217.5f;command.points[1]=center+Angle(angle-width*.82)*630;command.points[2]=center+Angle(angle-width)*975;
            command.points[3]=center+Angle(angle+width)*975;command.points[4]=center+Angle(angle+width*.82)*630;command.points[5]=center+Angle(angle+width*.44)*217.5f;
            var inner=new Color(1,.74f,.25f,F(.13f*alpha));var middle=inner;middle.a=F(middle.a*.42);var transparent=inner;transparent.a=0;
            command.colors[0]=command.colors[5]=inner;command.colors[1]=command.colors[4]=middle;command.colors[2]=command.colors[3]=transparent;
        }
        void Line(Vector2 a,Vector2 b,Color color,float width)
        {var command=Next("line");command.a=a;command.b=b;command.color=color;command.width=width;command.aa=true;}
        void Star(Vector2 center,double radius,Color color,double rotation)
        {
            var glow=color;glow.a=F(glow.a*.38);Line(center-new Vector2(F(radius*1.55),0),center+new Vector2(F(radius*1.55),0),glow,1.8f);Line(center-new Vector2(0,F(radius*1.75)),center+new Vector2(0,F(radius*1.75)),glow,1.8f);
            var command=Next("polygon");command.count=8;command.indices=StarIndices;
            for(int i=0;i<8;i++){command.points[i]=center+Angle(rotation+i*Math.PI/4)*F(i%2==0?radius:radius*.24);command.colors[i]=color;}
        }
        public void Build(double elapsed,Vector2 center)
        {
            Commands.Clear();double rotation=elapsed*.105,alpha=.86+Math.Sin(elapsed*1.25)*.14;
            for(int i=0;i<20;i++)
            {double angle=2*Math.PI*i/20+rotation,width=2*Math.PI/20*(i%2==0?.29:.2);Ray(center,angle,width*1.34,alpha*(i%2==0?.34:.23));Ray(center,angle,width,alpha*(i%2==0?.72:.48));}
            for(int i=0;i<X.Length;i++)
            {
                double phase=Phase[i],wave=(Math.Sin(elapsed*2.7+phase)+1)*.5,visibility=Smooth(.34,1,wave);if(visibility<=.01)continue;
                double rise=elapsed*.22+phase/(2*Math.PI);rise-=Math.Floor(rise);var drift=new Vector2(F(Math.Sin(elapsed*.72+phase)*12),F(-405+(-885+405)*rise));double fade=Smooth(0,.12,rise)*(1-Smooth(.82,1,rise));
                var color=new Color(1,.97f,.78f,F(.95f*visibility*fade));Star(center+new Vector2(F(X[i]),0)+drift,Radius[i]*(.48+(1.12-.48)*visibility),color,elapsed*.18+phase);
            }
        }
    }
}
