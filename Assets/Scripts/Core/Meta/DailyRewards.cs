using System;
using System.Globalization;

namespace ButterflyGarden.Core
{
    public interface IClock { DateTime Now { get; } }

    public sealed class SystemClock : IClock { public DateTime Now => DateTime.Now; }

    public sealed class FakeClock : IClock
    {
        public DateTime Now { get; set; }
        public FakeClock(DateTime now) { Now = now; }
    }

    public sealed class DailyClaimResult
    {
        public int cycleDay;            // 0..6
        public DailyRewardEntry entry;
        public int gems;
        public string cosmeticId;
    }

    /// <summary>
    /// Seven-day repeating login reward. One claim per local calendar day, enforced by date
    /// comparison (refreshing or reloading changes nothing). Missing days never resets the
    /// cycle or removes anything; the next claim simply continues the cycle.
    /// If the clock moves backwards, claiming waits until the date passes the last claim again.
    /// </summary>
    public sealed class DailyRewardScheduler
    {
        const string Fmt = "yyyy-MM-dd";
        readonly SaveSystem _save;
        readonly Wallet _wallet;
        readonly BoosterService _boosters;
        readonly CosmeticService _cosmetics;
        readonly EconomyConfig _cfg;
        readonly IClock _clock;

        public DailyRewardScheduler(SaveSystem save, Wallet wallet, BoosterService boosters, CosmeticService cosmetics, EconomyConfig cfg, IClock clock)
        {
            _save = save; _wallet = wallet; _boosters = boosters; _cosmetics = cosmetics; _cfg = cfg; _clock = clock;
        }

        DailyData D => _save.Data.daily;

        public int CycleDay => D.claimCount % _cfg.dailyRewards.Length;
        public int ClaimCount => D.claimCount;
        public static string DayKey(DateTime t) => t.Date.ToString(Fmt, CultureInfo.InvariantCulture);

        public bool CanClaim()
        {
            if (string.IsNullOrEmpty(D.lastClaimDay)) return true;
            if (!DateTime.TryParseExact(D.lastClaimDay, Fmt, CultureInfo.InvariantCulture, DateTimeStyles.None, out var last))
                return true;
            return _clock.Now.Date > last.Date;
        }

        public DailyRewardEntry Preview(int cycleDay) => _cfg.dailyRewards[cycleDay % _cfg.dailyRewards.Length];

        public DailyClaimResult Claim()
        {
            if (!CanClaim()) return null;
            string today = DayKey(_clock.Now);
            int day = CycleDay;
            var entry = Preview(day);

            // Mark the day first, then pay with a date-based key: even a crash between the two
            // cannot result in a second payment for the same day.
            D.lastClaimDay = today;
            D.claimCount++;
            _save.Save();

            var res = new DailyClaimResult { cycleDay = day, entry = entry, gems = entry.gems };
            if (entry.booster >= 0 && entry.boosterAmount > 0) _boosters.Add((BoosterType)entry.booster, entry.boosterAmount);
            if (entry.cosmetic)
            {
                res.cosmeticId = _cosmetics.GrantCheapestLocked("daily:" + today);
                if (res.cosmeticId == null) res.gems += 50;
            }
            _wallet.TryGrant("daily:" + today, res.gems, "Daily reward day " + (day + 1));
            return res;
        }
    }

    /// <summary>One seeded puzzle per date with its own reward, separate from level progress.</summary>
    public sealed class DailyChallengeService
    {
        readonly SaveSystem _save;
        readonly Wallet _wallet;
        readonly EconomyConfig _cfg;
        readonly LevelProvider _levels;
        readonly IClock _clock;

        public DailyChallengeService(SaveSystem save, Wallet wallet, EconomyConfig cfg, LevelProvider levels, IClock clock)
        {
            _save = save; _wallet = wallet; _cfg = cfg; _levels = levels; _clock = clock;
        }

        public int TodayKey => LevelProvider.DateKey(_clock.Now);
        public string TodayDay => DailyRewardScheduler.DayKey(_clock.Now);
        public bool CompletedToday => _save.Data.daily.challengeDays.Contains(TodayDay);
        public int CompletedCount => _save.Data.daily.challengeCount;

        public LevelDefinition TodaysLevel() => _levels.GetDaily(TodayKey, Math.Max(1, _save.Data.progress.highestCompleted));

        /// <summary>Returns gems awarded (0 if already rewarded for this date).</summary>
        public int Complete(int dateKey)
        {
            string day = DailyRewardScheduler.DayKey(new DateTime(dateKey / 10000, dateKey / 100 % 100, dateKey % 100));
            var d = _save.Data.daily;
            if (!d.challengeDays.Contains(day))
            {
                d.challengeDays.Add(day);
                d.challengeCount++;
                if (d.challengeDays.Count > 120) d.challengeDays.RemoveAt(0);
                _save.Save();
            }
            return _wallet.TryGrant("dailych:" + day, _cfg.dailyChallengeReward, "Daily challenge " + day) ? _cfg.dailyChallengeReward : 0;
        }
    }
}
