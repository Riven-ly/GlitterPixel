using System;
using UnityEngine.UI;

namespace GlitterPixel
{
    public sealed class GlitterArtworkDetailPanel : GlitterUIPanel
    {
        public GlitterGalleryDetailView view;
        public Button closeButton;
        public event Action BackRequested, RetryRequested, SaveRequested, ShareRequested, Hidden;
        bool wired;
        void Awake()=>Wire();
        void Wire()
        {
            if(wired||!view)return;
            view.BackRequested+=Back;view.RetryRequested+=Retry;view.SaveRequested+=Save;view.ShareRequested+=Share;view.Hidden+=OnHidden;
            if(closeButton)closeButton.onClick.AddListener(Close);
            view.retry.onClick.AddListener(RequestRetry);view.save.onClick.AddListener(SaveArtwork);view.share.onClick.AddListener(ShareArtwork);
            wired=true;
        }
        public override void Refresh(object data=null)
        {
            Wire();if(!(data is GlitterArtworkDetailSnapshot snapshot))throw new ArgumentException("Artwork detail requires GlitterArtworkDetailSnapshot.",nameof(data));
            view.Show(snapshot);
        }
        public void Close()=>view.Close();
        public void RequestRetry()=>view.Retry();
        public void SaveArtwork()=>view.SaveArtwork();
        public void ShareArtwork()=>view.ShareArtwork();
        void Back()=>BackRequested?.Invoke();
        void Retry()=>RetryRequested?.Invoke();
        void Save()=>SaveRequested?.Invoke();
        void Share()=>ShareRequested?.Invoke();
        void OnHidden()=>Hidden?.Invoke();
        protected override void OnDestroy()
        {
            if(wired&&view){view.BackRequested-=Back;view.RetryRequested-=Retry;view.SaveRequested-=Save;view.ShareRequested-=Share;view.Hidden-=OnHidden;if(closeButton)closeButton.onClick.RemoveListener(Close);view.retry.onClick.RemoveListener(RequestRetry);view.save.onClick.RemoveListener(SaveArtwork);view.share.onClick.RemoveListener(ShareArtwork);}
            base.OnDestroy();
        }
    }
}
