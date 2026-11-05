using System;
using UnityEngine.UI;

namespace GlitterPixel
{
    public sealed class GlitterHomePanel : GlitterUIPanel
    {
        public GlitterHomeView view;
        public Button settingsButton;
        public event Action PlayRequested, GalleryRequested, SettingsRequested;
        bool wired;

        void Awake() => Wire();
        void Wire()
        {
            if(wired||!view)return;
            view.previewButton.onClick.AddListener(Play);
            view.playButton.onClick.AddListener(Play);
            view.galleryButton.onClick.AddListener(OpenGallery);
            if(settingsButton)settingsButton.onClick.AddListener(OpenSettings);
            wired=true;
        }
        public override void Refresh(object data=null)
        {
            Wire();
            if(!(data is GlitterHomeSnapshot snapshot))throw new ArgumentException("Home requires GlitterHomeSnapshot.",nameof(data));
            view.Show(snapshot);
        }
        public void Play(){if(view&&view.Ready&&view.playButton.interactable&&!GlitterArtworkCoordinates.InputBlocked)PlayRequested?.Invoke();}
        public void OpenGallery(){if(view&&view.Ready&&view.galleryButton.interactable&&!GlitterArtworkCoordinates.InputBlocked)GalleryRequested?.Invoke();}
        public void OpenSettings(){if(view&&view.Ready&&!GlitterArtworkCoordinates.InputBlocked)SettingsRequested?.Invoke();}
        protected override void OnDestroy()
        {
            if(wired&&view){view.previewButton.onClick.RemoveListener(Play);view.playButton.onClick.RemoveListener(Play);view.galleryButton.onClick.RemoveListener(OpenGallery);if(settingsButton)settingsButton.onClick.RemoveListener(OpenSettings);}
            base.OnDestroy();
        }
    }
}
