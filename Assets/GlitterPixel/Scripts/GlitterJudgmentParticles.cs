using System;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

namespace GlitterPixel
{
    [Serializable] public sealed class GlitterJudgmentCurve {public float[] values;}
    [Serializable] public sealed class GlitterJudgmentColorKey {public float t;public Color value;}
    [Serializable] public sealed class GlitterJudgmentFloatKey {public float t,value;}
    [Serializable] public sealed class GlitterJudgmentParticle
    {
        public int texture,bucket,sizeCurve,sizeYCurve;
        public float start,life,frame,rotation,angularVelocity;
        public Vector2 position,velocity,size;
        public Color color;
        public bool atlas;
        public GlitterJudgmentColorKey[] colorKeys;
        public GlitterJudgmentFloatKey[] alphaKeys;
    }
    [Serializable] public sealed class GlitterJudgmentRecipe {public int tier,numberStart;public GlitterJudgmentParticle[] items;}
    [Serializable] public sealed class GlitterJudgmentParticleData
    {
        public string[] textures;
        public GlitterJudgmentCurve[] curves;
        public GlitterJudgmentRecipe[] recipes;
        static GlitterJudgmentParticleData cached;
        public static GlitterJudgmentParticleData Load()=>cached??(cached=JsonUtility.FromJson<GlitterJudgmentParticleData>(Resources.Load<TextAsset>("Effects/JudgmentParticles").text));
    }
    [Serializable] public sealed class GlitterJudgmentParticleLayer {public RawImage[] images;}

    public sealed class GlitterJudgmentParticles : MonoBehaviour
    {
        public GlitterJudgmentParticleLayer[] layers;
        GlitterJudgmentParticleData data;
        GlitterJudgmentRecipe recipe;
        Texture2D[] textures;
        RawImage[] activeImages;
        public int ActiveCount {get;private set;}
        public void Play(int tier)
        {
            Stop();data=GlitterJudgmentParticleData.Load();recipe=data.recipes[Mathf.Min(tier,7)-1];
            if(textures==null)textures=data.textures.Select(p=>GlitterAssets.Texture(p.Substring(6,p.Length-10))).ToArray();
            int[] next=new int[4];activeImages=new RawImage[recipe.items.Length];
            for(int i=0;i<recipe.items.Length;i++)
            {var item=recipe.items[i];var image=layers[item.bucket].images[next[item.bucket]++];image.texture=textures[item.texture];activeImages[i]=image;}
        }
        public void Stop()
        {foreach(var layer in layers)foreach(var image in layer.images)image.gameObject.SetActive(false);ActiveCount=0;recipe=null;}
        static float FloatKeys(GlitterJudgmentFloatKey[] keys,float t)
        {
            if(keys.Length==0)return 1;if(t<=keys[0].t)return keys[0].value;
            for(int i=1;i<keys.Length;i++)if(t<=keys[i].t)return Mathf.LerpUnclamped(keys[i-1].value,keys[i].value,Mathf.InverseLerp(keys[i-1].t,keys[i].t,t));
            return keys[keys.Length-1].value;
        }
        static Color ColorKeys(GlitterJudgmentColorKey[] keys,float t)
        {
            if(keys.Length==0)return Color.white;if(t<=keys[0].t)return keys[0].value;
            for(int i=1;i<keys.Length;i++)if(t<=keys[i].t)return Color.LerpUnclamped(keys[i-1].value,keys[i].value,Mathf.InverseLerp(keys[i-1].t,keys[i].t,t));
            return keys[keys.Length-1].value;
        }
        float Curve(int index,float t)
        {var values=data.curves[index].values;float x=Mathf.Clamp01(t)*(values.Length-1);int i=(int)x;return Mathf.LerpUnclamped(values[i],values[Mathf.Min(i+1,values.Length-1)],x-i);}
        public void Render(float elapsed,Vector2 numberAnchor)
        {
            ActiveCount=0;
            for(int i=0;i<recipe.items.Length;i++)
            {
                var item=recipe.items[i];var image=activeImages[i];float age=elapsed-item.start;bool visible=age>=0&&age<item.life;image.gameObject.SetActive(visible);if(!visible)continue;ActiveCount++;
                float t=age/item.life;Vector2 position=item.position+item.velocity*age;if(recipe.numberStart>=0&&i>=recipe.numberStart)position+=numberAnchor;
                Color color=item.color*ColorKeys(item.colorKeys,t);float alpha;
                if(item.alphaKeys.Length>0)alpha=FloatKeys(item.alphaKeys,t);
                else {const float a=5012f/65535,b=43819f/65535;alpha=t<=a?t/a:t<=b?1:1-(t-b)/(1-b);}
                color.a*=alpha;image.color=color;
                Vector2 size=item.size;if(item.sizeCurve>=0){float factor=Curve(item.sizeCurve,t);size*=new Vector2(factor,item.sizeYCurve>=0?Curve(item.sizeYCurve,t):factor);}
                var rect=image.rectTransform;rect.anchoredPosition=new Vector2(position.x,-position.y);rect.sizeDelta=size;rect.localEulerAngles=new Vector3(0,0,-(item.rotation+item.angularVelocity*age)*Mathf.Rad2Deg);
                if(item.atlas){int frame=Mathf.FloorToInt((item.frame+t)*9)%9;image.uvRect=new Rect(frame%3/3f,1-(frame/3+1)/3f,1/3f,1/3f);}else image.uvRect=new Rect(0,0,1,1);
            }
        }
    }
}
