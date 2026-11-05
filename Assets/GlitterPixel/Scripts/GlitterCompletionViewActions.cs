using System;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace GlitterPixel
{
    public sealed partial class GlitterCompletionView
    {
        [Serializable] sealed class FeedbackLayout {public string text;public float textWidth,width,height;}
        [Serializable] sealed class FeedbackLayouts {public FeedbackLayout[] items;}
        public Rect feedbackRect=new Rect(205,612,310,58);
        public RectTransform actionFeedback;
        public CanvasGroup actionFeedbackOpacity;
        public GlitterCompletionActionPanel actionFeedbackPanel;
        public Text actionFeedbackText;
        public Color actionSuccessColor=new Color32(73,190,83,242),actionFailureColor=new Color32(210,79,91,242);
        public bool SaveBusy {get;private set;}
        public bool ShareBusy {get;private set;}
        public float FeedbackOffset {get;private set;}
        public double FeedbackElapsed=>actionFeedback.gameObject.activeSelf?Now-feedbackStarted:-1;
        FeedbackLayouts feedbackLayouts;float feedbackTextWidth;double feedbackStarted;Coroutine feedbackRoutine;
        void ResetActions()
        {SaveBusy=ShareBusy=false;save.interactable=share.interactable=true;save.transform.localScale=Vector3.one;actionFeedback.gameObject.SetActive(false);feedbackRoutine=null;FeedbackOffset=0;feedbackTextWidth=0;}
        public bool BeginAction(bool saving)
        {
            if(!Showing||(saving?SaveBusy:ShareBusy))return false;if(saving)SaveBusy=true;else ShareBusy=true;var button=saving?save:share;button.interactable=false;utilityOpacity[saving?0:2].alpha=.65f;if(saving)StartCoroutine(PressSave());return true;
        }
        IEnumerator PressSave()
        {float from=save.transform.localScale.x;yield return Animate(.07f,t=>save.transform.localScale=Vector3.one*Mathf.Lerp(from,.9f,t));yield return Animate(.12f,t=>save.transform.localScale=Vector3.one*Mathf.LerpUnclamped(.9f,1,BackOut(t)));}
        public void EndAction(bool saving,bool success,string successText)
        {if(saving)SaveBusy=false;else ShareBusy=false;(saving?save:share).interactable=true;utilityOpacity[saving?0:2].alpha=1;ShowActionFeedback(success,success?successText:saving?"Couldn't save. Try again.":"Couldn't share. Try again.");}
        void ShowActionFeedback(bool success,string text)
        {
            if(feedbackRoutine!=null)StopCoroutine(feedbackRoutine);if(feedbackLayouts==null)feedbackLayouts=JsonUtility.FromJson<FeedbackLayouts>(Resources.Load<TextAsset>("UI/CompletionFeedbackLayout").text);feedbackTextWidth=Array.Find(feedbackLayouts.items,item=>item.text==text).textWidth;actionFeedbackText.text=text;actionFeedbackPanel.color=success?actionSuccessColor:actionFailureColor;actionFeedback.gameObject.SetActive(true);actionFeedbackOpacity.alpha=0;FeedbackOffset=8;feedbackStarted=Now;LayoutActions();feedbackRoutine=StartCoroutine(FeedbackTimeline());
        }
        IEnumerator FeedbackTimeline()
        {
            yield return Animate(.15f,t=>{float e=OutQuad(t);actionFeedbackOpacity.alpha=e;FeedbackOffset=8*(1-e);});yield return new WaitForSecondsRealtime(2.2f);yield return Animate(.25f,t=>actionFeedbackOpacity.alpha=1-OutQuad(t));actionFeedback.gameObject.SetActive(false);feedbackRoutine=null;
        }
        void LayoutActions()
        {
            var size=((RectTransform)transform).rect.size;float u=Mathf.Min(size.x/720,size.y/1280);Rect box=feedbackRect;box.width=Mathf.Max(box.width,(feedbackTextWidth+32)/u);Place(actionFeedback,box,.3f,FeedbackOffset);actionFeedbackText.rectTransform.sizeDelta=new Vector2(actionFeedback.rect.width-32,actionFeedback.rect.height);actionFeedbackText.rectTransform.anchoredPosition=new Vector2(16,0);
        }
    }
}
