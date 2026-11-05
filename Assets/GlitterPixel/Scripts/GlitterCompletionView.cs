using System;
using System.Collections;
using System.Text.RegularExpressions;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace GlitterPixel
{
    public sealed partial class GlitterCompletionView : MonoBehaviour
    {
        public GlitterApp app;
        public RectTransform pictureBase,pictureFrame,replaySlot;
        public RawImage artwork;
        public RectTransform[] cards,badges;
        public CanvasGroup[] cardOpacity,badgeOpacity,utilityOpacity;
        public Image[] badgeImages;
        public Text[] values;
        public Sprite badgeA,badgeS;
        public Button save,replay,share,next,bonus;
        public RectTransform message,reward;
        public Text messageText,amountText,nextText,bonusText;
        public CanvasGroup messageOpacity,rewardOpacity,nextOpacity,bonusOpacity;
        public RectTransform coinHeader;
        public Image rewardIcon,rewardGlow;
        public UnityEvent shareRequested=new UnityEvent();
        public event Action InitialReplayRequested;
        public bool Ready {get;private set;}
        public bool Showing {get;private set;}
        public string Stage {get;private set;}="";
        public double Elapsed=>Time.realtimeSinceStartupAsDouble-started;
        public double CardsBeganAt {get;private set;}
        public bool HasReward {get;private set;}
        public bool HasBonus {get;private set;}
        public float[] CardOffsets {get;}=new float[3];
        public float[] CardScales {get;}=new float[3];
        readonly float[] badgeScales=new float[3],badgeRotations=new float[3];
        float utilityOffset,messageOffset,nextOffset,bonusOffset,rewardScale=1,nextScale=1,bonusScale=1;
        double started;
        Vector2 boardSize;
        GlitterCompletionSummary summary;
        static double Now=>Time.realtimeSinceStartupAsDouble;
        static float OutQuad(float t)=>1-(1-t)*(1-t);
        public static float BackOut(float t){float p=t-1;return 1+p*p*((1.70158f+1)*p+1.70158f);}
        static float ControlScale(float value)=>value==0?.00001f:value;
        public void RequestShare()=>shareRequested.Invoke();
        public void PrepareStaticPose()
        {
            ResetActions();
            Showing=Ready=false;HasBonus=false;HasReward=true;boardSize=new Vector2(1,1);utilityOffset=messageOffset=nextOffset=bonusOffset=0;rewardScale=nextScale=bonusScale=1;
            for(int i=0;i<3;i++){CardOffsets[i]=0;CardScales[i]=badgeScales[i]=1;badgeRotations[i]=0;cardOpacity[i].alpha=badgeOpacity[i].alpha=1;}foreach(var opacity in utilityOpacity)opacity.alpha=1;messageOpacity.alpha=nextOpacity.alpha=bonusOpacity.alpha=1;reward.gameObject.SetActive(true);bonus.gameObject.SetActive(false);Layout();
        }
        public void Show(GlitterCompletionSummary data,GlitterBoard board,GlitterCompletionReceipt receipt,bool offerBonus)
        {
            ResetActions();
            StopAllCoroutines();summary=data;boardSize=new Vector2(board.Width,board.Height);Ready=false;Showing=true;Stage="utility";started=Now;CardsBeganAt=-1;HasReward=receipt!=null&&!receipt.settled;HasBonus=HasReward&&offerBonus;
            nextText.text="Next";bonusText.text="Coins x"+(receipt==null?1:receipt.ad_multiplier);amountText.text="x"+(receipt==null?0:receipt.@base);bonus.gameObject.SetActive(HasBonus);reward.gameObject.SetActive(false);rewardIcon.gameObject.SetActive(true);rewardGlow.gameObject.SetActive(true);
            values[0].text="00:00";values[1].text="0";values[2].text="";values[2].color=summary.Rating=="B"?Color.black:new Color32(220,48,48,255);values[2].transform.localScale=Vector3.one;
            string[] grades={summary.TimeGrade,summary.ComboGrade,summary.Rating};
            for(int i=0;i<3;i++){CardOffsets[i]=20;CardScales[i]=.85f;cardOpacity[i].alpha=0;badgeScales[i]=.00001f;badgeRotations[i]=-14;badgeOpacity[i].alpha=0;bool present=grades[i]=="S"||grades[i]=="A";badges[i].gameObject.SetActive(present);if(present)badgeImages[i].sprite=grades[i]=="S"?badgeS:badgeA;}
            messageText.text=Regex.Replace(summary.Message,@"(\d+%)","<color=#C97800>$1</color>");messageOffset=12;messageOpacity.alpha=0;utilityOffset=10;foreach(var opacity in utilityOpacity)opacity.alpha=0;
            nextOffset=bonusOffset=28;nextScale=bonusScale=.9f;nextOpacity.alpha=bonusOpacity.alpha=0;rewardScale=.86f;next.interactable=bonus.interactable=false;Layout();StartCoroutine(UtilityEnter());StartCoroutine(Reveal());StartCoroutine(InitialReplay());
        }
        public void Hide(){Showing=Ready=false;StopAllCoroutines();Stage="";if(Application.isPlaying){ResetActions();app.CancelCompletionCollection();}}
        public void BeginCoinCollection(int amount){HasReward=false;amountText.text="x"+amount;rewardIcon.gameObject.SetActive(false);rewardGlow.gameObject.SetActive(false);Stage="coins";RefreshButtons();}
        void OnDisable()=>Hide();
        IEnumerator InitialReplay(){yield return new WaitForSecondsRealtime(.22f);InitialReplayRequested?.Invoke();}
        IEnumerator Animate(float seconds,Action<float> apply)
        {
            double at=Now;while(true){float t=Mathf.Clamp01((float)((Now-at)/seconds));apply(t);if(t>=1)break;yield return null;}apply(1);
        }
        IEnumerator UtilityEnter()
        {yield return Animate(.22f,t=>{float e=OutQuad(t);utilityOffset=10*(1-e);foreach(var opacity in utilityOpacity)opacity.alpha=e;});}
        IEnumerator Reveal()
        {
            yield return null;Stage="audio-cue";var cue=GlitterAssets.Audio("assets/audio/sfx/completion_reveal");while(app.completionSource.isPlaying&&app.completionSource.clip==cue&&app.completionSource.time<2.33f)yield return null;
            CardsBeganAt=Elapsed;for(int i=0;i<3;i++)yield return RevealCard(i);
            Stage="message-buttons";StartCoroutine(RevealMessage());if(HasReward){reward.gameObject.SetActive(true);StartCoroutine(Animate(.26f,t=>rewardScale=Mathf.LerpUnclamped(.86f,1,BackOut(t))));}
            if(HasBonus)StartCoroutine(RevealBonus());yield return Animate(.28f,t=>{nextOffset=28*(1-BackOut(t));nextScale=Mathf.LerpUnclamped(.9f,1,BackOut(t));nextOpacity.alpha=BackOut(Mathf.Clamp01(t*.28f/.17f));});Ready=true;Stage="ready";RefreshButtons();
        }
        IEnumerator RevealCard(int index)
        {
            Stage="card"+index+"-enter";app.PlaySound("assets/audio/sfx/result_stat_reveal_0"+(index+1),.7f);
            yield return Animate(.22f,t=>{float e=BackOut(t);CardOffsets[index]=20*(1-e);CardScales[index]=Mathf.LerpUnclamped(.85f,1,e);cardOpacity[index].alpha=BackOut(Mathf.Clamp01(t*.22f/.15f));});
            Stage="card"+index+"-value";
            if(index==0)yield return Animate(.4f,t=>{int value=Mathf.Clamp(Mathf.FloorToInt(summary.ElapsedSeconds*OutQuad(t)+.5f),0,summary.ElapsedSeconds);values[0].text=(value/60).ToString("00")+":"+(value%60).ToString("00");});
            else if(index==1)yield return Animate(.34f,t=>values[1].text=Mathf.Clamp(Mathf.FloorToInt(summary.MaxCombo*OutQuad(t)+.5f),0,summary.MaxCombo).ToString());
            else
            {
                values[2].text=summary.Rating;var group=values[2].GetComponent<CanvasGroup>();group.alpha=0;
                yield return Animate(.26f,t=>{values[2].rectTransform.localScale=Vector3.one*Mathf.LerpUnclamped(.55f,1,BackOut(t));group.alpha=BackOut(Mathf.Clamp01(t*.26f/.14f));});
            }
            values[index].text=index==0?summary.TimeText:index==1?summary.MaxCombo.ToString():summary.Rating;
            if(badges[index].gameObject.activeSelf)StartCoroutine(RevealBadge(index));Stage="card"+index+"-hold";yield return new WaitForSecondsRealtime(.08f);
        }
        IEnumerator RevealBadge(int index)
        {yield return null;yield return Animate(.28f,t=>{float e=BackOut(t);badgeScales[index]=ControlScale(e);badgeRotations[index]=-14*(1-e);badgeOpacity[index].alpha=BackOut(Mathf.Clamp01(t*.28f/.12f));});}
        IEnumerator RevealMessage()
        {yield return Animate(.24f,t=>{messageOffset=12*(1-OutQuad(t));messageOpacity.alpha=OutQuad(Mathf.Clamp01(t*.24f/.2f));});}
        IEnumerator RevealBonus()
        {yield return Animate(.28f,t=>{bonusOffset=28*(1-BackOut(t));bonusScale=Mathf.LerpUnclamped(.9f,1,BackOut(t));bonusOpacity.alpha=BackOut(Mathf.Clamp01(t*.28f/.17f));});}
        internal void RefreshButtons(){next.interactable=Ready&&!app.Modal&&!app.CollectingCompletionCoins&&!app.ContinuingCompletion;bonus.interactable=Ready&&HasBonus&&HasReward&&!app.Modal&&!app.CollectingCompletionCoins&&!app.ContinuingCompletion;}
        void Update(){if(!Showing)return;Layout();RefreshButtons();}
        void Place(RectTransform rect,Rect box,float anchor,float offset=0)
        {
            var size=((RectTransform)transform).rect.size;float u=Mathf.Min(size.x/720,size.y/1280),left=(size.x-720*u)*.5f,extra=size.y-1280*u;var wh=box.size*u;rect.sizeDelta=wh;rect.anchoredPosition=new Vector2(left+box.x*u+wh.x*rect.pivot.x,-(box.y*u+extra*anchor+offset+wh.y*(1-rect.pivot.y)));
        }
        public void Layout()
        {
            LayoutActions();
            const float content=.3f,score=.3f+.4f*27/117,messageAnchor=.3f+.4f*79/117,nextAnchor=.7f;
            Place(pictureBase,new Rect(90,113,540,540),content);Place(replaySlot,new Rect(90,113,540,540),content);Place(pictureFrame,new Rect(75,49,570,622),content);
            artwork.rectTransform.sizeDelta=replaySlot.rect.size;artwork.rectTransform.anchoredPosition=Vector2.zero;
            Place((RectTransform)save.transform,new Rect(91,582,70,70),content,utilityOffset);Place((RectTransform)replay.transform,new Rect(559,114,70,70),content,utilityOffset);Place((RectTransform)share.transform,new Rect(559,582,70,70),content,utilityOffset);
            for(int i=0;i<3;i++){Place(cards[i],new Rect(59+i*207,712,188,128),score,CardOffsets[i]);cards[i].localScale=Vector3.one*CardScales[i];Place(badges[i],new Rect(206+i*207,698,62,62),score);badges[i].localScale=Vector3.one*ControlScale(badgeScales[i]);badges[i].localEulerAngles=new Vector3(0,0,-badgeRotations[i]);}
            Place(message,new Rect(54,858,612,100),messageAnchor,messageOffset);Place(reward,new Rect(300,940,120,120),nextAnchor);reward.localScale=Vector3.one*rewardScale;
            Place((RectTransform)next.transform,HasBonus?new Rect(66,1076,280,118):new Rect(170,1080,380,118),nextAnchor,nextOffset);next.transform.localScale=Vector3.one*nextScale;Place((RectTransform)bonus.transform,new Rect(376,1076,280,118),nextAnchor,bonusOffset);bonus.transform.localScale=Vector3.one*bonusScale;
            nextText.rectTransform.sizeDelta=new Vector2(((RectTransform)next.transform).rect.width,((RectTransform)next.transform).rect.height*104/118);
            var size=((RectTransform)transform).rect.size;Rect safe=Screen.safeArea;Vector2 top=app.DesignPoint(new Vector2(safe.xMin,safe.yMax)),bottom=app.DesignPoint(new Vector2(safe.xMax,safe.yMin));float unit=Mathf.Min(size.x/720,size.y/1280);coinHeader.sizeDelta=new Vector2(160,46)*unit;coinHeader.anchoredPosition=new Vector2(bottom.x-172*unit,-(top.y+30*unit));
        }
    }
}
