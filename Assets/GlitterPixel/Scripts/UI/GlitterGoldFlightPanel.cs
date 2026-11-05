using System;
using UnityEngine;

namespace GlitterPixel
{
    public sealed class GlitterGoldFlightPanel : GlitterUIPanel
    {
        [SerializeField] GlitterCompletionCoinFlight view;
        public event Action<string,int> Arrived;
        public event Action<string> Finished;
        public event Action<string> Cancelled;
        public event Action<string,float> SoundRequested;
        string receiptId;
        void Awake(){view.Arrived+=OnArrived;view.Finished+=OnFinished;view.SoundRequested+=OnSound;}
        public override void Refresh(object data=null)
        {
            if(!(data is GlitterGoldFlightData request))throw new ArgumentException("GoldFlight requires a value-only flight request.");
            receiptId=request.ReceiptId;view.Play(request.Amount,request.ScreenFrom,request.ScreenTo);
        }
        public void UpdateDestination(Vector2 screen)=>view.UpdateDestination(screen);
        public void UpdateAnchors(string id,Vector2 from,Vector2 to){if(id==receiptId)view.UpdateAnchors(from,to);}
        public void Cancel(string id){if(id==receiptId){view.Stop();Hide();}}
        void OnArrived(int amount)=>Arrived?.Invoke(receiptId,amount);
        void OnFinished(){var id=receiptId;receiptId=null;Finished?.Invoke(id);}
        void OnSound(string path,float volume)=>SoundRequested?.Invoke(path,volume);
        protected override void OnDisable()
        {if(view)view.Stop();var id=receiptId;receiptId=null;if(id!=null)Cancelled?.Invoke(id);base.OnDisable();}
        protected override void OnDestroy()
        {if(view){view.Arrived-=OnArrived;view.Finished-=OnFinished;view.SoundRequested-=OnSound;}base.OnDestroy();}
    }
}
