using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Threading;

namespace GlitterPixel
{
    public sealed class GlitterToolGrant
    {
        public string Id, Tool;
        public int Amount, PreviousCount;
        public bool Purchased;
    }

    /// <summary>Owns game rules and persisted state. Presentation never writes the profile or commits cells.</summary>
    public sealed partial class GlitterGameSession : IGlitterGameplaySession, IGlitterTutorialProgress, IDisposable
    {
        public const int CompletionCurrencyUnitScale = 100;
        public const int ColorCompletionReward = 10;
        const int LuckyBonusLimit = 3;
        sealed class Authorization { public long Session; public string Tool; public int Cell; }
        sealed class FillOperation { public long Session; public readonly HashSet<int> Pending = new HashSet<int>(); }
        readonly Dictionary<long, Authorization> tools = new Dictionary<long, Authorization>();
        readonly Dictionary<long, Authorization> hints = new Dictionary<long, Authorization>();
        readonly Dictionary<long, FillOperation> operations = new Dictionary<long, FillOperation>();
        readonly GlitterJudgmentStreak judgment = new GlitterJudgmentStreak();
        readonly GlitterOnePassColors onePass = new GlitterOnePassColors();
        readonly GlitterProgressSaveQueue saves = new GlitterProgressSaveQueue();
        readonly GlitterLevelPreparation preparation = new GlitterLevelPreparation();
        GlitterLevelSave record;
        long nextToken, nextOperation;
        int combo, skinRevision, levelStepCount;
        bool disposed, savePending, boardFilled, finalized;
        double checkpoint;
        string skin, variant;
        GlitterCompletionData completion;
        GlitterLevel currentLevel, currentSource, preparedReplaySource;
        int preparedReplayIndex = -1;

        public GlitterConfig Config { get; }
        public GlitterPlayer Player { get; }
        public GlitterLevel[] Levels { get; }
        public GlitterProgressStore ProgressStore { get; }
        public GlitterArtworkCache ArtworkCache { get; }
        public GlitterArtworkJob CurrentArtworkJob { get; private set; }
        public GlitterLaunchEntries LaunchEntries { get; }
        public string ProfileDirectory { get; }
        public long SessionId { get; private set; }
        public GlitterState State { get; private set; }
        public GlitterLevel CurrentLevel => State == null ? null : currentLevel;
        public string CurrentArtworkLevelId => currentSource?.level_id;
        public int LevelIndex { get; private set; }
        public bool UsesRewardedAds => LevelIndex + 1 >= Math.Max(1, Config.AdStartLevel);
        public int UnlockedLevel => Player.currentLevel + 1;
        public int Selected { get; private set; } = -1;
        public int Coins => Player.coins;
        public string Skin => skin ?? Player.skin;
        public string GemVariant => variant ?? Player.gemVariant;
        public bool Music => Player.music;
        public bool Sound => Player.sound;
        public bool Vibration => Player.vibration;
        public bool Highlight => Player.highlight;
        public bool AutoSwitch => Player.autoSwitch;
        public bool WasSavedAttempt { get; private set; }
        public bool HasCompletedBoard => State != null && State.Complete;
        public bool IsGameplayActive { get; private set; }
        public bool Paused { get; private set; }
        public bool InputBlocked { get; private set; }
        public double AttemptElapsed => record?.elapsed ?? 0;
        public int HintUses => record?.hintUses ?? 0;
        public bool ProgressContextActive => IsGameplayActive;
        public IGlitterTutorialProgress Tutorials => this;
        public int NavigationVersion => Player.navigationVersion;

        public event Action<GlitterFillCommitted> FillCommitted;
        public event Action<GlitterFillArrived> FillArrived;
        public event Action<GlitterColorCompleted> ColorCompleted;
        public event Action<GlitterColorRewardGranted> ColorRewardGranted;
        public event Action<int> SelectionChanged;
        public event Action InventoryChanged, PreferencesChanged, LevelLoaded, BoardFilled;
        public event Action<int> WalletChanged;

        public GlitterGameSession()
        {
            Config = GlitterConfig.Load();
            Player = GlitterPlayer.Load(Config);
            ProfileDirectory = Path.GetDirectoryName(Player.ProfilePath);
            ArtworkCache = new GlitterArtworkCache(ProfileDirectory);
            ProgressStore = new GlitterProgressStore(ProfileDirectory, Player, ArtworkCache);
            Levels = ProgressStore.LoadCampaign();
            LaunchEntries = new GlitterLaunchEntries(Player, Player.Save);
            bool userArguments = false;
            foreach (string argument in Environment.GetCommandLineArgs())
            {
                if (argument == "--") { userArguments = true; continue; }
                if (userArguments && argument.StartsWith("--skin-entry=", StringComparison.Ordinal))
                    LaunchEntries.Apply(argument.Substring("--skin-entry=".Length));
            }
        }

        public int ResolveResumeIndex()
        {
            int index = Math.Max(0, Math.Min(Player.currentLevel, int.MaxValue - 1));
            // Earlier saves stopped at the catalog finale and stored a separate replay ID.
            if (!string.IsNullOrEmpty(Player.campaignReplayLevelId) ||
                index == Levels.Length - 1 && Player.IsLevelCompleted(Levels[index].level_id))
            {
                while (index < Levels.Length && Player.IsLevelCompleted(Levels[index].level_id)) index++;
                Player.currentLevel = index;
                Player.campaignReplayLevelId = "";
                Player.Save();
            }
            while (index < int.MaxValue - 1)
            {
                if (index >= Levels.Length && !Player.levels.Any(saved => saved.id == ReplayLevelId(index))) break;
                var level = ResolveLevel(index, out var source);
                var saved = Player.Level(level);
                var board = preparation.Load(source);
                if (!new GlitterState(board, ProgressStore.Load(level, board, saved).Order).Complete) break;
                Player.RecordCompletion(saved, index);
                Player.Save();
                index = Player.currentLevel;
            }
            return index;
        }

        static string ReplayLevelId(int index) => "campaign_replay_" + (index + 1).ToString(System.Globalization.CultureInfo.InvariantCulture);

        GlitterLevel ResolveLevel(int index, out GlitterLevel source)
        {
            if (index < Levels.Length) return source = Levels[index];

            string id = ReplayLevelId(index);
            string savedArtwork = Player.levels.FindLast(saved => saved.id == id)?.artwork;
            source = Array.Find(Levels, level => level.artwork_id == savedArtwork) ?? PickReplaySource(index);
            return new GlitterLevel
            {
                level_id = id,
                artwork_id = source.artwork_id,
                grid_width = source.grid_width,
                grid_height = source.grid_height,
                difficulty = source.difficulty,
                fill_steps = source.fill_steps,
                artwork_revision = source.artwork_revision
            };
        }

        GlitterLevel PickReplaySource(int index)
        {
            if (preparedReplayIndex == index) return preparedReplaySource;

            // Keep the existing late-campaign pool when the catalog has enough boards.
            int first = Levels.Length > 100 ? 100 : 0;
            int previous = Array.IndexOf(Levels, currentSource);
            bool avoidPrevious = previous >= first && Levels.Length - first > 1;
            int pick = UnityEngine.Random.Range(first, Levels.Length - (avoidPrevious ? 1 : 0));
            if (avoidPrevious && pick >= previous) pick++;
            preparedReplayIndex = index;
            return preparedReplaySource = Levels[pick];
        }

        public GlitterPreparedBoard PrepareLevel(int index)
        {
            ResolveLevel(index, out var source);
            return preparation.Request(source);
        }

        public void LoadLevel(int index, bool gameplay = true)
        {
            Save(); EndProgress();
            LaunchEntries.Release(this); if (gameplay) LaunchEntries.Acquire(this);
            SessionId++; tools.Clear(); hints.Clear(); operations.Clear();
            LevelIndex = Math.Max(0, Math.Min(index, int.MaxValue - 1));
            var level = ResolveLevel(LevelIndex, out var source);
            record = Player.Level(level);
            var raw = preparation.Load(source);
            currentLevel = level;
            currentSource = source;
            State = new GlitterState(raw, ProgressStore.Load(level, raw, record).Order);
            if (gameplay && !State.Complete && record.luckyBonusAtElapsed <= 0f)
                ScheduleLuckyBonus();
            levelStepCount = 0;
            RememberLoadedColorRewards();
            record.order = State.Order.ToArray();
            WasSavedAttempt = !record.completed && !record.lastAttemptReplayed && (record.attempted || record.elapsed > 0 || record.hintUses > 0);
            if (gameplay) { record.attempted = true; record.lastAttemptReplayed = false; }
            IsGameplayActive = gameplay; InputBlocked = false; boardFilled = false; finalized = false; completion = null;
            CurrentArtworkJob = null; combo = skinRevision = 0; checkpoint = 0;
            var style = State.Complete && gameplay ? ArtworkCache.ResolveStyle(level, record) : new GlitterCompletedStyle(Player.skin, Player.gemVariant, false);
            skin = style.Skin; variant = style.Variant;
            judgment.Reset(); onePass.Restore(record.onePass ?? new GlitterOnePassSnapshot(), level.CacheFingerprint, raw.Pixels.Select(p => p.Count).ToArray(), State.GroupCount);
            Selected = onePass.ActiveGroup >= 0 ? onePass.ActiveGroup : State.NextGroup(-1);
            saves.Begin();
            if (gameplay)
            {
                StoreOnePass();
                OtherSdkManager.Instance.CustomEvent("level_start", "level_id", LevelIndex + 1);
            }
            LevelLoaded?.Invoke();
        }

        void RememberLoadedColorRewards()
        {
            if (record.rewardedColorGroups == null) record.rewardedColorGroups = new List<int>();
            bool changed = false;
            for (int group = 0; group < State.Board.Pixels.Length; group++)
            {
                if ((!record.completed && !State.IsComplete(group)) || record.rewardedColorGroups.Contains(group)) continue;
                record.rewardedColorGroups.Add(group); changed = true;
            }
            // Loaded completions are not new rewards, including a replay of an already completed level.
            if (changed) Player.Save();
        }

        public void Tick(float seconds)
        {
            if (disposed) return;
            preparation.Tick(); ArtworkCache.Tick(); saves.Tick();
            TickFloating(seconds);
            if (savePending && IsGameplayActive && State != null)
            { savePending = false; saves.Enqueue(Payload()); }
            if (IsGameplayActive && !Paused && !InputBlocked && State != null && !State.Complete)
                record.elapsed += Math.Max(0, seconds);
            checkpoint += Math.Max(0, seconds);
            if (checkpoint >= 10) { checkpoint = 0; Save(); }
        }

        public void SetPaused(bool paused) { Paused = paused; if (paused) Save(); }
        public void SetInputBlocked(bool blocked) => InputBlocked = blocked;
        public void SetGameplayActive(bool active)
        {
            if (IsGameplayActive == active) return;
            if (!active) { Save(); EndProgress(); }
            else { saves.Begin(); IsGameplayActive = true; }
        }
        public int CountTool(string id) => Player.Count(id);
        public bool ToolUnlocked(string id) => Math.Max(Player.currentLevel + 1, LevelIndex + 1) >= Config.Unlock(id);

        public void SelectGroup(int group, bool manual)
        {
            if (State == null || group < -1 || group >= State.Board.Pixels.Length || group >= 0 && State.Hidden[group]) return;
            if (onePass.SelectColor(group, manual)) { if (manual) combo = 0; StoreOnePass(); Player.Save(); }
            judgment.SelectColor(group); Selected = group; SelectionChanged?.Invoke(group);
        }

        public bool TryFill(int seed, string tool, long requestId)
        {
            if (!CanAct || !State.CanFill(seed) || !string.IsNullOrEmpty(tool) || State.Board.Groups[seed] != Selected) return false;
            return CommitFill(GlitterRules.Connected(State, seed), seed, "", requestId);
        }

        bool CanAct => IsGameplayActive && !Paused && !InputBlocked && State != null && !State.Complete;
        public long BeginTool(string id, int cell)
        {
            if (!CanAct || id == "hint" || !ToolUnlocked(id) || Player.Count(id) <= 0 || !State.CanFill(cell)) return 0;
            long token = ++nextToken; tools.Add(token, new Authorization { Session = SessionId, Tool = id, Cell = cell }); return token;
        }
        public bool CommitTool(long token)
        {
            if (!tools.TryGetValue(token, out var authorization)) return false;
            tools.Remove(token);
            if (authorization.Session != SessionId || !CanAct || !State.CanFill(authorization.Cell) || Player.Count(authorization.Tool) <= 0) return false;
            var targets = GlitterRules.ToolTargets(State, authorization.Tool, authorization.Cell);
            if (targets.Count == 0) return false;
            Player.Change(authorization.Tool, -1); Player.Save();
            Tutorials.AddToolRecord("use_" + authorization.Tool); InventoryChanged?.Invoke();
            return CommitFill(targets, authorization.Cell, authorization.Tool, token);
        }
        public void CancelTool(long token) => tools.Remove(token);
        public long BeginHint(int cell)
        {
            if (!CanAct || !ToolUnlocked("hint") || Player.hints <= 0 || !State.CanFill(cell)) return 0;
            long token = ++nextToken; hints.Add(token, new Authorization { Session = SessionId, Tool = "hint", Cell = cell }); return token;
        }
        public bool CommitHint(long token)
        {
            if (!hints.TryGetValue(token, out var authorization)) return false;
            hints.Remove(token);
            if (authorization.Session != SessionId || !CanAct || !State.CanFill(authorization.Cell) || Player.hints <= 0) return false;
            Player.hints--; record.hintUses++; Player.Save();
            ReportLevelStep("hint");
            InventoryChanged?.Invoke();
            return true;
        }
        public void CancelHint(long token) => hints.Remove(token);

        void ReportLevelStep(string tool)
        {
            int levelId = LevelIndex + 1;
            OtherSdkManager.Instance.CustomEvent("level_step", "level_id", levelId, "step_count", ++levelStepCount);
            int propId;
            switch (tool)
            {
                case "hint": propId = 1; break;
                case "bomb": propId = 2; break;
                case "magic": propId = 3; break;
                default: return;
            }
            OtherSdkManager.Instance.CustomEvent("prop_use", "level_id", levelId, "prop_id_number", propId);
        }

        bool CommitFill(List<int> source, int seed, string tool, long requestId, bool reportAnalytics = true)
        {
            var targets = source.Where(State.CanFill).GroupBy(cell => State.Board.Groups[cell]).SelectMany(group => group).ToArray();
            if (targets.Length == 0) return false;
            int primary = State.Board.Groups[seed];
            var before = targets.Select(cell => (int)State.Board.Groups[cell]).Distinct().ToDictionary(group => group, group => State.GroupCount[group]);
            foreach (int cell in targets) State.Commit(cell);
            if (tool.Length == 0)
            {
                judgment.RecordBlock(primary, State.IsComplete(primary));
                if (LevelIndex >= 1 && judgment.UnassignedCompletedCount(primary) >= 6) judgment.SetCompletedTier(primary, ++combo);
            }
            foreach (int group in before.Keys)
            { onePass.BeginFill(group, before[group], tool.Length == 0 || group == Selected); onePass.FinishFill(group, State.IsComplete(group)); }
            StoreOnePass(); QueueSave();
            long operationId = ++nextOperation;
            var operation = new FillOperation { Session = SessionId }; foreach (int cell in targets) operation.Pending.Add(cell);
            operations.Add(operationId, operation);
            if (reportAnalytics) ReportLevelStep(tool);
            FillCommitted?.Invoke(new GlitterFillCommitted { SessionId = SessionId, OperationId = operationId, RequestId = requestId, Seed = seed, Group = primary, Tool = tool, Targets = targets });
            return true;
        }

        public void AcknowledgeArrival(long sessionId, long operationId, int[] cells)
        {
            if (sessionId != SessionId || cells == null || !operations.TryGetValue(operationId, out var operation) || operation.Session != sessionId) return;
            var arrived = new List<int>();
            foreach (int cell in cells) if (operation.Pending.Remove(cell) && State.Arrive(cell)) arrived.Add(cell);
            if (operation.Pending.Count == 0) operations.Remove(operationId);
            if (arrived.Count == 0) return;
            FillArrived?.Invoke(new GlitterFillArrived { SessionId = SessionId, OperationId = operationId, Cells = arrived.ToArray() });
            foreach (int group in arrived.Select(cell => (int)State.Board.Groups[cell]).Distinct())
            {
                if (State.Hidden[group] || !State.IsComplete(group) || State.VisibleCount[group] < State.Board.Pixels[group].Count) continue;
                State.Hidden[group] = true;
                GrantColorReward(group);
                ColorCompleted?.Invoke(new GlitterColorCompleted { Group = group, CompletedBlocks = judgment.TakeCompletedCount(group), JudgmentTier = judgment.TakeCompletedTier(group) });
                if (!AutoSwitch && Selected == group) { Selected = -1; SelectionChanged?.Invoke(-1); }
            }
            if (!boardFilled && State.Complete && State.Visible >= State.Board.Total) { boardFilled = true; BoardFilled?.Invoke(); }
        }

        void GrantColorReward(int group)
        {
            if (record.rewardedColorGroups.Contains(group)) return;
            int before = Player.coins;
            record.rewardedColorGroups.Add(group); Player.coins += ColorCompletionReward;
            Player.Save();
            // Let presentation hold the prior HUD balance before the normal wallet notification.
            ColorRewardGranted?.Invoke(new GlitterColorRewardGranted
            {
                SessionId = SessionId, LevelId = CurrentLevel.level_id, Group = group,
                Amount = ColorCompletionReward, WalletBefore = before, WalletAfter = Player.coins
            });
            WalletChanged?.Invoke(Player.coins);
        }

        public void SettlePending()
        {
            foreach (var pending in operations.Select(pair => new { pair.Key, Cells = pair.Value.Pending.ToArray() }).ToArray())
                AcknowledgeArrival(SessionId, pending.Key, pending.Cells);
            State?.Settle();
        }

#if UNITY_EDITOR
        public bool DebugCompleteColor()
        {
            if (!IsGameplayActive || State == null || finalized) return false;
            int group = Selected >= 0 && !State.IsComplete(Selected) ? Selected : State.NextGroup(-1);
            if (group < 0) return false;
            var targets = State.Board.Pixels[group].Where(State.CanFill).ToList();
            if (targets.Count == 0) return false;
            // Use immediate arrivals while retaining normal color rewards and completion events.
            return CommitFill(targets, targets[0], "magic", 0, reportAnalytics: false);
        }

        public bool DebugCompleteLevel()
        {
            if (!IsGameplayActive || State == null || finalized) return false;
            // The Editor command also works while the Game view does not have focus.
            for (int group = 0; group < State.Board.Pixels.Length; group++)
            {
                var targets = State.Board.Pixels[group].Where(State.CanFill).ToList();
                if (targets.Count > 0) CommitFill(targets, targets[0], "", 0, reportAnalytics: false);
            }
            SettlePending();
            return State.Complete && State.Visible >= State.Board.Total;
        }
#endif

        public GlitterCompletionData FinalizeCompletion()
        {
            if (State == null || !State.Complete || State.Visible < State.Board.Total) return null;
            if (finalized) return completion;
            finalized = true;
            if (string.IsNullOrEmpty(record.completionSkin))
            {
                record.completionSkin = Skin; record.completionVariant = Skin == "gem" ? GemVariant : GlitterArtworkCache.DefaultVariant(Skin); record.completionStyleInferred = false;
            }
            var frozen = ArtworkCache.ResolveStyle(CurrentLevel, record);
            CurrentArtworkJob = ArtworkCache.Ensure(CurrentLevel, State.Board, frozen.Skin);
            var summary = new GlitterCompletionSummary(record.elapsed, CurrentLevel.fill_steps, Config.AverageFillStepSeconds, onePass.MaxCombo, onePass.Grade, Skin, UnityEngine.Random.Range);
            record.luckyBonusCount = 0;
            record.luckyBonusAtElapsed = 0f;
            Player.RecordCompletion(record, LevelIndex);
            Save(); Player.Save(); WalletChanged?.Invoke(Player.coins);
            completion = new GlitterCompletionData { SessionId = SessionId, LevelIndex = LevelIndex, Board = State.Board, Order = State.Order.ToArray(), Skin = Skin, GemVariant = GemVariant, Summary = summary, Wallet = Player.coins };
            if (boardFilled)
                OtherSdkManager.Instance.CustomEvent("level_complete", "level_id", LevelIndex + 1);
            if (LevelIndex < int.MaxValue - 1) PrepareLevel(LevelIndex + 1);
            return completion;
        }

        public bool BeginCompletionReward(GlitterCompletionData data)
        {
            if (disposed || !finalized || data == null || !ReferenceEquals(data, completion) ||
                data.SessionId != SessionId || State == null || !State.Complete || State.Visible < State.Board.Total) return false;
            var receipt = new GlitterCompletionReceipt
            {
                version = 1, level_id = CurrentLevel.level_id,
                @base = RollCashReward(), ad_multiplier = CashRewardMultiplier
            };
            Player.coins = checked(Player.coins + receipt.@base);
            data.Receipt = receipt;
            data.OfferBonus = true;
            data.Wallet = Player.coins;
            Player.Save(); WalletChanged?.Invoke(Player.coins);
            return true;
        }

        public bool CollectCompletion(bool bonus, out int amount)
        {
            amount = 0;
            var receipt = completion?.Receipt;
            if (!finalized || receipt == null || receipt.settled) return false;
            if (!bonus && !UsesRewardedAds) return false;
            if (bonus)
            {
                if (!receipt.ClaimBonus(ref Player.coins)) return false;
                amount = receipt.@base * receipt.ad_multiplier;
            }
            else { receipt.settled = true; amount = receipt.@base; }
            Player.Save(); WalletChanged?.Invoke(Player.coins); return true;
        }

        int CashRewardMultiplier => LevelIndex < 2 ? 3 : 10;

        static int RollCashReward() => UnityEngine.Random.Range(200, 301);

        void ScheduleLuckyBonus() => record.luckyBonusAtElapsed = record.elapsed + UnityEngine.Random.Range(45f, 60f);

        bool CanOfferLuckyBonus => !disposed && IsGameplayActive && !InputBlocked &&
            State != null && !State.Complete && record != null && record.luckyBonusCount < LuckyBonusLimit;

        internal bool IsTimedLuckyBonusReady => CanOfferLuckyBonus && !Paused && record.elapsed >= record.luckyBonusAtElapsed;

        public bool TryOfferLuckyBonus(out int normalReward, out int fullReward)
        {
            normalReward = fullReward = 0;
            if (!IsTimedLuckyBonusReady) return false;

            CreateLuckyBonusOffer(out normalReward, out fullReward);
            return true;
        }

        void CreateLuckyBonusOffer(out int normalReward, out int fullReward)
        {
            record.luckyBonusCount++;
            ScheduleLuckyBonus();
            Player.Save();
            normalReward = RollCashReward();
            fullReward = normalReward * CashRewardMultiplier;
        }

#if UNITY_EDITOR
        public int DebugLuckyBonusOffersRemaining => Math.Max(0, LuckyBonusLimit - (record?.luckyBonusCount ?? 0));
        public float DebugLuckyBonusSecondsRemaining => record == null ? 0f : Math.Max(0f, record.luckyBonusAtElapsed - record.elapsed);
        internal bool CanDebugOfferLuckyBonus => CanOfferLuckyBonus;

        internal bool TryDebugOfferLuckyBonus(out int normalReward, out int fullReward)
        {
            normalReward = fullReward = 0;
            if (!CanDebugOfferLuckyBonus) return false;

            // The Game view may lose focus when the editor button is clicked.
            CreateLuckyBonusOffer(out normalReward, out fullReward);
            return true;
        }
#endif

        public void GrantCashBonus(int cents)
        {
            if (disposed || cents <= 0) return;
            Player.coins = checked(Player.coins + cents);
            Player.Save(); WalletChanged?.Invoke(Player.coins);
        }

        public bool TryGrantTool(string id, bool purchased, out GlitterToolGrant grant)
        {
            grant = null;
            if (!IsGameplayActive || State == null || State.Complete || !ToolUnlocked(id) || Player.Count(id) > 0) return false;
            int price = purchased ? Config.Price(id) : 0;
            if (Player.coins < price) return false;
            grant = GrantTool(id, Config.Reward(id), purchased, price); return true;
        }
        public GlitterToolGrant GrantTool(string id, int amount, bool purchased = false, int price = 0)
        {
            if (amount <= 0 || price < 0 || Player.coins < price) return null;
            int previous = Player.Count(id); Player.coins -= price; Player.Change(id, amount); Player.Save();
            var grant = new GlitterToolGrant { Id = Guid.NewGuid().ToString("N"), Tool = id, Amount = amount, PreviousCount = previous, Purchased = purchased };
            InventoryChanged?.Invoke(); WalletChanged?.Invoke(Player.coins); return grant;
        }

        public void SetPreference(string setting, bool value)
        {
            switch (setting)
            {
                case "music": Player.music = value; break;
                case "sound": Player.sound = value; break;
                case "vibration": Player.vibration = value; break;
                case "highlight": Player.highlight = value; break;
                case "autoSwitch": Player.autoSwitch = value; break;
                default: throw new ArgumentException("Unknown preference: " + setting);
            }
            Player.Save(); PreferencesChanged?.Invoke();
        }
        public bool SelectSkin(string selectedSkin, string gemVariant = null)
        {
            if (selectedSkin != "gem" && selectedSkin != "yarn" && selectedSkin != "shimmer") return false;
            Player.skin = selectedSkin; if (!string.IsNullOrEmpty(gemVariant)) Player.gemVariant = gemVariant;
            skin = Player.skin; variant = Player.gemVariant; tools.Clear(); hints.Clear(); SettlePending();
            LaunchEntries.ActiveSelectionAccepted();
            skinRevision++; QueueSave(); Player.Save(); PreferencesChanged?.Invoke(); return true;
        }

        public void Restart()
        {
            if (State == null) return;
            EndProgress();
            ResetProgress(record);
            State = null;
            Player.Save();
            LoadLevel(LevelIndex, true);
        }

        void ResetProgress(GlitterLevelSave target)
        {
            ProgressStore.ClearProgress(target.id);
            target.order = Array.Empty<int>();
            target.maxCombo = target.onePassColors = 0;
            target.onePass = new GlitterOnePassSnapshot();
            target.replayCount++;
            target.lastAttemptReplayed = true;
            target.attempted = false;
        }

        GlitterProgressPayload Payload()
        {
            var order = State.Order.ToArray();
            return new GlitterProgressPayload { Directory = ProgressStore.DirectoryFor(CurrentLevel.level_id), LevelId = CurrentLevel.level_id, Width = State.Board.Width, Height = State.Board.Height, Order = order, Bits = GlitterProgressSlots.BitsFromOrder(State.Board.Width, State.Board.Height, order), Completed = State.Complete, SkinRevision = skinRevision };
        }
        void MirrorProgress() { record.order = State.Order.ToArray(); record.skin = Player.skin; }
        void StoreOnePass()
        {
            record.onePass = onePass.Snapshot(CurrentLevel.CacheFingerprint); record.onePassColors = onePass.CompletedCount; record.maxCombo = onePass.MaxCombo;
        }
        void QueueSave()
        { if (!IsGameplayActive || State == null) return; MirrorProgress(); savePending = true; Player.Save(); }
        public void Save()
        {
            if (!IsGameplayActive || State == null || record == null) return;
            MirrorProgress(); Player.Save(); savePending = false; saves.SaveNow(Payload(), false);
        }
        void EndProgress() { savePending = false; saves.CancelWaitingAndWait(); IsGameplayActive = false; }

        public async Task<GlitterArtworkExportResult> ExportCompletionAsync(bool saving, CancellationToken cancellation = default)
        {
            var job = CurrentArtworkJob;
            if (job == null) return new GlitterArtworkExportResult { Error = "No completed artwork." };
            while (!job.Completed) { cancellation.ThrowIfCancellationRequested(); await Task.Yield(); }
            cancellation.ThrowIfCancellationRequested();
            if (!job.Success) return new GlitterArtworkExportResult { Error = job.Error };
            string name = (saving ? "image_" : "glitter_pixel_") + DateTimeOffset.UtcNow.ToUnixTimeMilliseconds() + ".png";
            return saving ? await GlitterPlatformArtwork.Save(job.CompletionPath, name, ProfileDirectory) : await GlitterPlatformArtwork.Share(job.CompletionPath, name);
        }
        public void Dispose()
        {
            if (disposed) return;
            Save(); EndProgress(); LaunchEntries.Release(this); ArtworkCache.Finish(); preparation.Finish(); disposed = true;
        }
    }
}
