using System;
using UnityEngine;

namespace GlitterPixel
{
    public sealed class GlitterCompletionPanel : GlitterUIPanel
    {
        [SerializeField] GlitterCompletionView view;
        [SerializeField] GlitterCompletionReplay replay;
        public event Action<GlitterCompletionIntent> Requested;
        public event Action<string,float> SoundRequested;
        public event Action<string,Vector2> GoldSourceChanged;
        public event Action Closed;
        public Vector2 CoinSourceScreenCenter
        {
            get
            {
                var source=view.rewardIcon.rectTransform;
                return GlitterUICoordinates.WorldToScreenPoint(source,source.TransformPoint(source.rect.center));
            }
        }
        string collectionId;
        bool collecting,continuing,interactionBlocked;
        Vector2 lastFrom;
        void Awake()
        {
            view.InitialReplayRequested+=ReplayNow;view.SoundRequested+=OnSound;
            view.next.onClick.AddListener(OnContinue);view.replay.onClick.AddListener(OnReplay);
            view.bonus.onClick.AddListener(OnBonus);view.save.onClick.AddListener(OnSave);
            view.share.onClick.AddListener(view.RequestShare);view.shareRequested.AddListener(OnShare);
        }
        public override void Refresh(object data=null)
        {
            if(!(data is GlitterCompletionPanelData snapshot))throw new ArgumentException("Completion requires a completion snapshot.");
            collectionId=null;collecting=continuing=interactionBlocked=false;
            replay.Initialize(snapshot.Board,snapshot.Order,snapshot.Skin,snapshot.GemVariant);
            view.Show(snapshot.Summary,snapshot.Board,snapshot.Receipt,snapshot.OfferBonus,snapshot.RevealCueRemainingSeconds);
        }
        public void ReplayNow()=>replay.Replay();
        public void OnReplay(){if(!CanRequest())return;Requested?.Invoke(GlitterCompletionIntent.Replay);}
        public void OnSave(){if(!CanRequest()||!view.BeginAction(true))return;Requested?.Invoke(GlitterCompletionIntent.Save);}
        public void OnShare(){if(!CanRequest()||!view.BeginAction(false))return;Requested?.Invoke(GlitterCompletionIntent.Share);}
        public void OnBonus(){if(CanRequest()&&view.HasBonus&&view.HasReward)Requested?.Invoke(GlitterCompletionIntent.Bonus);}
        public void OnContinue(){if(CanRequest())Requested?.Invoke(GlitterCompletionIntent.Continue);}
        bool CanRequest()=>view.Ready&&!interactionBlocked&&!collecting&&!continuing;
        public void CompleteAction(bool saving,bool success,string message)=>view.EndAction(saving,success,message);
        public void SetInteractionState(bool blocked,bool navigationRunning)
        {interactionBlocked=blocked;continuing=navigationRunning;view.SetInteractionState(blocked,collecting,continuing);}
        public GlitterGoldFlightData CreateCoinFlight(string receiptId,int amount,Vector2 screenTo)
        {
            collectionId=receiptId;collecting=true;
            var request=new GlitterGoldFlightData
            {
                ReceiptId=receiptId,Amount=amount,
                ScreenFrom=CoinSourceScreenCenter,
                ScreenTo=screenTo
            };
            view.BeginCoinCollection(amount);view.SetInteractionState(interactionBlocked,true,continuing);
            lastFrom=request.ScreenFrom;
            return request;
        }
        void LateUpdate()
        {
            if(!collecting)return;
            var from=CoinSourceScreenCenter;
            if((from-lastFrom).sqrMagnitude<.01f)return;
            lastFrom=from;GoldSourceChanged?.Invoke(collectionId,from);
        }
        public void FinishCollection(string receiptId)
        {
            if(receiptId!=collectionId)return;
            collecting=false;collectionId=null;
            view.SetInteractionState(interactionBlocked,false,continuing);
        }
        void OnSound(string path,float volume)=>SoundRequested?.Invoke(path,volume);
        protected override void OnDisable()
        {if(view)view.Hide();if(replay)replay.Release();collecting=continuing=false;collectionId=null;Closed?.Invoke();base.OnDisable();}
        protected override void OnDestroy()
        {
            if(view)
            {
                view.InitialReplayRequested-=ReplayNow;view.SoundRequested-=OnSound;
                view.next.onClick.RemoveListener(OnContinue);view.replay.onClick.RemoveListener(OnReplay);
                view.bonus.onClick.RemoveListener(OnBonus);view.save.onClick.RemoveListener(OnSave);
                view.share.onClick.RemoveListener(view.RequestShare);view.shareRequested.RemoveListener(OnShare);
            }
            base.OnDestroy();
        }
    }
}
