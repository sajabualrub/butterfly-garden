using System;
using System.Collections.Generic;

namespace ButterflyGarden.Core
{
    [Serializable]
    public class Transaction
    {
        public long id;
        public string utc;
        public int amount;        // positive earn, negative spend
        public int balanceAfter;
        public string reason;
        public string key;        // idempotency key for grants, empty for spends
    }

    [Serializable]
    public class WalletData
    {
        public int gems;
        public long totalEarned;
        public long totalSpent;
        public long nextTxId = 1;
        public List<string> grantedKeys = new List<string>();
        public List<Transaction> history = new List<Transaction>();
    }

    [Serializable]
    public class LevelRecord
    {
        public int level;
        public int completions;
        public int bestStars;
        public int bestMoves;
    }

    [Serializable]
    public class SavedLevel
    {
        public int index;
        public long seed;
        public int generatorVersion;
        public string json = "";
    }

    [Serializable]
    public class ProgressData
    {
        public int highestCompleted;
        public int levelsCompleted;
        public int perfectClears;
        public int challengesCleared;
        public int totalMoves;
        public int boostersUsed;
        public List<LevelRecord> records = new List<LevelRecord>();
        public List<SavedLevel> seeds = new List<SavedLevel>();   // reproducible seeds of levels the player reached
        public List<string> seenTips = new List<string>();
    }

    [Serializable]
    public class BoosterData
    {
        public int[] counts = new int[4];
    }

    [Serializable]
    public class DailyData
    {
        public string lastClaimDay = "";   // yyyy-MM-dd local date of the last claimed daily reward
        public int claimCount;
        public List<string> challengeDays = new List<string>();
        public int challengeCount;
    }

    [Serializable]
    public class AchievementData
    {
        public List<string> unlocked = new List<string>();
    }

    [Serializable]
    public class CosmeticData
    {
        public List<string> owned = new List<string>();
        public string wings = "wings_classic";
        public string flower = "flower_daisy";
    }

    [Serializable]
    public class SettingsData
    {
        public float music = 0.6f;
        public float sfx = 0.8f;
        public bool haptics = true;
        public bool tips = true;
        public bool reducedMotion;
    }

    /// <summary>Everything the game persists, saved as one JSON document.</summary>
    [Serializable]
    public class GameData
    {
        public int version = 1;
        public bool starterGranted;
        public WalletData wallet = new WalletData();
        public ProgressData progress = new ProgressData();
        public BoosterData boosters = new BoosterData();
        public DailyData daily = new DailyData();
        public AchievementData achievements = new AchievementData();
        public CosmeticData cosmetics = new CosmeticData();
        public SettingsData settings = new SettingsData();

        public void Normalize()
        {
            if (wallet == null) wallet = new WalletData();
            if (wallet.grantedKeys == null) wallet.grantedKeys = new List<string>();
            if (wallet.history == null) wallet.history = new List<Transaction>();
            if (wallet.gems < 0) wallet.gems = 0;
            if (progress == null) progress = new ProgressData();
            if (progress.records == null) progress.records = new List<LevelRecord>();
            if (progress.seeds == null) progress.seeds = new List<SavedLevel>();
            if (progress.seenTips == null) progress.seenTips = new List<string>();
            if (boosters == null || boosters.counts == null || boosters.counts.Length < 4)
            {
                var old = boosters?.counts;
                boosters = new BoosterData();
                if (old != null) Array.Copy(old, boosters.counts, Math.Min(old.Length, 4));
            }
            for (int i = 0; i < boosters.counts.Length; i++) if (boosters.counts[i] < 0) boosters.counts[i] = 0;
            if (daily == null) daily = new DailyData();
            if (daily.challengeDays == null) daily.challengeDays = new List<string>();
            if (daily.lastClaimDay == null) daily.lastClaimDay = "";
            if (achievements == null) achievements = new AchievementData();
            if (achievements.unlocked == null) achievements.unlocked = new List<string>();
            if (cosmetics == null) cosmetics = new CosmeticData();
            if (cosmetics.owned == null) cosmetics.owned = new List<string>();
            if (settings == null) settings = new SettingsData();
        }
    }
}
