using System;
using UnityEngine;
using UnityEngine.UI;

namespace GlitterPixel
{
    public sealed class GlitterToolReceiptView : MonoBehaviour
    {
        public Image rewardIcon,receiptShade;
        public Text rewardAmount;
        public RectTransform rewardRays;
        public CanvasGroup receiptIconOpacity,receiptAmountOpacity;
        public event Action Arrived,Finished;
        public event Action<string,float> SoundRequested;
        public bool Running {get;private set;}
        public bool HasArrived {get;private set;}
        public float Elapsed {get;private set;}
        Vector2 targetScreen,targetSizePixels;
        bool paused;
        int generation;
        RectTransform Root=>(RectTransform)transform;
        public void Play(GlitterReceiptPanelData data)
        {
            generation++;
            rewardIcon.sprite=data.Icon;rewardAmount.text="+"+data.Amount;
            targetScreen=data.TargetScreen;targetSizePixels=data.TargetSizePixels;
            Elapsed=0;HasArrived=false;Running=true;ApplyReceipt(0);
            SoundRequested?.Invoke("assets/audio/sfx/GetItem",.7f);
        }
        public void UpdateTarget(Vector2 screen,Vector2 sizePixels){targetScreen=screen;targetSizePixels=sizePixels;}
        void OnApplicationPause(bool value)=>paused=value;
        void Update()=>Tick(Time.unscaledDeltaTime);
        public void Tick(float delta)
        {
            if(!Running||paused)return;
            int current=generation;
            Elapsed+=Mathf.Max(0,delta);ApplyReceipt(Elapsed);
            if(!HasArrived&&Elapsed>=1.28f){HasArrived=true;Arrived?.Invoke();}
            if(current!=generation||!Running)return;
            if(Elapsed>=1.48f){Running=false;Finished?.Invoke();}
        }
        public void Stop(){generation++;Running=false;HasArrived=false;Elapsed=0;}
        void OnDisable()=>Stop();
        public void ApplyReceipt(float age)
        {
            var size=Root.rect.size;var center=Vector2.Scale(size,new Vector2(.5f,.47f));
            var destination=GlitterPanelGeometry.Point(Root,targetScreen);
            var destinationSize=targetSizePixels/GlitterUICoordinates.PixelsPerUnit(Root);
            float pop=Mathf.Clamp01(age/.18f),p=pop-1,popScale=Mathf.Max(0,1+2.7f*p*p*p+1.7f*p*p);
            float flight=Mathf.Clamp01((age-.58f)/.7f),ending=Mathf.Clamp01((age-1.28f)/.2f),ease=flight*flight;
            var bend=center+Vector2.Scale(destination-center,new Vector2(.2f,.6f));
            var position=Vector2.Lerp(Vector2.Lerp(center,bend,ease),Vector2.Lerp(bend,destination,ease),ease);
            var iconSize=Vector2.Lerp(Vector2.one*300,destinationSize,ease);if(flight<=0)iconSize*=popScale;
            if(ending>0)iconSize*=1+.18f*Mathf.Sin(ending*Mathf.PI);
            var icon=rewardIcon.rectTransform;GlitterUILayout.SetSize(icon,iconSize);GlitterUILayout.SetPivotPosition(icon,position);
            receiptIconOpacity.alpha=1-ending;receiptShade.color=new Color(.12f,.08f,.19f,.5f*Mathf.Clamp01(age/.1f)*(1-ending));
            GlitterUILayout.SetPivotPosition(rewardRays,center);rewardRays.localScale=Vector3.one*popScale;
            rewardRays.localRotation=Quaternion.Euler(0,0,-age*.12f*Mathf.Rad2Deg);
            rewardRays.GetComponent<CanvasGroup>().alpha=1-Mathf.Clamp01(flight*6);
            float exit=Mathf.SmoothStep(0,1,Mathf.InverseLerp(0,.3f,flight));var badge=rewardAmount.rectTransform;
            GlitterUILayout.SetPivotPosition(badge,center+new Vector2(0,168-24*exit));GlitterUILayout.SetSize(badge,new Vector2(240,102));
            badge.localScale=Vector3.one*popScale;receiptAmountOpacity.alpha=1-exit;
        }
    }
}
