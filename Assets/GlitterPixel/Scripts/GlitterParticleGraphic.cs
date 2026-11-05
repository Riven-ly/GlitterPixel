using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace GlitterPixel
{
    [Serializable] public class GlitterCurveKey { public float time,value,inSlope,outSlope; }
    [Serializable] public class GlitterGradientKey { public float time;public Color color=Color.white; }
    [Serializable] public class GlitterParticlePreset
    {
        public string name,texture,source;
        public int amount=8,columns=1,rows=1;
        public float lifetime=1,lifetimeRandomness,explosiveness,preprocess,spread=45,randomness;
        public Vector2 direction=Vector2.right,gravity=new Vector2(0,1470),position,transformScale=Vector2.one;
        public float speedMin,speedMax,scaleMin=1,scaleMax=1,angleMin,angleMax,angularMin,angularMax,dampingMin,dampingMax,radialMin,radialMax;
        public float animSpeedMin,animSpeedMax,animOffsetMin,animOffsetMax,emissionRadius;
        public Vector2 emissionExtent;
        public int emissionShape,blendMode;
        public bool oneShot=true,animLoop,alignY;
        public Color color=Color.white;
        public GlitterCurveKey[] scaleCurve=Array.Empty<GlitterCurveKey>(),dampingCurve=Array.Empty<GlitterCurveKey>(),speedCurve=Array.Empty<GlitterCurveKey>();
        public GlitterGradientKey[] ramp=Array.Empty<GlitterGradientKey>();
    }
    [Serializable] public class GlitterParticleEffect { public string id;public GlitterParticlePreset[] emitters; }
    [Serializable] public class GlitterParticleCatalog { public GlitterParticleEffect[] effects; }

    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class GlitterParticleGraphic : MaskableGraphic
    {
        public Texture2D particleTexture;
        public GlitterParticlePreset preset=new GlitterParticlePreset();
        public override Texture mainTexture=>particleTexture!=null?particleTexture:s_WhiteTexture;
        struct Particle
        {
            public Vector2 position,velocity;public float born,life,scale,angle,angular,speed,damping,animSpeed,animOffset;
        }
        readonly List<Particle> particles=new List<Particle>();
        Vector2 source;
        float started,displayScale=1,simulated;
        int followCell=-1;
        bool playing,follow;
        public int FollowCell=>follow?followCell:-1;
        public void SetAnchor(Vector2 screen,float zoom){if(!follow)return;source=screen;followZoom=zoom;}
        float followZoom=1;
        public void Play(Vector2 screen,float scale=1,int cell=-1,bool followBoard=false)
        {
            started=Time.unscaledTime;followZoom=1;source=screen;displayScale=scale;followCell=cell;follow=followBoard;
            particles.Clear();var rng=new System.Random(unchecked((int)(started*1000)+preset.name.GetHashCode()));
            Func<float,float,float> random=(a,b)=>Mathf.Lerp(a,b,(float)rng.NextDouble());
            for(int i=0;i<preset.amount;i++)
            {
                float angle=Mathf.Atan2(preset.direction.y,preset.direction.x)+random(-preset.spread,preset.spread)*Mathf.Deg2Rad;
                float speed=random(preset.speedMin,preset.speedMax);var pos=Vector2.zero;
                if(preset.emissionShape==1||preset.emissionShape==2){float a=random(0,Mathf.PI*2),r=preset.emissionRadius*Mathf.Sqrt(random(0,1));pos=new Vector2(Mathf.Cos(a),Mathf.Sin(a))*r;}
                if(preset.emissionShape==3)pos=new Vector2(random(-preset.emissionExtent.x,preset.emissionExtent.x),random(-preset.emissionExtent.y,preset.emissionExtent.y));
                particles.Add(new Particle{position=pos,velocity=new Vector2(Mathf.Cos(angle),Mathf.Sin(angle))*speed,
                    born=(i/(float)Mathf.Max(1,preset.amount))*preset.lifetime*(1-preset.explosiveness),life=preset.lifetime*(1-random(0,preset.lifetimeRandomness)),scale=random(preset.scaleMin,preset.scaleMax),
                    angle=random(preset.angleMin,preset.angleMax),angular=random(preset.angularMin,preset.angularMax),speed=speed,
                    damping=random(preset.dampingMin,preset.dampingMax),animSpeed=random(preset.animSpeedMin,preset.animSpeedMax),animOffset=random(preset.animOffsetMin,preset.animOffsetMax)});
            }
            simulated=0;playing=true;SetVerticesDirty();
        }
        public void Stop(){playing=false;particles.Clear();SetVerticesDirty();}
        void Update()
        {
            if(!playing)return;float age=Time.unscaledTime-started+preset.preprocess;
            while(simulated+1f/30<=age)
            {
                float dt=1f/30;simulated+=dt;
                for(int i=0;i<particles.Count;i++)
                {
                    var p=particles[i];float life=(simulated-p.born)/p.life;if(life<0||life>1)continue;
                    Vector2 velocity=p.velocity+preset.gravity*dt;
                    if(preset.radialMax!=0&&p.position.sqrMagnitude>.001f)velocity+=p.position.normalized*preset.radialMax*dt;
                    float damp=p.damping*Curve(preset.dampingCurve,life,1)*dt;
                    velocity=velocity.normalized*Mathf.Max(0,velocity.magnitude-damp);
                    p.velocity=velocity;p.position+=velocity*dt;p.angle+=p.angular*dt;particles[i]=p;
                }
            }
            if(age>preset.lifetime*2+.1f){Stop();return;}SetVerticesDirty();
        }
        static float Curve(GlitterCurveKey[] keys,float t,float fallback)
        {
            if(keys==null||keys.Length==0)return fallback;if(t<=keys[0].time)return keys[0].value;
            for(int i=1;i<keys.Length;i++)if(t<=keys[i].time)
            {
                var a=keys[i-1];var b=keys[i];float d=b.time-a.time;if(d<=0)return b.value;float u=(t-a.time)/d;
                return (2*u*u*u-3*u*u+1)*a.value+(u*u*u-2*u*u+u)*d*a.outSlope+(-2*u*u*u+3*u*u)*b.value+(u*u*u-u*u)*d*b.inSlope;
            }
            return keys[keys.Length-1].value;
        }
        static Color Gradient(GlitterGradientKey[] keys,float t)
        {
            if(keys==null||keys.Length==0)return Color.white;if(t<=keys[0].time)return keys[0].color;
            for(int i=1;i<keys.Length;i++)if(t<=keys[i].time)return Color.Lerp(keys[i-1].color,keys[i].color,Mathf.InverseLerp(keys[i-1].time,keys[i].time,t));
            return keys[keys.Length-1].color;
        }
        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();if(!playing||particleTexture==null)return;
            Vector2 origin=source;float scale=displayScale;
            if(follow)scale*=followZoom;
            GlitterUICoordinates.ScreenPointToLocalPointInRectangle(rectTransform,origin,out var center);
            float age=Time.unscaledTime-started+preset.preprocess;int frameCount=Mathf.Max(1,preset.columns*preset.rows);
            foreach(var p in particles)
            {
                float t=(age-p.born)/p.life;if(t<0||t>1)continue;
                float k=p.scale*Curve(preset.scaleCurve,t,1)*scale;
                Vector2 size=new Vector2(particleTexture.width/(float)preset.columns,particleTexture.height/(float)preset.rows)*k;
                size=Vector2.Scale(size,preset.transformScale);
                Vector2 position=center+Vector2.Scale(new Vector2(p.position.x+preset.position.x,-p.position.y-preset.position.y),preset.transformScale)*scale;
                Color tint=preset.color*Gradient(preset.ramp,t)*color;
                float rotation=-p.angle*Mathf.Deg2Rad;var right=new Vector2(Mathf.Cos(rotation),Mathf.Sin(rotation))*size.x*.5f;var up=new Vector2(-Mathf.Sin(rotation),Mathf.Cos(rotation))*size.y*.5f;
                float phase=p.animOffset+t*p.animSpeed;int frame=preset.animLoop?Mathf.FloorToInt(Mathf.Repeat(phase,1)*frameCount):Mathf.Clamp(Mathf.FloorToInt(phase*frameCount),0,frameCount-1);
                float x=(frame%preset.columns)/(float)preset.columns,y=1-(frame/preset.columns+1)/(float)preset.rows,dx=1f/preset.columns,dy=1f/preset.rows;int n=vh.currentVertCount;
                vh.AddVert(position-right-up,tint,new Vector2(x,y));vh.AddVert(position-right+up,tint,new Vector2(x,y+dy));
                vh.AddVert(position+right+up,tint,new Vector2(x+dx,y+dy));vh.AddVert(position+right-up,tint,new Vector2(x+dx,y));
                vh.AddTriangle(n,n+1,n+2);vh.AddTriangle(n,n+2,n+3);
            }
        }
    }
}
