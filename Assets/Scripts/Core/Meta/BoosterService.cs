namespace ButterflyGarden.Core
{
    public enum PayMethod { None, Inventory, Gems, Free }

    /// <summary>
    /// Booster inventory and payment. Charging is always a separate, explicit step that the
    /// controller runs only after confirming the booster can actually be applied.
    /// </summary>
    public sealed class BoosterService
    {
        readonly SaveSystem _save;
        readonly Wallet _wallet;
        readonly EconomyConfig _cfg;

        public BoosterService(SaveSystem save, Wallet wallet, EconomyConfig cfg)
        {
            _save = save; _wallet = wallet; _cfg = cfg;
        }

        int[] Counts => _save.Data.boosters.counts;

        public int Count(BoosterType t) => Counts[(int)t];
        public int Cost(BoosterType t) => _cfg.BoosterCost(t);

        public void GrantStarterPack()
        {
            var d = _save.Data;
            if (d.starterGranted) return;
            d.starterGranted = true;
            Counts[(int)BoosterType.Hint] += _cfg.starterHints;
            Counts[(int)BoosterType.Reveal] += _cfg.starterReveals;
            Counts[(int)BoosterType.ClearStone] += _cfg.starterClearStones;
            Counts[(int)BoosterType.Assist] += _cfg.starterAssists;
            _save.Save();
            _wallet.TryGrant("starter", _cfg.starterGems, "Welcome gift");
        }

        public void Add(BoosterType t, int amount)
        {
            if (amount <= 0) return;
            Counts[(int)t] += amount;
            _save.Save();
        }

        /// <summary>How the next use would be paid, without charging anything.</summary>
        public PayMethod PlannedPayment(BoosterType t)
        {
            if (Count(t) > 0) return PayMethod.Inventory;
            if (_wallet.CanAfford(Cost(t))) return PayMethod.Gems;
            return PayMethod.None;
        }

        /// <summary>Consumes one use. Gems are only spent when <paramref name="allowGems"/> is true (the player confirmed the price).</summary>
        public PayMethod Consume(BoosterType t, bool allowGems)
        {
            if (Count(t) > 0)
            {
                Counts[(int)t]--;
                _save.Data.progress.boostersUsed++;
                _save.Save();
                return PayMethod.Inventory;
            }
            if (allowGems && _wallet.TrySpend(Cost(t), "Booster: " + t))
            {
                _save.Data.progress.boostersUsed++;
                _save.Save();
                return PayMethod.Gems;
            }
            return PayMethod.None;
        }

        /// <summary>Buys boosters into the inventory from the shop.</summary>
        public bool Buy(BoosterType t, int amount = 1)
        {
            if (amount <= 0) return false;
            if (!_wallet.TrySpend(Cost(t) * amount, "Shop: " + amount + "x " + t)) return false;
            Counts[(int)t] += amount;
            _save.Save();
            return true;
        }

        public int UndoCost => _cfg.undoCost;
        public int FreeUndosPerLevel => _cfg.freeUndosPerLevel;

        public bool PayUndo() => _wallet.TrySpend(_cfg.undoCost, "Extra undo");
    }
}
