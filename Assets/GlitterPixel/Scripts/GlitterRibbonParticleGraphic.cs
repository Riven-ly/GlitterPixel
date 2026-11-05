using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace GlitterPixel
{
    [Serializable] public sealed class GlitterRibbonEmitterPreset : GlitterParticlePreset
    {public bool localCoords,fractionalDelta;public int fixedFps,drawOrder;public float speedScale=1;}
    [Serializable] public sealed class GlitterRibbonParticleEffect {public string id;public GlitterRibbonEmitterPreset[] emitters;}
    [Serializable] public sealed class GlitterRibbonParticleCatalog {public GlitterRibbonParticleEffect[] effects;}

    // CPUParticles2D 4.7 equations, limited to properties used by progress and coin-arrival effects.
    // Copyright Godot Engine contributors / Juan Linietsky / Ariel Manzur; MIT, see ThirdPartyNotices/Godot.txt.
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class GlitterRibbonParticleGraphic : MaskableGraphic
    {
        [Tooltip("Local native UI root whose top-left pixel coordinates are passed to Play.")]
        public RectTransform coordinateSpace;
        public Texture2D particleTexture;
        public GlitterRibbonEmitterPreset preset;
        public override Texture mainTexture=>particleTexture;
        sealed class Particle
        {public bool active;public uint seed;public double age,life;public float angleRandom,scaleRandom,rotation,scale;public Vector2 position,velocity;public Color tint;}
        sealed class Pcg
        {
            ulong state;const ulong Increment=2885390081777926815UL;
            public Pcg(uint seed){state=0;Next();state=unchecked(state+seed);Next();}
            public uint Next(){ulong old=state;state=unchecked(old*6364136223846793005UL+Increment);uint x=(uint)(((old>>18)^old)>>27);int rotate=(int)(old>>59);return (x>>rotate)|(x<<((-rotate)&31));}
            public float Unit(){uint exponent=Next();if(exponent==0)return 0;int zeros=0;while((exponent&0x80000000)==0){zeros++;exponent<<=1;}float mantissa=(float)(Next()|0x80000001);return (float)(mantissa*Math.Pow(2,-32-zeros));}
        }
        Particle[] particles;
        Vector2 origin;float uiScale;
        double time,remainder;uint cycle,seed;
        bool playing,emitting,oneShot;int lastFrame;
        public int AliveCount {get;private set;}
        static uint Hash(uint value){value=unchecked(((value>>16)^value)*0x45d9f3b);value=unchecked(((value>>16)^value)*0x45d9f3b);return (value>>16)^value;}
        static float SeedRandom(ref uint value)
        {int s=unchecked((int)value);if(s==0)s=305420679;int k=s/127773;s=unchecked(16807*(s-k*127773)-2836*k);if(s<0)s=unchecked(s+2147483647);value=unchecked((uint)s);return (value%65536)/65535f;}
        public void Play(Vector2 source,float scale,bool continuous)
        {
            origin=source;uiScale=scale;time=remainder=0;cycle=0;playing=emitting=true;oneShot=!continuous;seed=unchecked((uint)UnityEngine.Random.Range(int.MinValue,int.MaxValue));particles=new Particle[preset.amount];for(int i=0;i<particles.Length;i++)particles[i]=new Particle();
            double todo=preset.preprocess,step=1.0/(preset.fixedFps>0?preset.fixedFps:30);while(todo>0){Process(Math.Min(step,todo));todo-=step;}
            lastFrame=-1;Tick(Time.unscaledDeltaTime);
        }
        public void Move(Vector2 point)=>origin=point;
        public void StopEmitting()=>emitting=false;
        public void Stop(){playing=emitting=false;AliveCount=0;SetVerticesDirty();}
        public void Tick(float delta)
        {
            if(!playing||lastFrame==Time.frameCount)return;lastFrame=Time.frameCount;
            if(preset.fixedFps>0){double step=1.0/preset.fixedFps,todo=remainder+Mathf.Clamp(delta,0,.1f);while(todo>=step){Process(step);todo-=step;}remainder=todo;}else Process(delta);
            AliveCount=0;foreach(var p in particles)if(p.active)AliveCount++;SetVerticesDirty();
        }
        static float Curve(GlitterCurveKey[] keys,float value)
        {
            if(keys.Length==0)return 1;if(value<=keys[0].time)return keys[0].value;
            for(int i=1;i<keys.Length;i++)if(value<=keys[i].time){var a=keys[i-1];var b=keys[i];float duration=b.time-a.time,t=(value-a.time)/duration;return (2*t*t*t-3*t*t+1)*a.value+(t*t*t-2*t*t+t)*duration*a.outSlope+(-2*t*t*t+3*t*t)*b.value+(t*t*t-t*t)*duration*b.inSlope;}
            return keys[keys.Length-1].value;
        }
        static Color Ramp(GlitterGradientKey[] keys,float t)
        {if(keys.Length==0)return Color.white;if(t<=keys[0].time)return keys[0].color;for(int i=1;i<keys.Length;i++)if(t<=keys[i].time)return Color.LerpUnclamped(keys[i-1].color,keys[i].color,Mathf.InverseLerp(keys[i-1].time,keys[i].time,t));return keys[keys.Length-1].color;}
        void Process(double delta)
        {
            delta*=preset.speedScale;double previous=time;time+=delta;if(time>preset.lifetime){time%=preset.lifetime;cycle++;if(oneShot&&cycle>0)emitting=false;}
            double phase=time/preset.lifetime;
            for(int i=0;i<particles.Length;i++)
            {
                var p=particles[i];if(!emitting&&!p.active)continue;double localDelta=delta,restartPhase=i/(double)particles.Length;
                if(preset.randomness>0){uint randomCycle=cycle;if(restartPhase>=phase)randomCycle=unchecked(randomCycle-1);randomCycle=unchecked(randomCycle*(uint)particles.Length+(uint)i);restartPhase+=preset.randomness*((Hash(randomCycle)%65536)/65536.0)/particles.Length;}
                double restartAt=restartPhase*(1-preset.explosiveness)*preset.lifetime;bool restart=false;
                if(time>previous){if(restartAt>=previous&&restartAt<time){restart=true;if(preset.fractionalDelta)localDelta=time-restartAt;}}
                else if(localDelta>0){if(restartAt>=previous){restart=true;if(preset.fractionalDelta)localDelta=preset.lifetime-restartAt+time;}else if(restartAt<time){restart=true;if(preset.fractionalDelta)localDelta=time-restartAt;}}
                if(p.age*(1-preset.explosiveness)>p.life)restart=true;float tv=0;
                if(restart)
                {
                    if(!emitting){p.active=false;continue;}p.active=true;p.seed=unchecked(seed+(uint)(i+i)+cycle);var rng=new Pcg(p.seed);p.angleRandom=rng.Unit();p.scaleRandom=rng.Unit();rng.Unit();rng.Unit();
                    float angle=Mathf.Atan2(preset.direction.y,preset.direction.x)+(rng.Unit()*2-1)*preset.spread*Mathf.Deg2Rad;p.velocity=new Vector2(Mathf.Cos(angle),Mathf.Sin(angle))*Mathf.LerpUnclamped(preset.speedMin,preset.speedMax,rng.Unit());p.rotation=Mathf.LerpUnclamped(preset.angleMin,preset.angleMax,p.angleRandom)*Mathf.Deg2Rad;p.age=0;p.life=preset.lifetime*(1-rng.Unit()*preset.lifetimeRandomness);p.position=Vector2.zero;
                    if(preset.emissionShape==1){float angle2=2*Mathf.PI*rng.Unit(),radius=preset.emissionRadius*rng.Unit();p.position=new Vector2(Mathf.Cos(angle2),Mathf.Sin(angle2))*radius;}
                    else if(preset.emissionShape==3)p.position=new Vector2(rng.Unit()*2-1,rng.Unit()*2-1)*preset.emissionExtent;
                    if(!preset.localCoords){p.position=origin+(preset.position+p.position)*preset.transformScale*uiScale;p.velocity*=preset.transformScale*uiScale;}
                }
                else if(!p.active)continue;
                else if(p.age>=p.life){p.active=false;tv=1;}
                else
                {
                    uint random=p.seed;p.age+=localDelta;tv=(float)(p.age/p.life);Vector2 difference=p.position-(preset.localCoords?Vector2.zero:origin+preset.position*preset.transformScale*uiScale);
                    if(p.velocity.sqrMagnitude>0)SeedRandom(ref random);if(difference.sqrMagnitude>0){SeedRandom(ref random);SeedRandom(ref random);}p.velocity+=preset.gravity*(float)localDelta;SeedRandom(ref random);
                    float damping=Curve(preset.dampingCurve,tv)*Mathf.LerpUnclamped(preset.dampingMin,preset.dampingMax,SeedRandom(ref random));p.velocity=p.velocity.normalized*Mathf.Max(0,p.velocity.magnitude-damping*(float)localDelta);
                }
                p.tint=preset.color*Ramp(preset.ramp,tv);p.scale=Mathf.Max(.00001f,Curve(preset.scaleCurve,tv)*Mathf.LerpUnclamped(preset.scaleMin,preset.scaleMax,p.scaleRandom));p.position+=p.velocity*(float)localDelta;
            }
        }
        RectTransform Space=>coordinateSpace!=null?coordinateSpace:rectTransform;
        Vector2 Local(Vector2 point)
        {var space=Space;return rectTransform.InverseTransformPoint(space.TransformPoint(new Vector2(space.rect.xMin+point.x,space.rect.yMax-point.y)));}
        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();if(!playing)return;var order=new List<Particle>(particles);if(preset.drawOrder==1)order.Sort((a,b)=>b.age.CompareTo(a.age));
            float physicalScale=preset.localCoords?uiScale:1/GlitterUICoordinates.PixelsPerUnit(Space);
            foreach(var p in order)
            {
                if(!p.active)continue;Vector2 position=preset.localCoords?origin+(preset.position+p.position)*preset.transformScale*uiScale:p.position;float scale=p.scale*physicalScale;var size=new Vector2(particleTexture.width,particleTexture.height)*scale*.5f;
                var right=new Vector2(Mathf.Cos(p.rotation),-Mathf.Sin(p.rotation))*size.x;var down=new Vector2(Mathf.Sin(p.rotation),Mathf.Cos(p.rotation))*size.y;if(preset.localCoords){right*=preset.transformScale;down*=preset.transformScale;}
                int n=vh.currentVertCount;vh.AddVert(Local(position-right-down),p.tint,new Vector2(0,1));vh.AddVert(Local(position+right-down),p.tint,new Vector2(1,1));vh.AddVert(Local(position+right+down),p.tint,new Vector2(1,0));vh.AddVert(Local(position-right+down),p.tint,new Vector2(0,0));vh.AddTriangle(n,n+1,n+2);vh.AddTriangle(n,n+2,n+3);
            }
        }
    }
    [Serializable] public sealed class GlitterRibbonEffectSlot
    {public GlitterRibbonParticleGraphic[] flight,arrival;[NonSerialized] public GlitterRibbon trail;[NonSerialized] public float age;[NonSerialized] public bool active,arrived;}
}
