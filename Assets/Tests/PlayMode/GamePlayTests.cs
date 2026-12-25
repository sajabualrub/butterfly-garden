using System.Collections;
using System.IO;
using ButterflyGarden.Core;
using ButterflyGarden.Game;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace ButterflyGarden.Tests
{
    /// <summary>Plays the real game scene: real taps, UI buttons, boosters, rewards and saving.</summary>
    public class GamePlayTests
    {
        string _path;

        bool _fresh;

        [SetUp]
        public void SetUp()
        {
            _path = Path.Combine(Application.temporaryCachePath, "bg_playmode_save.json");
            GameRoot.SavePathOverride = _path;
            _fresh = true;
        }

        void DeleteSave()
        {
            foreach (var p in new[] { _path, _path + ".bak", _path + ".tmp" }) if (File.Exists(p)) File.Delete(p);
        }

        [TearDown]
        public void TearDown()
        {
            Time.timeScale = 1f;
            GameRoot.SavePathOverride = null;
        }

        IEnumerator LoadGame()
        {
            // Shut down any previous game first so a background level load cannot save into the new test.
            if (GameRoot.I != null)
            {
                Object.Destroy(GameRoot.I.gameObject);
                yield return null;
                yield return new WaitForSecondsRealtime(0.5f);
            }
            if (_fresh) { DeleteSave(); _fresh = false; }
            SceneManager.LoadScene("SampleScene");
            yield return null;
            yield return null;
            Assert.IsNotNull(GameRoot.I, "GameRoot should exist in the scene");
            yield return new WaitForSecondsRealtime(0.3f);
        }

        [UnityTest, Timeout(600000)]
        public IEnumerator PlaysTwentyLevelsWithBoostersAndPersistsProgress()
        {
            yield return LoadGame();
            var R = GameRoot.I;
            Assert.AreEqual(1, R.Progress.NextLevel);
            Assert.AreEqual(R.Config.starterGems, R.Wallet.Gems, "Starter gems granted on a fresh save");
            Time.timeScale = 3f;

            var ap = new GameObject("AutoPlayer").AddComponent<AutoPlayer>();
            ap.Levels = 20;
            float t = 0;
            while (!ap.Done && t < 500f) { t += Time.unscaledDeltaTime; yield return null; }
            Debug.Log(ap.Log.ToString());
            Assert.IsTrue(ap.Done, "Auto player finished");
            Assert.AreEqual(0, ap.Failures, ap.Log.ToString());
            Assert.GreaterOrEqual(R.Progress.HighestCompleted, 20);

            // Level 10 and 20 milestones paid their bonus.
            Assert.IsTrue(R.Wallet.HasGranted("level:10"));
            Assert.IsTrue(R.Wallet.HasGranted("level:20"));

            // What is on disk matches what the game holds in memory.
            var reloaded = new SaveSystem(new FileStorage(_path));
            Assert.AreEqual(R.Wallet.Gems, reloaded.Data.wallet.gems);
            Assert.AreEqual(R.Progress.HighestCompleted, reloaded.Data.progress.highestCompleted);
            Assert.AreEqual(R.Boosters.Count(BoosterType.Hint), reloaded.Data.boosters.counts[(int)BoosterType.Hint]);
            Assert.GreaterOrEqual(reloaded.Data.wallet.gems, 0);
        }

        [UnityTest, Timeout(120000)]
        public IEnumerator ProgressSurvivesSceneReload()
        {
            yield return LoadGame();
            var R = GameRoot.I;
            Assert.AreEqual(1, R.Progress.NextLevel, "Fresh save");
            R.Progress.Complete(new LevelOutcome { index = 1, moves = 2 });
            int gems = R.Wallet.Gems;
            R.Daily.Claim();
            // Settings and an equipped cosmetic must survive a relaunch too.
            R.Save.Data.settings.music = 0.2f;
            R.Save.Data.settings.tips = false;
            R.Save.Data.settings.reducedMotion = true;
            R.Save.Save();
            R.Wallet.TryGrant("test:cosmetic", 120, "test");
            Assert.IsTrue(R.Cosmetics.TryBuy("wings_dotted"));
            Assert.IsTrue(R.Cosmetics.Equip("wings_dotted"));
            int afterClaim = R.Wallet.Gems;
            Assert.Greater(afterClaim, gems - 120);

            yield return LoadGame();   // simulates quitting and relaunching
            R = GameRoot.I;
            Assert.AreEqual(2, R.Progress.NextLevel);
            Assert.AreEqual(afterClaim, R.Wallet.Gems);
            Assert.IsFalse(R.Daily.CanClaim(), "Reloading must not allow a second daily claim");
            Assert.IsNull(R.Daily.Claim());
            Assert.AreEqual(afterClaim, R.Wallet.Gems);
            Assert.AreEqual(0.2f, R.Save.Data.settings.music, 0.001f);
            Assert.IsFalse(R.Save.Data.settings.tips);
            Assert.IsTrue(R.Save.Data.settings.reducedMotion);
            Assert.IsTrue(R.Board.ReducedMotion, "Restored settings are applied on launch");
            Assert.AreEqual("wings_dotted", R.Cosmetics.Equipped(CosmeticKind.Wings));
            Assert.IsTrue(R.Cosmetics.IsOwned("wings_dotted"));
        }

        [UnityTest, Timeout(120000)]
        public IEnumerator GeneratedLevelRestoresIdenticallyAfterReload()
        {
            yield return LoadGame();
            var R = GameRoot.I;
            for (int i = 1; i <= 14; i++) R.Progress.Complete(new LevelOutcome { index = i, moves = 1 });
            R.Game.PlayLevel(15);
            float t = 0;
            while ((R.Game.Session == null || R.Game.Session.Level.index != 15) && t < 30f) { t += Time.unscaledDeltaTime; yield return null; }
            Assert.IsNotNull(R.Game.Session);
            string fp = R.Game.Session.Level.Fingerprint();
            long seed = R.Game.Session.Level.seed;

            yield return LoadGame();
            R = GameRoot.I;
            R.Game.PlayLevel(15);
            t = 0;
            while ((R.Game.Session == null || R.Game.Session.Level.index != 15) && t < 30f) { t += Time.unscaledDeltaTime; yield return null; }
            Assert.AreEqual(fp, R.Game.Session.Level.Fingerprint());
            Assert.AreEqual(seed, R.Progress.SavedSeed(15).seed);
        }
    }
}
