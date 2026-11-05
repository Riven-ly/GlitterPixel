using System;
using UnityEngine;

namespace GlitterPixel
{
    public sealed class GlitterCompletionPanel : GlitterUIPanel
    {
        [SerializeField] GlitterCompletionView view;
        [SerializeField] GlitterCompletionReplay replay;
        [SerializeField] GlitterCompletionCoinBalance balance;
        public event Action<GlitterCompletionIntent> Requested;
        public event Action<string,float> SoundRequested;
        public event Action<string,Vector2,Vector2> GoldAnchorsChanged;
        public event Action Closed;
        string collectionId;
        bool collecting,continuing,interactionBlocked;
        Vector2 lastFrom,lastTo;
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
            balance.Setup(snapshot.Receipt,snapshot.Wallet);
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
        public void WalletChanged(int wallet)=>balance.WalletChanged(wallet);
        public GlitterGoldFlightData CreateCoinFlight(string receiptId,int amount)
        {
            collectionId=receiptId;collecting=true;
            var source=view.rewardIcon.rectTransform;
            var request=new GlitterGoldFlightData
            {
                ReceiptId=receiptId,Amount=amount,
                ScreenFrom=GlitterUICoordinates.WorldToScreenPoint(source,source.TransformPoint(source.rect.center)),
                ScreenTo=balance.CoinScreenCenter
            };
            view.BeginCoinCollection(amount);view.SetInteractionState(interactionBlocked,true,continuing);
            lastFrom=request.ScreenFrom;lastTo=request.ScreenTo;
            return request;
        }
        void LateUpdate()
        {
            if(!collecting)return;
            var source=view.rewardIcon.rectTransform;
            var from=GlitterUICoordinates.WorldToScreenPoint(source,source.TransformPoint(source.rect.center));
            var to=balance.CoinScreenCenter;
            if((from-lastFrom).sqrMagnitude<.01f&&(to-lastTo).sqrMagnitude<.01f)return;
            lastFrom=from;lastTo=to;GoldAnchorsChanged?.Invoke(collectionId,from,to);
        }
        public void ReceiveCoin(string receiptId,int amount)
        {if(collecting&&receiptId==collectionId)balance.AddArrival(amount);}
        public void FinishCollection(string receiptId,int wallet)
        {
            if(receiptId!=collectionId)return;
            collecting=false;collectionId=null;balance.Release(wallet);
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
