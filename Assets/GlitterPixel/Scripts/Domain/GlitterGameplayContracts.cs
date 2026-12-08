using System;
using UnityEngine;

namespace GlitterPixel
{
    public enum GlitterTutorialFlag
    {
        TutorialDone, ZoomTutorialDone, NavigationDone, NavigationSuppressedOnUpgrade,
        AutoColorExplained, DoubleTapPending, DoubleTapHandled, DoubleTapLearned,
        ZoomHintShown, PinchZoomed, ZoomButtonsShown, ZoomButtonUsed, StyleTipShown, DifficultyUpShown
    }

    public interface IGlitterTutorialProgress
    {
        bool Read(GlitterTutorialFlag flag);
        void Mark(GlitterTutorialFlag flag, bool value = true);
        bool HasToolRecord(string id);
        void AddToolRecord(string id);
        int NavigationVersion { get; }
        void SetNavigationVersion(int version);
    }

    public sealed class GlitterFillCommitted
    {
        public long SessionId, OperationId, RequestId;
        public int Seed, Group;
        public string Tool;
        public int[] Targets;
    }

    public sealed class GlitterFillArrived
    {
        public long SessionId, OperationId;
        public int[] Cells;
    }

    public sealed class GlitterColorCompleted
    {
        public int Group, CompletedBlocks, JudgmentTier;
    }

    public sealed class GlitterColorRewardGranted
    {
        public long SessionId;
        public string LevelId;
        public int Group, Amount, WalletBefore, WalletAfter;
    }

    public sealed class GlitterCompletionData
    {
        public long SessionId;
        public int LevelIndex, Wallet;
        public GlitterBoard Board;
        public int[] Order;
        public string Skin, GemVariant;
        public GlitterCompletionSummary Summary;
        public GlitterCompletionReceipt Receipt;
        public bool OfferBonus;
    }

    /// <summary>Gameplay rules and persisted progress. No view objects or screen coordinates.</summary>
    public interface IGlitterGameplaySession
    {
        long SessionId { get; }
        GlitterState State { get; }
        GlitterConfig Config { get; }
        GlitterLevel CurrentLevel { get; }
        int LevelIndex { get; }
        int UnlockedLevel { get; }
        int Selected { get; }
        int Coins { get; }
        string Skin { get; }
        string GemVariant { get; }
        bool Sound { get; }
        bool Vibration { get; }
        bool Highlight { get; }
        bool AutoSwitch { get; }
        bool WasSavedAttempt { get; }
        bool HasCompletedBoard { get; }
        bool IsGameplayActive { get; }
        double AttemptElapsed { get; }
        int HintUses { get; }
        IGlitterTutorialProgress Tutorials { get; }
        int CountTool(string id);
        event Action<GlitterFillCommitted> FillCommitted;
        event Action<GlitterFillArrived> FillArrived;
        event Action<GlitterColorCompleted> ColorCompleted;
        event Action<GlitterColorRewardGranted> ColorRewardGranted;
        event Action<int> SelectionChanged;
        event Action InventoryChanged;
        event Action<int> WalletChanged;
        event Action PreferencesChanged;
        event Action LevelLoaded;
        event Action BoardFilled;
        void SelectGroup(int group, bool manual);
        bool TryFill(int seed, string tool, long requestId);
        long BeginTool(string id, int cell);
        bool CommitTool(long token);
        void CancelTool(long token);
        long BeginHint(int cell);
        bool CommitHint(long token);
        void CancelHint(long token);
        void AcknowledgeArrival(long sessionId, long operationId, int[] cells);
        void SettlePending();
        GlitterCompletionData FinalizeCompletion();
        void Save();
        void Restart();
    }

    // Independent pages receive semantic data; the reference is to a business port, never another view.
    public sealed class GlitterGameplayPageData
    {
        public bool Resume;
        public bool DeferStartGuides;
        public IGlitterGameplaySession Session;
        public IGlitterAudioFeedback Audio;
    }

    public interface IGlitterAudioFeedback
    {
        void Play(string resource, float gain = 1);
        void StartLoop(string resource, float gain = 1);
        void StopLoop();
        void PlayTool(string resource, float gain = 1);
        void StopTool();
        void SetToolGain(float gain);
        void PlayCompletion(string resource, float gain = 1);
        void StopCompletion();
        void VibrateCoin();
    }

    public readonly struct GlitterScreenTarget
    {
        public readonly Vector2 Center, Size;
        public GlitterScreenTarget(Vector2 center, Vector2 size) { Center = center; Size = size; }
    }
}
