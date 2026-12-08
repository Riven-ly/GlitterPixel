using UnityEngine;
using UnityEngine.UI;

namespace GlitterPixel
{
    public sealed class GlitterJudgmentFeedback : MonoBehaviour
    {
        public RectTransform reference,effect,content,counter;
        public Image title;
        public Image[] glyphs;
        public CanvasGroup counterOpacity;
        public Sprite[] titles,digits;
        public Sprite multiply;
        public Rect[] titleInks,digitInks;
        public Rect multiplyInk;
        public GlitterJudgmentParticles particles;
        public float Elapsed {get;private set;}
        public int Tier {get;private set;}
        public bool Playing {get;private set;}
        public float CounterRequestedScale {get;private set;}
        public Vector2 NumberAnchor {get;private set;}
        float lastClock,fit;
        Vector2 titleSize,titleRest,counterSize,counterRest;
        Rect titleInk,counterInk;
        static readonly Vector2[] TitleSizes={new Vector2(455,201),new Vector2(649,203),new Vector2(679,201),new Vector2(618,226),new Vector2(555,205),new Vector2(866,207)};
        static readonly Vector2[] Standard={new Vector2(0,0),new Vector2(1f/6,1.1f),new Vector2(1f/3,1),new Vector2(5f/6,1),new Vector2(11f/12,1.1f),new Vector2(1,0)};
        static readonly Vector2[] Unbelievable={new Vector2(0,0),new Vector2(1f/6,1.1f),new Vector2(1f/3,1)};
        static readonly Vector2[] CounterScale={new Vector2(.25f,3),new Vector2(.25f+1f/6,.8f),new Vector2(.5f,1)};
        static readonly Vector2[] ExitScale={new Vector2(7f/6,1),new Vector2(37f/30,1.1f),new Vector2(4f/3,0)};
        float DisplaySeconds => Tier >= 6 ? 1.73f : 1.4f;
        public float Play(int tier)
        {
            Tier=tier;Elapsed=0;Playing=true;BuildContent();GlitterGameplayGuidePanel.SetVisible(gameObject,true);particles.Play(tier);ApplyPose();lastClock=Time.realtimeSinceStartup;
            return DisplaySeconds;
        }
        public void Stop(){Playing=false;particles.Stop();GlitterGameplayGuidePanel.SetVisible(gameObject,false);}
        public void Pause(bool paused){if(!paused)lastClock=Time.realtimeSinceStartup;}
        public void Tick()
        {
            if(!Playing)return;float now=Time.realtimeSinceStartup;Elapsed+=now-lastClock;lastClock=now;
            if(Elapsed>=DisplaySeconds){Stop();return;}ApplyPose();
        }
        static void Place(RectTransform rect,Vector2 position,Vector2 size)
        {rect.sizeDelta=size;rect.anchoredPosition=new Vector2(position.x+size.x*.5f,-position.y-size.y*.5f);}
        static Rect Scaled(Rect ink,Vector2 from,Vector2 to)
        {Vector2 factor=to/from;return new Rect(ink.position*factor,ink.size*factor);}
        void BuildContent()
        {
            int index=Mathf.Min(Tier-1,5);title.sprite=titles[index];titleSize=TitleSizes[index];titleInk=titleInks[index];fit=1;
            foreach(var glyph in glyphs)glyph.gameObject.SetActive(false);
            counter.gameObject.SetActive(Tier>=7);titleRest=(new Vector2(800,230)-titleSize)*.5f;
            if(Tier<7)return;
            string number=(Tier-5).ToString();int count=number.Length+1;var dimensions=new Vector2[count];var inks=new Rect[count];var advances=new float[count];
            glyphs[0].sprite=multiply;dimensions[0]=new Vector2(204,219);inks[0]=multiplyInk;
            float legacyWidth=12*(count-1),maxHeight=0;
            for(int i=1;i<count;i++)
            {int digit=number[i-1]-'0';glyphs[i].sprite=digits[digit];var source=digits[digit].rect.size;dimensions[i]=source*(219/source.y);inks[i]=Scaled(digitInks[digit],source,dimensions[i]);}
            for(int i=0;i<count;i++)
            {legacyWidth+=dimensions[i].x;maxHeight=Mathf.Max(maxHeight,dimensions[i].y);if(i>0)advances[i]=advances[i-1]+inks[i-1].xMax+3-inks[i].xMin;}
            fit=Mathf.Min(1,1020/(titleSize.x+18+legacyWidth));float offset=titleInk.xMax+18-inks[0].xMin;
            counterSize=new Vector2(advances[count-1]+dimensions[count-1].x,maxHeight);float start=(800-offset-counterSize.x)*.5f;
            titleRest=new Vector2(start,115-titleSize.y*.5f);counterRest=new Vector2(start+offset,115-maxHeight*.5f);counterInk=Rect.zero;
            for(int i=0;i<count;i++)
            {
                var position=new Vector2(advances[i],(maxHeight-dimensions[i].y)*.5f);Place(glyphs[i].rectTransform,position,dimensions[i]);glyphs[i].gameObject.SetActive(true);
                var ink=new Rect(position+inks[i].position,inks[i].size);counterInk=i==0?ink:Rect.MinMaxRect(Mathf.Min(counterInk.xMin,ink.xMin),Mathf.Min(counterInk.yMin,ink.yMin),Mathf.Max(counterInk.xMax,ink.xMax),Mathf.Max(counterInk.yMax,ink.yMax));
            }
        }
        static float Hermite(float t)=>t*t*(3-2*t);
        static float ControlScale(float value)=>value==0?.00001f:value;
        static float Track(Vector2[] keys,float t)
        {
            if(t<=keys[0].x)return keys[0].y;
            for(int i=1;i<keys.Length;i++)if(t<=keys[i].x)return Mathf.LerpUnclamped(keys[i-1].y,keys[i].y,Hermite(Mathf.InverseLerp(keys[i-1].x,keys[i].x,t)));
            return keys[keys.Length-1].y;
        }
        void ApplyPose()
        {
            // Hold the settled title while the particles continue moving.
            float age = Elapsed < .55f ? Elapsed : Mathf.Max(.55f, Elapsed - .38f);
            float scale = Tier >= 7 ? fit * .54f : Mathf.Min(.94f, 545f / titleSize.x);
            content.localScale = Vector3.one * scale;
            effect.localScale = Vector3.one * ControlScale(Tier >= 6 ? Track(ExitScale, age) : 1);
            float coreScale=ControlScale(Track(Tier>=6?Unbelievable:Standard,age));title.rectTransform.localScale=Vector3.one*coreScale;var titlePosition=titleRest;
            if(Tier>=7)
            {
                float t=Mathf.Clamp01((age-.25f)/(1f/6));titlePosition=Vector2.LerpUnclamped((new Vector2(800,230)-titleSize)*.5f,titleRest,1-(1-t)*(1-t));
                CounterRequestedScale=Track(CounterScale,age);counterOpacity.alpha=Hermite(Mathf.Clamp01((age-.25f)/(1f/12)));
                float titleRight=titlePosition.x+titleSize.x*.5f+(titleInk.xMax-titleSize.x*.5f)*coreScale;
                float limit=Mathf.Min(counterRest.x+counterInk.xMax,400+510/Mathf.Max(fit,.0001f));float available=Mathf.Max(0,limit-titleRight-18);
                float counterScale=ControlScale(CounterRequestedScale*Mathf.Min(1,available/Mathf.Max(counterInk.width*CounterRequestedScale,.0001f)));counter.localScale=Vector3.one*counterScale;
                var position=counterRest;position.x=limit-counterSize.x*.5f-(counterInk.xMax-counterSize.x*.5f)*counterScale;Place(counter,position,counterSize);NumberAnchor=position+counterSize*.5f-new Vector2(400,115);
            }
            else {counterOpacity.alpha=0;counter.localScale=Vector3.one;CounterRequestedScale=1;NumberAnchor=Vector2.zero;}
            Place(title.rectTransform,titlePosition,titleSize);particles.Render(Elapsed,NumberAnchor);
        }
    }
}
