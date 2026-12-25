using System;
using ButterflyGarden.Core;
using NUnit.Framework;

namespace ButterflyGarden.Tests
{
    sealed class Services
    {
        public MemoryStorage Storage = new MemoryStorage();
        public SaveSystem Save;
        public EconomyConfig Cfg = new EconomyConfig();
        public Wallet Wallet;
        public BoosterService Boosters;
        public CosmeticService Cosmetics;
        public AchievementTracker Achievements;
        public ProgressService Progress;
        public FakeClock Clock = new FakeClock(new DateTime(2026, 10, 28, 9, 0, 0));
        public DailyRewardScheduler Daily;
        public DailyChallengeService DailyChallenge;

        public Services() { Build(); }

        public void Build()
        {
            Save = new SaveSystem(Storage);
            Wallet = new Wallet(Save, Cfg);
            Boosters = new BoosterService(Save, Wallet, Cfg);
            Cosmetics = new CosmeticService(Save, Wallet);
            Achievements = new AchievementTracker(Save, Wallet);
            Progress = new ProgressService(Save, Wallet, Cfg, Achievements);
            Daily = new DailyRewardScheduler(Save, Wallet, Boosters, Cosmetics, Cfg, Clock);
            DailyChallenge = new DailyChallengeService(Save, Wallet, Cfg, new LevelProvider(), Clock);
        }

        /// <summary>Simulates quitting and relaunching the app.</summary>
        public void Reload() => Build();
    }

    public class EconomyTests
    {
        [Test]
        public void RewardFormula()
        {
            var c = new EconomyConfig();
            Assert.AreEqual(10, c.LevelReward(7, false));
            Assert.AreEqual(35, c.LevelReward(20, false));
            Assert.AreEqual(135, c.LevelReward(50, false));
            Assert.AreEqual(165, c.LevelReward(50, true));
            Assert.AreEqual(40, c.LevelReward(1, true));
        }

        [Test]
        public void ConfigJsonOverridesDefaults()
        {
            var c = EconomyConfig.FromJson("{\"levelReward\":12,\"hintCost\":30}");
            Assert.AreEqual(12, c.levelReward);
            Assert.AreEqual(30, c.hintCost);
            Assert.AreEqual(25, c.milestone10Bonus);
            Assert.AreEqual(7, c.dailyRewards.Length);
        }

        [Test]
        public void LevelRewardIsPaidOnlyOnce()
        {
            var s = new Services();
            var o = new LevelOutcome { index = 10, moves = 5 };
            var r1 = s.Progress.Complete(o);
            Assert.IsTrue(r1.firstClear);
            Assert.AreEqual(35, r1.gemsAwarded);
            int afterFirst = s.Wallet.Gems;
            var r2 = s.Progress.Complete(o);
            Assert.IsFalse(r2.firstClear);
            Assert.AreEqual(0, r2.gemsAwarded);
            Assert.AreEqual(afterFirst, s.Wallet.Gems);
            s.Reload();
            Assert.AreEqual(0, s.Progress.Complete(o).gemsAwarded, "Still once after reload");
        }

        [Test]
        public void DuplicateGrantKeyIsRejected()
        {
            var s = new Services();
            Assert.IsTrue(s.Wallet.TryGrant("k", 10, "x"));
            Assert.IsFalse(s.Wallet.TryGrant("k", 10, "x"));
            Assert.AreEqual(10, s.Wallet.Gems);
            Assert.AreEqual(1, s.Save.Data.wallet.history.Count);
        }

        [Test]
        public void BalanceNeverGoesNegative()
        {
            var s = new Services();
            s.Wallet.TryGrant("a", 15, "x");
            Assert.IsFalse(s.Wallet.TrySpend(16, "too much"));
            Assert.AreEqual(15, s.Wallet.Gems);
            Assert.IsTrue(s.Wallet.TrySpend(15, "ok"));
            Assert.AreEqual(0, s.Wallet.Gems);
            Assert.IsFalse(s.Wallet.TrySpend(1, "empty"));
            Assert.Throws<ArgumentOutOfRangeException>(() => s.Wallet.TrySpend(-5, "negative"));
        }

        [Test]
        public void StarsAndPerfectClears()
        {
            Assert.AreEqual(3, ProgressService.StarsFor(new LevelOutcome()));
            Assert.AreEqual(2, ProgressService.StarsFor(new LevelOutcome { undosUsed = 2, hintsUsed = 1 }));
            Assert.AreEqual(1, ProgressService.StarsFor(new LevelOutcome { revealsUsed = 1 }));
        }

        [Test]
        public void ProgressUnlocksNextLevelWithoutLimit()
        {
            var s = new Services();
            for (int i = 1; i <= 120; i++)
            {
                Assert.IsTrue(s.Progress.IsUnlocked(i));
                s.Progress.Complete(new LevelOutcome { index = i, moves = 3 });
            }
            Assert.AreEqual(121, s.Progress.NextLevel);
            Assert.IsTrue(s.Progress.IsUnlocked(121));
            Assert.IsFalse(s.Progress.IsUnlocked(122));
        }
    }

    public class BoosterTests
    {
        [Test]
        public void StarterPackGrantedOnce()
        {
            var s = new Services();
            s.Boosters.GrantStarterPack();
            s.Boosters.GrantStarterPack();
            Assert.AreEqual(s.Cfg.starterHints, s.Boosters.Count(BoosterType.Hint));
            Assert.AreEqual(s.Cfg.starterGems, s.Wallet.Gems);
        }

        [Test]
        public void InventoryUsedBeforeGemsAndGemsNeedConsent()
        {
            var s = new Services();
            s.Boosters.Add(BoosterType.Hint, 1);
            s.Wallet.TryGrant("g", 100, "x");
            Assert.AreEqual(PayMethod.Inventory, s.Boosters.Consume(BoosterType.Hint, false));
            Assert.AreEqual(100, s.Wallet.Gems);
            Assert.AreEqual(PayMethod.None, s.Boosters.Consume(BoosterType.Hint, false), "No silent gem charge");
            Assert.AreEqual(100, s.Wallet.Gems);
            Assert.AreEqual(PayMethod.Gems, s.Boosters.Consume(BoosterType.Hint, true));
            Assert.AreEqual(100 - s.Cfg.hintCost, s.Wallet.Gems);
        }

        [Test]
        public void CannotBuyWithoutGems()
        {
            var s = new Services();
            Assert.IsFalse(s.Boosters.Buy(BoosterType.Assist));
            Assert.AreEqual(0, s.Boosters.Count(BoosterType.Assist));
            s.Wallet.TryGrant("g", s.Cfg.assistCost, "x");
            Assert.IsTrue(s.Boosters.Buy(BoosterType.Assist));
            Assert.AreEqual(1, s.Boosters.Count(BoosterType.Assist));
            Assert.AreEqual(0, s.Wallet.Gems);
        }

        [Test]
        public void HintIsAlwaysSafe()
        {
            var provider = new LevelProvider();
            foreach (int lvl in new[] { 7, 15, 33, 64, 99 })
            {
                var session = new GameSession(provider.GetLevel(lvl), 3);
                int guard = 0;
                while (!session.IsComplete && guard++ < 100)
                {
                    var h = session.FindSafeMove();
                    Assert.IsTrue(h.available, "Level " + lvl + " hint available");
                    Assert.IsTrue(session.TryMove(h.butterfly).Legal, "Level " + lvl + " hint is legal");
                    Assert.IsTrue(session.IsSolvableNow(), "Level " + lvl + " hint keeps puzzle solvable");
                }
                Assert.IsTrue(session.IsComplete, "Following hints solves level " + lvl);
            }
        }

        [Test]
        public void AssistPlanReachesSelectedButterflyLegally()
        {
            var session = new GameSession(IntroLevels.Get(5), 3);
            // Level 5: 0 = R (bottom of chain), needs S then Y moved first.
            var plan = session.AssistPlan(0);
            Assert.IsNotNull(plan);
            Assert.AreEqual(0, plan[plan.Count - 1]);
            foreach (int b in plan) Assert.IsTrue(session.TryMove(b).Legal);
            Assert.IsFalse(session.State.IsWaiting(0));
            Assert.IsTrue(session.IsSolvableNow());
        }

        [Test]
        public void ClearStoneOnlyAddsMoves()
        {
            var provider = new LevelProvider();
            for (int lvl = 30; lvl <= 60; lvl++)
            {
                var def = provider.GetLevel(lvl);
                var session = new GameSession(def, 3);
                if (!session.HasStones) continue;
                for (int c = 0; c < session.Board.Tiles.Length; c++)
                    if (session.Board.Tiles[c] == TileKind.Stone) { Assert.IsTrue(session.ClearStone(c)); break; }
                Assert.IsTrue(session.IsSolvableNow(), "Level " + lvl + " remains solvable after clearing a stone");
                Assert.IsFalse(session.ClearStone(0) && session.Board.Tiles[0] != TileKind.Grass);
            }
        }
    }

    public class SessionTests
    {
        [Test]
        public void UndoRestoresCompleteState()
        {
            var session = new GameSession(IntroLevels.Get(6), 3);
            var before = session.State.Clone();
            int movesBefore = session.Moves;
            int b = session.FindSafeMove().butterfly;
            Assert.IsTrue(session.TryMove(b).Legal);
            Assert.IsFalse(session.State.SameAs(before));
            Assert.IsTrue(session.Undo());
            Assert.IsTrue(session.State.SameAs(before));
            Assert.AreEqual(movesBefore, session.Moves);
            Assert.AreEqual(1, session.UndosUsed);
            Assert.AreEqual(2, session.FreeUndosLeft);
            Assert.IsFalse(session.Undo(), "Nothing left to undo");
        }

        [Test]
        public void IllegalMoveChangesNothing()
        {
            var session = new GameSession(IntroLevels.Get(3), 3);
            var before = session.State.Clone();
            var m = session.TryMove(0); // red is blocked by sky
            Assert.IsFalse(m.Legal);
            Assert.AreEqual(BlockReason.Butterfly, m.Reason);
            Assert.IsTrue(session.State.SameAs(before));
            Assert.AreEqual(0, session.Moves);
            Assert.IsFalse(session.CanUndo);
        }

        [Test]
        public void RestartResetsBoardAndFreeUndos()
        {
            var session = new GameSession(IntroLevels.Get(4), 3);
            session.TryMove(session.FindSafeMove().butterfly);
            session.Undo();
            session.TryMove(session.FindSafeMove().butterfly);
            session.Restart();
            Assert.AreEqual(0, session.Moves);
            Assert.AreEqual(3, session.FreeUndosLeft);
            Assert.AreEqual(session.Board.AllButterfliesMask, session.State.Remaining);
            Assert.IsTrue(session.HasStones);
        }
    }

    public class DailyTests
    {
        [Test]
        public void OneClaimPerDayEvenAcrossReloads()
        {
            var s = new Services();
            Assert.IsTrue(s.Daily.CanClaim());
            var r = s.Daily.Claim();
            Assert.IsNotNull(r);
            Assert.AreEqual(0, r.cycleDay);
            int gems = s.Wallet.Gems;
            Assert.IsNull(s.Daily.Claim());
            s.Reload();
            Assert.IsFalse(s.Daily.CanClaim());
            Assert.IsNull(s.Daily.Claim());
            Assert.AreEqual(gems, s.Wallet.Gems);
            s.Clock.Now = s.Clock.Now.AddHours(10); // still same date (19:00)
            Assert.IsFalse(s.Daily.CanClaim());
        }

        [Test]
        public void CycleAdvancesAndMissedDaysDoNotPunish()
        {
            var s = new Services();
            s.Daily.Claim();
            s.Clock.Now = s.Clock.Now.AddDays(1);
            Assert.AreEqual(1, s.Daily.Claim().cycleDay);
            s.Clock.Now = s.Clock.Now.AddDays(5); // missed four days
            var r = s.Daily.Claim();
            Assert.AreEqual(2, r.cycleDay, "Cycle continues instead of resetting");
            Assert.Greater(s.Wallet.Gems, 0);
            for (int i = 0; i < 4; i++) { s.Clock.Now = s.Clock.Now.AddDays(1); s.Daily.Claim(); }
            s.Clock.Now = s.Clock.Now.AddDays(1);
            Assert.AreEqual(0, s.Daily.Claim().cycleDay, "Seven-day cycle repeats");
        }

        [Test]
        public void ClockMovedBackwardsCannotBeExploited()
        {
            var s = new Services();
            s.Daily.Claim();
            s.Clock.Now = s.Clock.Now.AddDays(-3);
            Assert.IsFalse(s.Daily.CanClaim());
            s.Clock.Now = s.Clock.Now.AddDays(3);
            Assert.IsFalse(s.Daily.CanClaim());
            s.Clock.Now = s.Clock.Now.AddDays(1);
            Assert.IsTrue(s.Daily.CanClaim());
        }

        [Test]
        public void DayFiveGrantsACosmetic()
        {
            var s = new Services();
            for (int i = 0; i < 4; i++) { s.Daily.Claim(); s.Clock.Now = s.Clock.Now.AddDays(1); }
            var r = s.Daily.Claim();
            Assert.AreEqual(4, r.cycleDay);
            Assert.IsNotNull(r.cosmeticId);
            Assert.IsTrue(s.Cosmetics.IsOwned(r.cosmeticId));
        }

        [Test]
        public void DailyChallengeRewardOncePerDate()
        {
            var s = new Services();
            int key = s.DailyChallenge.TodayKey;
            Assert.AreEqual(s.Cfg.dailyChallengeReward, s.DailyChallenge.Complete(key));
            Assert.AreEqual(0, s.DailyChallenge.Complete(key));
            Assert.IsTrue(s.DailyChallenge.CompletedToday);
            Assert.AreEqual(1, s.DailyChallenge.CompletedCount);
            Assert.IsTrue(s.DailyChallenge.TodaysLevel().metrics.verified);
        }
    }

    public class PersistenceTests
    {
        [Test]
        public void SaveAndRestoreAreConsistent()
        {
            var s = new Services();
            s.Boosters.GrantStarterPack();
            s.Progress.Complete(new LevelOutcome { index = 1, moves = 2 });
            s.Progress.Complete(new LevelOutcome { index = 2, moves = 3, hintsUsed = 1 });
            s.Cosmetics.GrantCheapestLocked("t");
            s.Boosters.Consume(BoosterType.Reveal, false);
            s.Daily.Claim();
            var def = new LevelProvider().GetLevel(23);
            s.Progress.RememberSeed(def, UnityEngine.JsonUtility.ToJson(def));
            string before = UnityEngine.JsonUtility.ToJson(s.Save.Data);

            s.Reload();
            string after = UnityEngine.JsonUtility.ToJson(s.Save.Data);
            Assert.AreEqual(before, after);
            Assert.AreEqual(2, s.Progress.HighestCompleted);
            Assert.AreEqual(3, s.Progress.NextLevel);
            Assert.AreEqual(2, s.Progress.Stars(2));
            var saved = s.Progress.SavedSeed(23);
            Assert.AreEqual(def.Fingerprint(), new LevelProvider().Restore(23, saved.seed).Fingerprint());
            Assert.AreEqual(def.Fingerprint(), UnityEngine.JsonUtility.FromJson<LevelDefinition>(saved.json).Fingerprint());
        }

        [Test]
        public void CorruptSaveStartsFresh()
        {
            var storage = new MemoryStorage { Json = "{not json" };
            var save = new SaveSystem(storage);
            Assert.IsNotNull(save.Data);
            Assert.AreEqual(0, save.Data.wallet.gems);
        }

        [Test]
        public void AchievementsPayOnce()
        {
            var s = new Services();
            var r = s.Progress.Complete(new LevelOutcome { index = 1, moves = 2 });
            Assert.IsTrue(r.achievements.Exists(a => a.id == "first_flight"));
            Assert.IsTrue(r.achievements.Exists(a => a.id == "perfect_5") == false);
            int gems = s.Wallet.Gems;
            Assert.AreEqual(0, s.Achievements.Evaluate().Count);
            Assert.AreEqual(gems, s.Wallet.Gems);
        }

        [Test]
        public void CosmeticPurchaseAndEquip()
        {
            var s = new Services();
            Assert.IsFalse(s.Cosmetics.TryBuy("wings_dotted"));
            s.Wallet.TryGrant("g", 200, "x");
            Assert.IsTrue(s.Cosmetics.TryBuy("wings_dotted"));
            Assert.IsFalse(s.Cosmetics.TryBuy("wings_dotted"), "Cannot buy twice");
            Assert.AreEqual(80, s.Wallet.Gems);
            Assert.IsTrue(s.Cosmetics.Equip("wings_dotted"));
            Assert.IsFalse(s.Cosmetics.Equip("wings_lace"), "Cannot equip locked cosmetic");
            s.Reload();
            Assert.AreEqual("wings_dotted", s.Cosmetics.Equipped(CosmeticKind.Wings));
        }
    }
}
