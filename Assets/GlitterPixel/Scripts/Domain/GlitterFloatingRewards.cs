using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace GlitterPixel
{
    public sealed class GlitterFloatingOffer
    { public string Id; public int Amount; public float Duration; }

    public sealed partial class GlitterGameSession
    {
        readonly HashSet<float> floatingSeen = new HashSet<float>();
        GlitterFloatingOffer floatingOffer;
        bool floatingActive, floatingSuppressed;
        long floatingSession = -1;
        public event Action<GlitterFloatingOffer> FloatingOffered;
        public event Action FloatingHidden;
        static long UnixMilliseconds => DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
        public void SetFloatingSuppressed(bool suppressed) => floatingSuppressed = suppressed;

        void TickFloating(float delta)
        {
            if (State == null || record == null) return;
            if (floatingSession != SessionId)
            {
                floatingSession = SessionId; floatingSeen.Clear(); floatingOffer = null; floatingActive = false;
                if (record.floatingAttempt == record.replayCount)
                    foreach (string value in (record.floatingSeen ?? "").Split(','))
                        if (float.TryParse(value, NumberStyles.Float, CultureInfo.InvariantCulture, out float point)) floatingSeen.Add(point);
            }
            bool eligible = IsGameplayActive && !State.Complete && Player.currentLevel + 1 >= Config.unlockRDBoosterB && Math.Max(Player.currentLevel + 1, LevelIndex + 1) >= Config.HintUnlockLevel;
            bool available = eligible && !Paused && !InputBlocked && !floatingSuppressed;
            if (floatingOffer != null)
            {
                if (!eligible) { floatingOffer = null; if (floatingActive) FloatingHidden?.Invoke(); floatingActive = false; return; }
                if (available) CoverFloatingPoints();
                return;
            }
            if (!available || UnixMilliseconds < Player.floatingAvailableUnixMs) return;
            if (!CoverFloatingPoints()) return;
            floatingOffer = new GlitterFloatingOffer { Id = Guid.NewGuid().ToString("N"), Amount = Math.Max(1, Config.RDTipBoosteramountB), Duration = Math.Max(1, Config.RDTipBoostertimeB) };
            floatingActive = true; FloatingOffered?.Invoke(floatingOffer);
        }
        bool CoverFloatingPoints()
        {
            bool changed = false;
            foreach (string value in (Config.RDTipBoosterProgressB ?? "").Split(','))
                if (float.TryParse(value, NumberStyles.Float, CultureInfo.InvariantCulture, out float point) && point > 0 && point < 100 && State.Progress * 100 + .000001f >= point)
                    changed |= floatingSeen.Add(point);
            if (changed)
            {
                record.floatingAttempt = record.replayCount;
                record.floatingSeen = string.Join(",", floatingSeen.OrderBy(point => point).Select(point => point.ToString("0.####", CultureInfo.InvariantCulture)));
                Player.Save();
            }
            return changed;
        }
        public GlitterToolGrant ClaimFloating(string id, float visibleAge)
        {
            if (floatingOffer == null || floatingOffer.Id != id || !floatingActive || !IsGameplayActive || State.Complete || Paused || InputBlocked || floatingSuppressed) return null;
            int amount = floatingOffer.Amount;
            if (float.IsNaN(visibleAge) || float.IsInfinity(visibleAge)) return null;
            Player.floatingAvailableUnixMs = UnixMilliseconds + (long)((Math.Max(0, floatingOffer.Duration - Math.Max(0, visibleAge)) + Math.Max(0, Config.RDTipBoosterCDB)) * 1000);
            floatingOffer = null; floatingActive = false;
            return GrantTool("hint", amount);
        }
        public void ExpireFloating(string id)
        {
            if (floatingOffer == null || floatingOffer.Id != id) return;
            Player.floatingAvailableUnixMs = UnixMilliseconds + Math.Max(0, Config.RDTipBoosterCDB) * 1000L;
            floatingOffer = null; floatingActive = false; Player.Save();
        }
    }
}
