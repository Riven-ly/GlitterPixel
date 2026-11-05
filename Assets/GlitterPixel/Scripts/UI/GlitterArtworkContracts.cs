using System;
using UnityEngine;

namespace GlitterPixel
{
    [Serializable]
    public sealed class GlitterHomeSnapshot
    {
        public int Index, Coins;
        public bool Hard, Busy;
        public string Skin = "gem";
        public GlitterState PreviewState;
    }

    public sealed class GlitterGallerySnapshot
    {
        public GlitterGalleryEntry[] Entries = Array.Empty<GlitterGalleryEntry>();
        public bool InputBlocked;
    }

    /// <summary>Presentation values. The repository owns Image; a view only borrows it until the next update or close.</summary>
    public sealed class GlitterArtworkDetailSnapshot
    {
        public int Index;
        public Texture2D Image;
        public bool Loading, ActionsAvailable, ActionBusy;
        public string Feedback;
        public bool FeedbackSuccess;
    }

    // No global canvas or application reference: every page resolves its own logical space.
    internal static class GlitterArtworkCoordinates
    {
        internal static Vector2 Point(RectTransform space, Vector2 screenPoint)
        {
            GlitterUICoordinates.ScreenPointToLocalPointInRectangle(space, screenPoint, out var point);
            return new Vector2(point.x - space.rect.xMin, space.rect.yMax - point.y);
        }

        internal static bool InputBlocked => GlitterUIPanel.AnyBlockingOverlay;
    }
}
