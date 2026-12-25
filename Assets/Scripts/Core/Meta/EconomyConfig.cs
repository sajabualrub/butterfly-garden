using System;
using UnityEngine;

namespace ButterflyGarden.Core
{
    public enum BoosterType { Hint = 0, Reveal = 1, ClearStone = 2, Assist = 3 }

    [Serializable]
    public class DailyRewardEntry
    {
        public int gems;
        public int booster = -1;     // BoosterType or -1
        public int boosterAmount;
        public bool cosmetic;        // grants the cheapest locked cosmetic (gems instead if all owned)
    }

    /// <summary>
    /// All tunable economy numbers. Defaults live here; Resources/Config/economy.json overrides them.
    /// </summary>
    [Serializable]
    public class EconomyConfig
    {
        public int levelReward = 10;
        public int milestone10Bonus = 25;
        public int milestone50Bonus = 100;
        public int challengeBonus = 30;
        public int dailyChallengeReward = 40;

        public int hintCost = 25;
        public int revealCost = 50;
        public int clearStoneCost = 40;
        public int assistCost = 60;
        public int undoCost = 10;
        public int freeUndosPerLevel = 3;

        public int starterGems = 50;
        public int starterHints = 3;
        public int starterReveals = 2;
        public int starterClearStones = 1;
        public int starterAssists = 2;

        public int maxTransactionHistory = 200;

        public DailyRewardEntry[] dailyRewards =
        {
            new DailyRewardEntry { gems = 20 },
            new DailyRewardEntry { gems = 25, booster = (int)BoosterType.Hint, boosterAmount = 1 },
            new DailyRewardEntry { gems = 35 },
            new DailyRewardEntry { gems = 40, booster = (int)BoosterType.Reveal, boosterAmount = 1 },
            new DailyRewardEntry { gems = 50, cosmetic = true },
            new DailyRewardEntry { gems = 60, booster = (int)BoosterType.ClearStone, boosterAmount = 1 },
            new DailyRewardEntry { gems = 100, booster = (int)BoosterType.Assist, boosterAmount = 1 },
        };

        public static EconomyConfig FromJson(string json)
        {
            var c = new EconomyConfig();
            if (!string.IsNullOrEmpty(json)) JsonUtility.FromJsonOverwrite(json, c);
            if (c.dailyRewards == null || c.dailyRewards.Length == 0) c.dailyRewards = new EconomyConfig().dailyRewards;
            return c;
        }

        /// <summary>Gems for the first completion of a level.</summary>
        public int LevelReward(int index, bool challenge)
        {
            int g = levelReward;
            if (index % 10 == 0) g += milestone10Bonus;
            if (index % 50 == 0) g += milestone50Bonus;
            if (challenge) g += challengeBonus;
            return g;
        }

        public int BoosterCost(BoosterType t)
        {
            switch (t)
            {
                case BoosterType.Hint: return hintCost;
                case BoosterType.Reveal: return revealCost;
                case BoosterType.ClearStone: return clearStoneCost;
                case BoosterType.Assist: return assistCost;
            }
            return 0;
        }
    }
}
