using System;
using System.Collections.Generic;

namespace ButterflyGarden.Core
{
    public sealed class AchievementDef
    {
        public string id, title, description;
        public int gems;
        public int target;
        public Func<GameData, int> progress;
    }

    public static class AchievementCatalog
    {
        static AchievementDef Make(string id, string title, string desc, int target, int gems, Func<GameData, int> p)
            => new AchievementDef { id = id, title = title, description = desc, target = target, gems = gems, progress = p };

        public static readonly List<AchievementDef> All = new List<AchievementDef>
        {
            Make("first_flight", "First Flight", "Complete your first garden.", 1, 10, d => d.progress.levelsCompleted),
            Make("levels_10", "Budding Gardener", "Complete 10 gardens.", 10, 25, d => d.progress.levelsCompleted),
            Make("levels_25", "Green Thumb", "Complete 25 gardens.", 25, 40, d => d.progress.levelsCompleted),
            Make("levels_50", "Flower Friend", "Complete 50 gardens.", 50, 60, d => d.progress.levelsCompleted),
            Make("levels_100", "Garden Keeper", "Complete 100 gardens.", 100, 100, d => d.progress.levelsCompleted),
            Make("levels_200", "Master Gardener", "Complete 200 gardens.", 200, 150, d => d.progress.levelsCompleted),
            Make("levels_365", "A Year of Blooms", "Complete 365 gardens.", 365, 250, d => d.progress.levelsCompleted),
            Make("perfect_5", "Light Wings", "Finish 5 gardens with no undo or boosters.", 5, 25, d => d.progress.perfectClears),
            Make("perfect_25", "Pure Instinct", "Finish 25 gardens with no undo or boosters.", 25, 60, d => d.progress.perfectClears),
            Make("perfect_100", "Flawless Flutter", "Finish 100 gardens with no undo or boosters.", 100, 150, d => d.progress.perfectClears),
            Make("challenge_1", "Challenger", "Clear a challenge garden.", 1, 20, d => d.progress.challengesCleared),
            Make("challenge_10", "Brave Butterfly", "Clear 10 challenge gardens.", 10, 80, d => d.progress.challengesCleared),
            Make("daily_1", "Daily Visitor", "Complete a daily challenge.", 1, 15, d => d.daily.challengeCount),
            Make("daily_7", "Weekly Wanderer", "Complete 7 daily challenges.", 7, 50, d => d.daily.challengeCount),
            Make("daily_30", "Faithful Gardener", "Complete 30 daily challenges.", 30, 150, d => d.daily.challengeCount),
            Make("login_7", "Seven Sunrises", "Claim 7 daily rewards.", 7, 30, d => d.daily.claimCount),
            Make("booster_1", "Helping Hand", "Use a booster for the first time.", 1, 5, d => d.progress.boostersUsed),
            Make("collector_3", "Collector", "Unlock 3 cosmetics.", 3, 40, d => d.cosmetics.owned.Count),
            Make("gems_1000", "Gem Gatherer", "Earn 1,000 gems in total.", 1000, 50, d => (int)Math.Min(int.MaxValue, d.wallet.totalEarned)),
        };
    }

    /// <summary>Checks achievement progress and pays one-time gem rewards.</summary>
    public sealed class AchievementTracker
    {
        readonly SaveSystem _save;
        readonly Wallet _wallet;
        public event Action<AchievementDef> Unlocked;

        public AchievementTracker(SaveSystem save, Wallet wallet) { _save = save; _wallet = wallet; }

        public bool IsUnlocked(string id) => _save.Data.achievements.unlocked.Contains(id);
        public int Progress(AchievementDef a) => Math.Min(a.target, a.progress(_save.Data));

        public List<AchievementDef> Evaluate()
        {
            var fresh = new List<AchievementDef>();
            // Loop until stable: an achievement reward can push "gems earned" over another threshold.
            bool changed = true;
            while (changed)
            {
                changed = false;
                foreach (var a in AchievementCatalog.All)
                {
                    if (IsUnlocked(a.id) || a.progress(_save.Data) < a.target) continue;
                    _save.Data.achievements.unlocked.Add(a.id);
                    _save.Save();
                    _wallet.TryGrant("ach:" + a.id, a.gems, "Achievement: " + a.title);
                    fresh.Add(a);
                    changed = true;
                }
            }
            foreach (var a in fresh) Unlocked?.Invoke(a);
            return fresh;
        }
    }
}
