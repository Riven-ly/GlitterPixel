using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace GlitterPixel
{
    public sealed class GlitterGalleryPanelController : GlitterUIPanel
    {
        public GlitterGalleryView view;
        public Button backButton;
        public event Action BackRequested, Hidden;
        public event Action<int> DetailRequested;
        public event Action<IReadOnlyList<GlitterGalleryPreviewLoader.Item>> VisibleItemsRequested;
        bool wired;
        void Awake()=>Wire();
        void Wire()
        {
            if(wired||!view)return;
            view.BackRequested+=Back;view.DetailRequested+=Detail;view.VisibleItemsRequested+=Visible;view.Hidden+=OnHidden;
            if(backButton)backButton.onClick.AddListener(RequestBack);
            wired=true;
        }
        public override void Refresh(object data=null)
        {
            Wire();if(!(data is GlitterGallerySnapshot snapshot))throw new ArgumentException("Gallery requires GlitterGallerySnapshot.",nameof(data));
            view.Show(snapshot);
        }
        public void ApplyPreview(int index,Texture2D texture,string status)=>view.PreviewReady(index,texture,status);
        public void EvictPreview(int index)=>view.PreviewEvicted(index);
        public void SchedulePreviews()=>view.SchedulePreviews();
        public void RequestBack(){if(view)view.RequestBack();}
        void Back()=>BackRequested?.Invoke();
        void Detail(int index)=>DetailRequested?.Invoke(index);
        void Visible(IReadOnlyList<GlitterGalleryPreviewLoader.Item> items)=>VisibleItemsRequested?.Invoke(items);
        void OnHidden()=>Hidden?.Invoke();
        protected override void OnDestroy()
        {
            if(wired)
            {
                if(view){view.BackRequested-=Back;view.DetailRequested-=Detail;view.VisibleItemsRequested-=Visible;view.Hidden-=OnHidden;}
                if(backButton)backButton.onClick.RemoveListener(RequestBack);
            }
            base.OnDestroy();
        }
    }
}
