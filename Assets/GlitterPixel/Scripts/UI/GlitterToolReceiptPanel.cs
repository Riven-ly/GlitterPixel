using System;
using UnityEngine;

namespace GlitterPixel
{
    public sealed class GlitterToolReceiptPanel : GlitterUIPanel
    {
        [SerializeField] GlitterToolReceiptView view;
        public event Action<string> Arrived,Finished,Cancelled;
        public event Action<string,float> SoundRequested;
        string grantId;
        int generation;
        void Awake(){view.Arrived+=OnArrived;view.Finished+=OnFinished;view.SoundRequested+=OnSound;}
        public override void Refresh(object data=null)
        {
            if(!(data is GlitterReceiptPanelData snapshot))throw new ArgumentException("ToolReceipt requires a granted reward snapshot.");
            generation++;grantId=snapshot.GrantId;view.Play(snapshot);
        }
        public void UpdateTarget(Vector2 screen,Vector2 sizePixels)=>view.UpdateTarget(screen,sizePixels);
        void OnArrived()=>Arrived?.Invoke(grantId);
        void OnFinished(){int current=generation;var id=grantId;grantId=null;Finished?.Invoke(id);if(current==generation)Hide();}
        void OnSound(string sound,float volume)=>SoundRequested?.Invoke(sound,volume);
        protected override void OnDisable()
        {generation++;if(view)view.Stop();var id=grantId;grantId=null;if(id!=null)Cancelled?.Invoke(id);base.OnDisable();}
        protected override void OnDestroy()
        {if(view){view.Arrived-=OnArrived;view.Finished-=OnFinished;view.SoundRequested-=OnSound;}base.OnDestroy();}
    }
}
