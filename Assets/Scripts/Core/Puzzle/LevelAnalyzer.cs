using System;
using System.Collections.Generic;

namespace ButterflyGarden.Core
{
    /// <summary>
    /// Verifies a level with the exact solver and measures how it plays:
    /// branching, blocking chains, and how often random play walks into a dead end.
    /// </summary>
    public static class LevelAnalyzer
    {
        public const int DefaultPlayouts = 160;

        public static LevelMetrics Analyze(LevelDefinition def, int playouts = DefaultPlayouts, int budget = Solver.DefaultBudget)
        {
            var b = new Board(def);
            var start = PuzzleState.Initial(b);
            var m = new LevelMetrics
            {
                butterflies = b.ButterflyCount,
                flowers = b.FlowerCount,
                stones = def.CountTiles(TileKind.Stone),
                breezes = def.CountTiles(TileKind.Breeze),
                vines = def.CountTiles(TileKind.Vine),
            };
            var colors = new HashSet<int>();
            for (int i = 0; i < b.ButterflyCount; i++) colors.Add(b.BColor[i]);
            m.colors = colors.Count;

            if (!CapacitiesBalanced(b))
            {
                m.verified = false;
                return m;
            }

            // Prefer the stored solution if it replays; otherwise search.
            if (def.solution != null && def.solution.Length == b.ButterflyCount && ReplaySolution(b, def.solution))
            {
                m.verified = true;
                m.solverNodes = Solver.Solve(b, start, budget).Nodes;
            }
            else
            {
                var sol = Solver.Solve(b, start, budget);
                m.verified = sol.Solved;
                m.solverNodes = sol.Nodes;
                if (sol.Solved) def.solution = sol.Moves;
            }
            if (!m.verified) return m;

            m.initialLegalMoves = Rules.LegalMoves(b, start.Remaining, start.Fills, null);
            ComputeDependencies(b, start, out m.dependencyEdges, out m.maxChainDepth);

            // Count moves in the verified solution that fly over a bloomed flower.
            var s = start.Clone();
            foreach (int bi in def.solution)
            {
                var mv = Rules.Simulate(b, s, bi);
                if (mv.BloomsPassed > 0) m.bloomPassMoves++;
                Rules.Apply(s, mv);
            }

            Playouts(b, start, (ulong)def.seed ^ 0xA5A5A5A5UL, playouts, out m.randomFailRate, out m.avgLegalMoves);
            m.difficulty = DifficultyModel.Score(m);
            return m;
        }

        public static bool CapacitiesBalanced(Board b)
        {
            var need = new int[PuzzleColors.Count];
            for (int i = 0; i < b.ButterflyCount; i++) need[b.BColor[i]]++;
            for (int f = 0; f < b.FlowerCount; f++) need[b.FColor[f]] -= b.FCap[f];
            foreach (int n in need) if (n != 0) return false;
            return true;
        }

        public static bool ReplaySolution(Board b, int[] moves)
        {
            var s = PuzzleState.Initial(b);
            foreach (int bi in moves)
            {
                if (bi < 0 || bi >= b.ButterflyCount) return false;
                var mv = Rules.Simulate(b, s, bi);
                if (!mv.Legal) return false;
                Rules.Apply(s, mv);
            }
            return s.IsSolved;
        }

        static void ComputeDependencies(Board b, PuzzleState s, out int edges, out int maxDepth)
        {
            int n = b.ButterflyCount;
            var blocker = new int[n];
            edges = 0;
            for (int i = 0; i < n; i++)
            {
                blocker[i] = -1;
                var mv = Rules.Simulate(b, s, i);
                if (!mv.Legal && mv.Reason == BlockReason.Butterfly && mv.BlockCell >= 0)
                {
                    blocker[i] = b.ButterflyAt[mv.BlockCell];
                    edges++;
                }
            }
            maxDepth = 0;
            for (int i = 0; i < n; i++)
            {
                int d = 0, cur = i;
                while (blocker[cur] >= 0 && d <= n) { cur = blocker[cur]; d++; }
                maxDepth = Math.Max(maxDepth, Math.Min(d, n));
            }
        }

        static void Playouts(Board b, PuzzleState start, ulong seed, int count, out float failRate, out float avgLegal)
        {
            var rng = new Rng(seed);
            var moves = new List<MoveResult>();
            int fails = 0;
            long legalSum = 0, steps = 0;
            for (int p = 0; p < count; p++)
            {
                var s = start.Clone();
                while (!s.IsSolved)
                {
                    int legal = Rules.LegalMoves(b, s.Remaining, s.Fills, moves);
                    if (legal == 0) { fails++; break; }
                    legalSum += legal; steps++;
                    Rules.Apply(s, moves[rng.Range(0, legal)]);
                }
            }
            failRate = count > 0 ? fails / (float)count : 0f;
            avgLegal = steps > 0 ? legalSum / (float)steps : 0f;
        }
    }

    /// <summary>Single number used to place a level on the progression curve.</summary>
    public static class DifficultyModel
    {
        public static float Score(LevelMetrics m)
        {
            float mechanics = (m.stones > 0 ? 1 : 0) + (m.breezes > 0 ? 1 : 0) + (m.vines > 0 ? 1 : 0);
            float bloom = m.butterflies > 0 ? m.bloomPassMoves / (float)m.butterflies : 0f;
            float openness = m.butterflies > 0 ? m.avgLegalMoves / m.butterflies : 1f;
            float score =
                0.32f * m.butterflies +
                5.5f * m.randomFailRate +
                0.55f * m.maxChainDepth +
                0.10f * m.dependencyEdges +
                1.6f * bloom +
                0.35f * mechanics +
                0.20f * Math.Max(0, m.colors - 2) +
                0.45f * (float)Math.Log10(m.solverNodes + 1) +
                1.2f * (1f - Math.Min(1f, openness * 2f));
            return (float)Math.Round(score, 3);
        }
    }
}
