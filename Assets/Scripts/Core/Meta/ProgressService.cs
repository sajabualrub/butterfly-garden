using System;
using System.Collections.Generic;

namespace ButterflyGarden.Core
{
    public sealed class LevelOutcome
    {
        public int index;
        public bool isChallenge;
        public int moves;
        public int undosUsed;
        public int hintsUsed, revealsUsed, assistsUsed, stonesCleared;
        public bool UsedHelp => undosUsed > 0 || hintsUsed > 0 || revealsUsed > 0 || assistsUsed > 0 || stonesCleared > 0;
    }

    public sealed class CompletionResult
    {
        public bool firstClear;
        public int stars;
        public int gemsAwarded;
        public int baseGems, milestoneGems, challengeGems;
        public List<AchievementDef> achievements = new List<AchievementDef>();
    }

    /// <summary>Level unlocks, completion records, stars and level rewards.</summary>
    public sealed class ProgressService
    {
        readonly SaveSystem _save;
        readonly Wallet _wallet;
        readonly EconomyConfig _cfg;
        readonly AchievementTracker _achievements;

        public ProgressService(SaveSystem save, Wallet wallet, EconomyConfig cfg, AchievementTracker achievements)
        {
            _save = save; _wallet = wallet; _cfg = cfg; _achievements = achievements;
        }

        ProgressData D => _save.Data.progress;

        public int HighestCompleted => D.highestCompleted;
        /// <summary>The next level to play. There is no last level.</summary>
        public int NextLevel => D.highestCompleted + 1;
        public bool IsUnlocked(int index) => index >= 1 && index <= NextLevel;

        public LevelRecord Record(int index) => D.records.Find(r => r.level == index);
        public int Stars(int index) => Record(index)?.bestStars ?? 0;

        public static int StarsFor(LevelOutcome o)
        {
            if (!o.UsedHelp) return 3;
            if (o.revealsUsed == 0 && o.assistsUsed == 0 && o.undosUsed <= 3) return 2;
            return 1;
        }

        public CompletionResult Complete(LevelOutcome o)
        {
            if (o.index < 1) throw new ArgumentOutOfRangeException(nameof(o.index));
            var res = new CompletionResult { stars = StarsFor(o) };
            var rec = Record(o.index);
            if (rec == null)
            {
                rec = new LevelRecord { level = o.index };
                D.records.Add(rec);
            }
            res.firstClear = rec.completions == 0;
            rec.completions++;
            rec.bestStars = Math.Max(rec.bestStars, res.stars);
            rec.bestMoves = rec.bestMoves == 0 ? o.moves : Math.Min(rec.bestMoves, o.moves);
            D.totalMoves += o.moves;

            if (res.firstClear)
            {
                D.levelsCompleted++;
                if (res.stars == 3) D.perfectClears++;
                if (o.isChallenge) D.challengesCleared++;
                if (o.index > D.highestCompleted) D.highestCompleted = o.index;
            }
            _save.Save();

            if (res.firstClear)
            {
                res.baseGems = _cfg.levelReward;
                res.milestoneGems = (o.index % 10 == 0 ? _cfg.milestone10Bonus : 0) + (o.index % 50 == 0 ? _cfg.milestone50Bonus : 0);
                res.challengeGems = o.isChallenge ? _cfg.challengeBonus : 0;
                int amount = _cfg.LevelReward(o.index, o.isChallenge);
                if (_wallet.TryGrant("level:" + o.index, amount, "Level " + o.index)) res.gemsAwarded = amount;
            }
            res.achievements = _achievements.Evaluate();
            return res;
        }

        public void RememberSeed(LevelDefinition def, string json)
        {
            if (def.index < 1) return;
            var s = D.seeds.Find(x => x.index == def.index);
            if (s == null) { s = new SavedLevel { index = def.index }; D.seeds.Add(s); }
            s.seed = def.seed;
            s.generatorVersion = def.generatorVersion;
            s.json = json;
            // Keep the full JSON only for recent levels; seeds alone are enough to rebuild older ones.
            foreach (var other in D.seeds) if (other.index < def.index - 5) other.json = "";
            _save.Save();
        }

        public SavedLevel SavedSeed(int index) => D.seeds.Find(x => x.index == index);

        public bool TipSeen(string key) => D.seenTips.Contains(key);
        public void MarkTip(string key) { if (!TipSeen(key)) { D.seenTips.Add(key); _save.Save(); } }
    }
}
