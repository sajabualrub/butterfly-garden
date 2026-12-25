using System;

namespace ButterflyGarden.Core
{
    /// <summary>Parameters handed to the generator for one level.</summary>
    public sealed class LevelSpec
    {
        public int index;
        public int width, height;
        public int butterflies, colors, maxCapacity;
        public int stones, breezes, vines;
        public int[] templates = { LayoutTemplates.Full };
        public float multiFlowerChance;   // chance a color splits into several flowers (creates contention)
        public float dependencyBias;      // preference for butterflies that block each other
        public float bloomBias;           // preference for flights over bloomed flowers
        public float breezeBias;
        public float targetDifficulty;
        public float minDifficulty, maxDifficulty;
        public int candidates;
        public bool isChallenge, isRecovery, isMilestone;
        public string newMechanic = "";
        public string tip = "";
    }

    /// <summary>
    /// The long-term difficulty curve. Growth is logarithmic so the game keeps scaling for months
    /// without walls; rhythm modifiers add recovery levels after milestones and spikes are capped.
    /// </summary>
    public static class Progression
    {
        public const int BreezeLevel = 8;     // introduced in hand-made level 8
        public const int VineLevel = 21;
        public const int TripleFlowerLevel = 61;
        public const int ChallengeEvery = 25;

        public static float BaseDifficulty(int index)
        {
            if (index <= IntroLevels.Count) return 1f + index * 0.32f;
            float t = index - IntroLevels.Count;
            // Calibrated against generator output: ~3.6 at level 11, ~7.8 at 60, ~11 at 200, ~13 at 365.
            return Math.Min(14.5f, 3.4f + 2.4f * (float)Math.Log(1 + t / 10f) + 0.003f * t);
        }

        public static bool IsChallenge(int index) => index > IntroLevels.Count && index % ChallengeEvery == 0;

        public static LevelSpec SpecFor(int index)
        {
            if (index < 1) throw new ArgumentOutOfRangeException(nameof(index));
            var s = new LevelSpec { index = index };
            int t = Math.Max(0, index - IntroLevels.Count);

            s.isChallenge = IsChallenge(index);
            s.isMilestone = index % 10 == 0;
            s.isRecovery = !s.isChallenge && (index % 10 == 1 || index % 10 == 6) && index > 20;

            // Board size grows slowly; portrait shaped.
            s.width = index < 26 ? 5 : index < 70 ? 6 : 7;
            s.height = index < 18 ? 6 : index < 45 ? 7 : index < 95 ? 8 : 9;

            double grow = 1 - Math.Exp(-t / 70.0);
            // Butterfly count plateaus around 22; later variety comes from layouts and mechanic mixes.
            int n = Math.Min(20, (int)Math.Round(5 + 8 * grow + Math.Max(0, index - 120) / 45.0));
            s.colors = Math.Min(6, 2 + t / 16);
            s.maxCapacity = index >= TripleFlowerLevel ? 3 : 2;
            s.stones = Math.Min(4, t / 14);
            s.breezes = index >= 12 ? Math.Min(4, 1 + t / 30) : 0;
            s.vines = index >= VineLevel ? Math.Min(3, 1 + (index - VineLevel) / 45) : 0;
            s.multiFlowerChance = Math.Min(0.75f, 0.15f + t * 0.006f);
            s.dependencyBias = Math.Min(1.4f, 0.35f + t * 0.012f);
            s.bloomBias = Math.Min(1.3f, 0.3f + t * 0.01f);
            s.breezeBias = 0.8f;
            s.candidates = 8;

            if (index < 30) s.templates = new[] { LayoutTemplates.Full, LayoutTemplates.RoundedCorners, LayoutTemplates.Pond };
            else if (index < 60) s.templates = new[] { LayoutTemplates.Full, LayoutTemplates.RoundedCorners, LayoutTemplates.Pond, LayoutTemplates.Notched, LayoutTemplates.Hourglass };
            else s.templates = new[] { LayoutTemplates.RoundedCorners, LayoutTemplates.Pond, LayoutTemplates.Notched, LayoutTemplates.Hourglass, LayoutTemplates.TwinGardens, LayoutTemplates.Ring, LayoutTemplates.Hedgerows, LayoutTemplates.Full };

            float target = BaseDifficulty(index);

            // New mechanic: easy introduction, then a few reinforcing levels before mixing.
            if (index == VineLevel)
            {
                s.newMechanic = "vine";
                s.tip = "Vines stay closed until a flower of their color is full.";
                n = Math.Max(4, n - 2); s.stones = 0; s.breezes = 0; target -= 1.2f;
            }
            else if (index == TripleFlowerLevel)
            {
                s.newMechanic = "capacity3";
                s.tip = "Big blossoms can hold three butterflies.";
                target -= 0.8f;
            }
            else if (index > VineLevel && index <= VineLevel + 3)
            {
                s.breezes = Math.Min(s.breezes, 1); target -= 0.4f;
            }

            if (s.isRecovery) { target -= 0.9f; n = Math.Max(4, n - 1); }
            if (s.isMilestone && !s.isChallenge) target += 0.4f;
            if (s.isChallenge)
            {
                target += 1.3f; n += 2; s.candidates = 10;
                s.dependencyBias += 0.3f; s.bloomBias += 0.3f;
                s.tip = "Challenge garden! Bonus gems for clearing it.";
            }

            s.butterflies = Math.Min(Board.MaxButterflies, n);

            // Crowded gardens get fewer obstacles so the generator always has room to build paths.
            int obstacleBudget = Math.Max(2, 26 - s.butterflies);
            while (s.stones + s.breezes + s.vines > obstacleBudget)
            {
                if (s.stones > 0) s.stones--;
                else if (s.breezes > 1) s.breezes--;
                else if (s.vines > 1) s.vines--;
                else break;
            }
            s.colors = Math.Max(2, Math.Min(s.colors, s.butterflies / 2));
            s.targetDifficulty = target;
            s.minDifficulty = target - 1.5f;
            s.maxDifficulty = target + 1.5f;
            return s;
        }

        /// <summary>Spec for the daily challenge: a fixed, mid-to-hard garden that varies by weekday.</summary>
        public static LevelSpec DailySpec(int yyyymmdd, int playerLevel)
        {
            int dow = (int)(Rng.Hash((ulong)yyyymmdd) % 7);
            int equiv = Math.Max(30, Math.Min(140, playerLevel + 10)) + dow * 4;
            var s = SpecFor(equiv);
            s.isChallenge = false; s.isMilestone = false; s.isRecovery = false;
            s.newMechanic = ""; s.tip = "Daily challenge: one special garden each day.";
            s.candidates = 6;
            return s;
        }
    }
}
