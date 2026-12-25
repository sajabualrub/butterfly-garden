using System;

namespace ButterflyGarden.Core
{
    /// <summary>
    /// Gem balance with a transaction log. Grants carry an idempotency key so the same reward
    /// (a level, a daily claim, an achievement) can never be paid twice, whatever the UI does.
    /// Balances never go negative. Every change is saved immediately.
    /// </summary>
    public sealed class Wallet
    {
        readonly SaveSystem _save;
        readonly EconomyConfig _cfg;
        readonly Func<DateTime> _now;

        /// <summary>(newBalance, delta)</summary>
        public event Action<int, int> Changed;

        public Wallet(SaveSystem save, EconomyConfig cfg, Func<DateTime> now = null)
        {
            _save = save;
            _cfg = cfg;
            _now = now ?? (() => DateTime.UtcNow);
        }

        WalletData D => _save.Data.wallet;
        public int Gems => D.gems;
        public long TotalEarned => D.totalEarned;
        public bool HasGranted(string key) => !string.IsNullOrEmpty(key) && D.grantedKeys.Contains(key);
        public bool CanAfford(int amount) => amount >= 0 && D.gems >= amount;

        /// <summary>Adds gems once per key. Returns false (and changes nothing) if the key was already paid.</summary>
        public bool TryGrant(string key, int amount, string reason)
        {
            if (amount < 0) throw new ArgumentOutOfRangeException(nameof(amount));
            if (HasGranted(key)) return false;
            if (!string.IsNullOrEmpty(key)) D.grantedKeys.Add(key);
            D.gems += amount;
            D.totalEarned += amount;
            Log(amount, reason, key);
            _save.Save();
            Changed?.Invoke(D.gems, amount);
            return true;
        }

        public bool TrySpend(int amount, string reason)
        {
            if (amount < 0) throw new ArgumentOutOfRangeException(nameof(amount));
            if (D.gems < amount) return false;
            D.gems -= amount;
            D.totalSpent += amount;
            Log(-amount, reason, "");
            _save.Save();
            Changed?.Invoke(D.gems, -amount);
            return true;
        }

        void Log(int amount, string reason, string key)
        {
            D.history.Add(new Transaction
            {
                id = D.nextTxId++,
                utc = _now().ToString("o"),
                amount = amount,
                balanceAfter = D.gems,
                reason = reason ?? "",
                key = key ?? ""
            });
            int over = D.history.Count - Math.Max(10, _cfg.maxTransactionHistory);
            if (over > 0) D.history.RemoveRange(0, over);
        }
    }
}
