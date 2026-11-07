using System;
using UnityEngine;

namespace GlitterPixel
{
    public enum GlitterCompletionIntent { Replay, Save, Share, Bonus, Continue }
    public enum GlitterSettingId { Sound, Vibration, Highlight, AutoSwitch, Music }

    public sealed class GlitterCompletionPanelData
    {
        public GlitterCompletionSummary Summary;
        public GlitterCompletionReceipt Receipt;
        public GlitterBoard Board;
        public int[] Order = Array.Empty<int>();
        public string Skin = "gem", GemVariant = "single";
        public bool OfferBonus;
        public int Wallet;
        public float RevealCueRemainingSeconds;
    }

    public sealed class GlitterGoldFlightData
    {
        public string ReceiptId;
        public int Amount;
        public Vector2 ScreenFrom, ScreenTo;
    }

    public sealed class GlitterSettingsPanelData
    {
        public bool Sound, Vibration, Highlight, AutoSwitch, Music;
        public bool Value(GlitterSettingId setting) => setting == GlitterSettingId.Music ? Music : setting == GlitterSettingId.Sound ? Sound :
            setting == GlitterSettingId.Vibration ? Vibration : setting == GlitterSettingId.Highlight ? Highlight : AutoSwitch;
    }

    public sealed class GlitterSkinPanelData
    {
        public string SelectedSkin = "gem", GemVariant = "single", UnavailableReason = "";
    }

    public sealed class GlitterPurchasePanelData
    {
        public string ToolId, Title, Description;
        public Sprite Icon;
        public int Quantity, Price, Coins;
        public bool FreeAvailable = true;
        public bool UseRewardedAd = true;
    }

    public sealed class GlitterUnlockPanelData
    {
        public string ToolId, Title, Description;
        public Sprite Icon;
    }

    public sealed class GlitterReceiptPanelData
    {
        public string GrantId, ToolId;
        public int Amount;
        public Sprite Icon;
        public Vector2 TargetScreen, TargetSizePixels;
    }

    public sealed class GlitterFloatingPanelData
    {
        public string OfferId;
        public int Amount;
        public float Duration = 10;
        public Vector2 ScreenAnchor;
        public bool UseRewardedAd;
    }

    // Geometry conversion belongs to the view's own RectTransform and Canvas hierarchy.
    public static class GlitterPanelGeometry
    {
        public static Vector2 Point(RectTransform root, Vector2 screen)
        {
            GlitterUICoordinates.ScreenPointToLocalPointInRectangle(root, screen, out var local);
            return new Vector2(local.x - root.rect.xMin, root.rect.yMax - local.y);
        }

        public static Vector2 Screen(RectTransform root, Vector2 point) => GlitterUICoordinates.WorldToScreenPoint(root,
            root.TransformPoint(new Vector2(root.rect.xMin + point.x, root.rect.yMax - point.y)));

        public static float Unit(RectTransform root) => Mathf.Min(root.rect.width / 1080, root.rect.height / 1920);
    }
}
