using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using Newtonsoft.Json;
using UnityEngine;

namespace GlitterPixel.Withdrawal
{
    public sealed class TxElementMananger : MonoBehaviour
    {
        public static TxElementMananger Instance { get; private set; }
        public static event Action<TxElementMananger> Available;
        public GameObject TxProgressPrefab;
        public TxElementManangerInfo info;
        public List<Sprite> accountTypeSprites;
        [SerializeField] TxProgress progress;
        public TxProgress Progress => progress;
        public event Action Changed;
        public GlitterGameSession Session { get; private set; }
        public bool IsInitialized { get; private set; }
        public int WalletCents => Session?.Coins ?? 0;
        public int CurrentLevel => Session == null ? 1 : Session.State != null ? Session.LevelIndex + 1 : Session.Player.currentLevel + 1;
        public int ClearedLevelCount
        {
            get
            {
                if (Session == null || Session.Levels.Length == 0) return 0;
                int count = Math.Max(0, Session.Player.currentLevel);
                // currentLevel is the next zero-based index, clamped at the last catalog entry.
                if (Session.Player.IsLevelCompleted(Session.Levels[Session.Levels.Length - 1].level_id)) count = Session.Levels.Length;
                return Math.Min(count, Session.Levels.Length);
            }
        }

        Action openMain, requestPlay;
        Action<string, float> playSound;
        Action<int> grantCoins;
        string savePath;
        void Awake() => Instance = this;

        public void Configure(GlitterGameSession session, Action openMain, Action requestPlay,
            Action<string, float> playSound, Action<int> grantCoins = null)
        {
            if (session == null) throw new ArgumentNullException(nameof(session));
            Unsubscribe();
            IsInitialized = false;
            Instance = this; Session = session;
            this.openMain = openMain; this.requestPlay = requestPlay; this.playSound = playSound; this.grantCoins = grantCoins;
            savePath = Path.Combine(session.ProfileDirectory, "withdrawal.json");
            Init();
            session.WalletChanged += WalletChanged; session.LevelLoaded += NotifyProgressChanged;
            Available?.Invoke(this); Changed?.Invoke();
        }
        public void Init()
        {
            if (Session == null) return;
            info = LoadInfo();
            if (!TxProgressPrefab) TxProgressPrefab = WithdrawalAssets.Prefab("Prefab/TxProgress");
            if (accountTypeSprites == null || accountTypeSprites.Count != 8)
            {
                accountTypeSprites = new List<Sprite>(8);
                for (int i = 1; i <= 8; i++) accountTypeSprites.Add(WithdrawalAssets.Sprite("Texture/type/" + i));
            }
            IsInitialized = true;
        }
        public void AttachToPlayerInfo(PlayerInfoUI playerInfo)
        {
            if (!IsInitialized || !playerInfo || !playerInfo.withdrawalPoint || !TxProgressPrefab)
                throw new InvalidOperationException("Withdrawal requires its configured manager and PlayerInfoUI progress point.");
            if (!progress)
            {
                var instance = Instantiate(TxProgressPrefab, playerInfo.withdrawalPoint, false);
                instance.name = "TxProgress";
                progress = instance.GetComponent<TxProgress>();
                if (!progress) throw new InvalidOperationException("The TxProgress prefab is missing its script.");
            }
            else if (progress.transform.parent != playerInfo.withdrawalPoint)
                progress.transform.SetParent(playerInfo.withdrawalPoint, false);
            progress.transform.localPosition = Vector3.zero;
            progress.Bind(this);
            progress.gameObject.SetActive(true);
        }
        TxElementManangerInfo LoadInfo()
        {
            TxElementManangerInfo loaded = null;
            if (File.Exists(savePath)) loaded = JsonConvert.DeserializeObject<TxElementManangerInfo>(File.ReadAllText(savePath));
            loaded = loaded ?? new TxElementManangerInfo();
            if (loaded.accountInfo == null) loaded.accountInfo = new TxElementAccountInfo();
            if (loaded.taskInfo == null) loaded.taskInfo = new TxElementTaskInfo();
            if (loaded.claimedLevelIds == null) loaded.claimedLevelIds = new List<string>();
            if (loaded.accountInfo.email == null) loaded.accountInfo.email = "";
            if (!Enum.IsDefined(typeof(TxElementAccountType), loaded.accountInfo.type)) loaded.accountInfo.type = TxElementAccountType.type1;
            return loaded;
        }
        public void SaveElementManangerInfo() => SaveInfo(true);
        void SaveInfo(bool notify)
        {
            if (!IsInitialized) return;
            Directory.CreateDirectory(Session.ProfileDirectory);
            string temporary = savePath + ".tmp";
            File.WriteAllText(temporary, JsonConvert.SerializeObject(info, Formatting.Indented));
            if (File.Exists(savePath)) File.Replace(temporary, savePath, savePath + ".bak"); else File.Move(temporary, savePath);
            if (notify) Changed?.Invoke();
        }
        public void NotifyProgressChanged() => Changed?.Invoke();
        void WalletChanged(int amount) => Changed?.Invoke();
        public void OpenMain() => openMain?.Invoke();
        public void RequestPlay() => requestPlay?.Invoke();
        public void PlayClickSound() => playSound?.Invoke("assets/audio/sfx/ui_tap", .7f);

        public int GetJIndu()
        {
            int cleared = Math.Min(50, ClearedLevelCount), total = 0;
            for (int level = 1; level <= cleared; level++) total += GetProbByLevel(level);
            return total;
        }
        public int GetProbByLevel(int level)
        {
            if (level <= 0) return 0;
            int[] first = { 3000, 2500, 2000, 1000, 600, 300, 200, 150, 100, 50 };
            if (level <= 10) return first[level - 1];
            if (level <= 20) return 4;
            if (level <= 30) return 3;
            if (level <= 40) return 2;
            return 1;
        }
        public bool TrySetAccount(TxElementAccountType type, string email)
        {
            if (!IsInitialized || !Enum.IsDefined(typeof(TxElementAccountType), type) || !CheckSimpleEmail(email)) return false;
            info.accountInfo.type = type; info.accountInfo.email = email.Trim(); SaveElementManangerInfo(); return true;
        }
        public static bool CheckSimpleEmail(string email)
        {
            if (string.IsNullOrEmpty(email)) return false;
            int at = email.IndexOf('@');
            if (at <= 0 || at != email.LastIndexOf('@') || at == email.Length - 1) return false;
            string domain = email.Substring(at + 1); int dot = domain.IndexOf('.');
            return dot > 0 && dot < domain.Length - 1;
        }
        public TxInfoData GetDailyData()
        {
            if (!IsInitialized) throw new InvalidOperationException("Configure withdrawal before reading its daily presentation data.");
            string today = DateTime.Now.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
            if (info.daily == null || info.daily.todayStr != today)
            {
                // Source-project local presentation data; no payment service or payout request is involved.
                info.daily = new TxInfoData { todayStr = today, todayPeople = UnityEngine.Random.Range(10, 100), mCnt = UnityEngine.Random.Range(5000, 10000) / 100f, avgCnt = UnityEngine.Random.Range(1, 20) };
                SaveInfo(false);
            }
            return info.daily;
        }
        public WithdrawalLevelReward RecordClaimedLevel(int levelNumber, string levelId)
        {
            if (!IsInitialized || levelNumber <= 50 || string.IsNullOrEmpty(levelId) || info.claimedLevelIds.Contains(levelId)) return default;
            // Preserve the source weights, including the zero chance of the fourth letter.
            int roll = UnityEngine.Random.Range(0, 13);
            int index = roll < 5 ? 0 : roll < 9 ? 1 : roll < 12 ? 2 : 4;
            bool isNew = !info.taskInfo.Has(index);
            if (!isNew && grantCoins == null) throw new InvalidOperationException("Duplicate-letter rewards require the configured wallet port.");
            info.claimedLevelIds.Add(levelId); info.taskInfo.Set(index);
            SaveElementManangerInfo();
            int duplicateReward = isNew ? 0 : 100;
            if (duplicateReward > 0) grantCoins(duplicateReward);
            return new WithdrawalLevelReward(true, index, isNew, duplicateReward);
        }
        void Unsubscribe()
        {
            if (Session != null) { Session.WalletChanged -= WalletChanged; Session.LevelLoaded -= NotifyProgressChanged; }
        }
        void OnDestroy()
        {
            if (progress) Destroy(progress.gameObject);
            Unsubscribe(); if (Instance == this) Instance = null;
            IsInitialized = false; Session = null; openMain = requestPlay = null; playSound = null; grantCoins = null;
        }
    }

    public readonly struct WithdrawalLevelReward
    {
        public readonly bool Recorded, IsNew;
        public readonly int TaskIndex, DuplicateRewardCents;
        public WithdrawalLevelReward(bool recorded, int taskIndex, bool isNew, int duplicateRewardCents)
        { Recorded = recorded; TaskIndex = taskIndex; IsNew = isNew; DuplicateRewardCents = duplicateRewardCents; }
    }
    [Serializable] public sealed class TxElementManangerInfo
    {
        public TxElementAccountInfo accountInfo = new TxElementAccountInfo();
        public TxElementTaskInfo taskInfo = new TxElementTaskInfo();
        public List<string> claimedLevelIds = new List<string>();
        public TxInfoData daily;
    }
    [Serializable] public sealed class TxElementAccountInfo
    {
        public TxElementAccountType type = TxElementAccountType.type1;
        public string email = "";
    }
    [Serializable] public sealed class TxElementTaskInfo
    {
        public bool isHave_1, isHave_2, isHave_3, isHave_4, isHave_5;
        public void Init() { isHave_1 = isHave_2 = isHave_3 = isHave_4 = isHave_5 = false; }
        public bool Has(int index) => index == 0 ? isHave_1 : index == 1 ? isHave_2 : index == 2 ? isHave_3 : index == 3 ? isHave_4 : index == 4 && isHave_5;
        public void Set(int index)
        {
            switch (index) { case 0: isHave_1 = true; break; case 1: isHave_2 = true; break; case 2: isHave_3 = true; break; case 3: isHave_4 = true; break; case 4: isHave_5 = true; break; }
        }
    }
    public enum TxElementAccountType { type1, type2, type3, type4, type5, type6, type7, type8 }
}
