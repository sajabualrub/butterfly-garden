using System.Collections.Generic;
using ButterflyGarden.Core;
using NUnit.Framework;

namespace ButterflyGarden.Tests
{
    public class RulesTests
    {
        static LevelDefinition Parse(string[] map, params string[] e) => LevelText.Parse(map, e);

        [Test]
        public void ButterflyLandsOnMatchingFlower()
        {
            var def = Parse(new[] { ".....", ".....", "....." }, "B 0 1 R r", "F 4 1 r 1");
            var b = new Board(def);
            var s = PuzzleState.Initial(b);
            var path = new List<int>();
            var m = Rules.Simulate(b, s, 0, path);
            Assert.IsTrue(m.Legal);
            Assert.AreEqual(0, m.Flower);
            Assert.AreEqual(5, path.Count);
        }

        [Test]
        public void WrongColorFlowerBlocksUntilFullThenIsFlownOver()
        {
            var def = Parse(new[] { "......" }, "B 0 0 R r", "F 2 0 s 1", "F 5 0 r 1", "B 3 0 L s");
            var b = new Board(def);
            var s = PuzzleState.Initial(b);
            var m = Rules.Simulate(b, s, 0);
            Assert.IsFalse(m.Legal);
            Assert.AreEqual(BlockReason.Flower, m.Reason);
            var sky = Rules.Simulate(b, s, 1);
            Assert.IsTrue(sky.Legal);
            Rules.Apply(s, sky);
            m = Rules.Simulate(b, s, 0);
            Assert.IsTrue(m.Legal, "Full flowers are flown over");
            Assert.AreEqual(1, m.Flower);
            Assert.AreEqual(1, m.BloomsPassed);
        }

        [Test]
        public void ButterflyStonesHedgesAndEdgeBlock()
        {
            var def = Parse(new[] { ".o.#." }, "B 0 0 R r", "B 2 0 R s", "B 4 0 R r", "F 0 0 r 2");
            // Flower placed on a butterfly cell is never used; we only check blocks here.
            var b = new Board(Parse(new[] { ".o.#." }, "B 0 0 R r", "B 2 0 R s", "B 4 0 R r"));
            var s = PuzzleState.Initial(b);
            Assert.AreEqual(BlockReason.Stone, Rules.Simulate(b, s, 0).Reason);
            Assert.AreEqual(BlockReason.Hedge, Rules.Simulate(b, s, 1).Reason);
            Assert.AreEqual(BlockReason.Edge, Rules.Simulate(b, s, 2).Reason);
            Assert.IsNotNull(def);
        }

        [Test]
        public void BreezeRedirectsFlight()
        {
            var def = Parse(new[] { "..", "..", ">." }, "B 0 2 D r", "F 1 0 r 1");
            var b = new Board(def);
            var m = Rules.Simulate(b, PuzzleState.Initial(b), 0);
            Assert.IsTrue(m.Legal);
        }

        [Test]
        public void VineOpensWhenFlowerOfItsColorIsFull()
        {
            var def = Parse(new[] { "....", "...." }, "B 0 1 R r", "V 2 1 s", "F 3 1 r 1", "B 0 0 R s", "F 3 0 s 1");
            var b = new Board(def);
            var s = PuzzleState.Initial(b);
            Assert.AreEqual(BlockReason.Vine, Rules.Simulate(b, s, 0).Reason);
            Rules.Apply(s, Rules.Simulate(b, s, 1));
            Assert.IsTrue(Rules.Simulate(b, s, 0).Legal);
        }
    }

    public class SolverTests
    {
        [Test]
        public void AllIntroLevelsAreSolvableAndBalanced()
        {
            for (int i = 1; i <= IntroLevels.Count; i++)
            {
                var def = IntroLevels.Get(i);
                Assert.IsTrue(def.metrics.verified, "Intro level " + i + " must be solvable");
                Assert.IsTrue(LevelAnalyzer.ReplaySolution(new Board(def), def.solution), "Intro " + i + " solution replays");
            }
        }

        [Test]
        public void DetectsUnsolvablePuzzle()
        {
            // Two butterflies facing each other: deadlock.
            var def = LevelText.Parse(new[] { "....", "...." }, new[] { "B 1 0 R r", "B 2 0 L s", "F 0 1 r 1", "F 3 1 s 1" });
            var res = Solver.Solve(new Board(def), PuzzleState.Initial(new Board(def)));
            Assert.IsFalse(res.Solved);
            Assert.IsFalse(res.Aborted);
            Assert.IsFalse(LevelAnalyzer.Analyze(def).verified);
        }

        [Test]
        public void IntroLevelSevenContainsARealDeadEnd()
        {
            var session = new GameSession(IntroLevels.Get(7), 3);
            // Butterfly order in level 7: 0 = R1 (0,1)U, 1 = R2 (2,5)L, 2 = S, 3 = Y.
            Assert.IsTrue(session.TryMove(3).Legal);  // yellow fills, opening the way for R1
            Assert.IsTrue(session.TryMove(0).Legal);  // R1 takes the lower rose flower
            Assert.IsFalse(session.IsSolvableNow(), "R2 can now only fly past the full flower");
            var hint = session.FindSafeMove();
            Assert.IsTrue(hint.deadEnd);
            Assert.IsFalse(hint.available);
        }
    }

    public class GeneratorTests
    {
        static readonly LevelProvider Provider = new LevelProvider();

        [Test]
        public void FirstHundredLevelsAreGeneratedAndVerified()
        {
            int fallbacks = 0;
            for (int i = 1; i <= 100; i++)
            {
                var def = Provider.GetLevel(i);
                Assert.IsTrue(def.metrics.verified, "Level " + i + " verified");
                Assert.IsTrue(LevelAnalyzer.ReplaySolution(new Board(def), def.solution), "Level " + i + " stored solution replays");
                // Independent check with a fresh solver run.
                var b = new Board(def);
                Assert.IsTrue(Solver.Solve(b, PuzzleState.Initial(b)).Solved, "Level " + i + " re-solved");
                Assert.AreEqual(i, def.index);
                if (def.isFallback) fallbacks++;
            }
            Assert.AreEqual(0, fallbacks, "Generator should not need fallbacks in the first 100 levels");
        }

        [Test]
        public void DistantLevelsStillGenerate()
        {
            foreach (int i in new[] { 250, 365, 700, 1500, 4000, 10000 })
            {
                var def = Provider.GetLevel(i);
                Assert.IsTrue(def.metrics.verified, "Level " + i);
                Assert.IsFalse(def.isFallback, "Level " + i + " generated, not fallback");
            }
        }

        [Test]
        public void GenerationTimeStaysReasonable()
        {
            var sw = System.Diagnostics.Stopwatch.StartNew();
            long worst = 0; int worstLevel = 0;
            foreach (int i in new[] { 120, 180, 240, 300, 365, 500, 750, 1000 })
            {
                var t0 = sw.ElapsedMilliseconds;
                new LevelProvider().GetLevel(i);
                long ms = sw.ElapsedMilliseconds - t0;
                if (ms > worst) { worst = ms; worstLevel = i; }
            }
            UnityEngine.Debug.Log("Worst generation time (desktop editor, Mono): " + worst + " ms at level " + worstLevel);
            // Generation runs on a background thread in the game; keep the desktop budget well under a second
            // so slower phones (assumed 3-4x) stay within a short loading animation.
            Assert.Less(worst, 1000, "Level " + worstLevel + " took " + worst + " ms");
        }

        [Test]
        public void SeedsAreReproducible()
        {
            foreach (int i in new[] { 11, 37, 88, 150 })
            {
                var a = new LevelProvider().GetLevel(i);
                var b = new LevelProvider().GetLevel(i);
                Assert.AreEqual(a.Fingerprint(), b.Fingerprint(), "Level " + i + " deterministic");
                var restored = Provider.Restore(i, a.seed);
                Assert.AreEqual(a.Fingerprint(), restored.Fingerprint(), "Level " + i + " restores from seed");
                Assert.AreEqual(a.name, restored.name);
            }
        }

        [Test]
        public void DailyChallengeIsFixedPerDate()
        {
            var a = Provider.GetDaily(20261028, 40);
            var b = new LevelProvider().GetDaily(20261028, 49);
            Assert.AreEqual(a.Fingerprint(), b.Fingerprint());
            Assert.IsTrue(a.metrics.verified);
            var c = Provider.GetDaily(20261029, 40);
            Assert.AreNotEqual(a.Fingerprint(), c.Fingerprint());
        }

        [Test]
        public void DifficultyStaysWithinBoundsAndRisesGradually()
        {
            float early = 0, mid = 0, late = 0;
            for (int i = 11; i <= 30; i++) early += Provider.GetLevel(i).metrics.difficulty;
            for (int i = 51; i <= 70; i++) mid += Provider.GetLevel(i).metrics.difficulty;
            for (int i = 81; i <= 100; i++) late += Provider.GetLevel(i).metrics.difficulty;
            Assert.Less(early / 20, mid / 20, "Average difficulty rises from early to mid levels");
            Assert.Less(mid / 20, late / 20 + 0.5f, "Average difficulty does not fall back noticeably");

            for (int i = 11; i <= 100; i++)
            {
                var spec = Progression.SpecFor(i);
                var m = Provider.GetLevel(i).metrics;
                Assert.LessOrEqual(m.difficulty, spec.targetDifficulty + 3.5f, "Level " + i + " is not a spike");
                Assert.LessOrEqual(m.butterflies, spec.butterflies, "Level " + i + " respects butterfly budget");
            }
            for (int i = 1; i <= 10; i++)
                Assert.LessOrEqual(Provider.GetLevel(i).metrics.butterflies, 5, "Tutorial " + i + " stays small");
        }

        [Test]
        public void TransformsPreserveSolvability()
        {
            for (int i = 5; i <= 10; i++)
            {
                var d = LevelTransforms.MirrorY(LevelTransforms.MirrorX(IntroLevels.Get(i)));
                d = LevelTransforms.PermuteColors(d, new[] { 5, 4, 3, 2, 1, 0 });
                d.solution = new int[0];
                Assert.IsTrue(LevelAnalyzer.Analyze(d).verified, "Transformed intro " + i);
            }
            Assert.IsTrue(FallbackLibrary.Get(123).metrics.verified);
        }
    }
}
