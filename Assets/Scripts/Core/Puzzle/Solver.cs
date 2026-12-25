using System.Collections.Generic;

namespace ButterflyGarden.Core
{
    public sealed class SolveResult
    {
        public bool Solved;
        public bool Aborted;   // node budget exhausted before a definite answer
        public int Nodes;
        public int[] Moves = new int[0];
    }

    /// <summary>
    /// Exact depth-first solver with a dead-state table. Every move removes a butterfly, so the
    /// search depth is bounded by the butterfly count and the graph is acyclic.
    /// </summary>
    public sealed class Solver
    {
        public const int DefaultBudget = 400000;

        readonly Board _b;
        readonly int _budget;
        readonly HashSet<StateKey> _dead = new HashSet<StateKey>();
        readonly List<int> _path = new List<int>();
        int _nodes;
        bool _aborted;

        Solver(Board b, int budget) { _b = b; _budget = budget; }

        public static SolveResult Solve(Board b, PuzzleState start, int budget = DefaultBudget)
        {
            var s = new Solver(b, budget);
            var st = start.Clone();
            bool ok = s.Dfs(st.Remaining, st.Fills);
            var res = new SolveResult { Solved = ok, Aborted = !ok && s._aborted, Nodes = s._nodes };
            if (ok)
            {
                s._path.Reverse();
                res.Moves = s._path.ToArray();
            }
            return res;
        }

        public static bool IsSolvable(Board b, PuzzleState start, int budget = DefaultBudget)
            => Solve(b, start, budget).Solved;

        bool Dfs(ulong remaining, byte[] fills)
        {
            if (remaining == 0) return true;
            var key = new StateKey(remaining, PuzzleState.PackFills(fills));
            if (_dead.Contains(key)) return false;
            if (++_nodes > _budget) { _aborted = true; return false; }

            ulong rem = remaining;
            while (rem != 0)
            {
                int bi = Rules.TrailingZeros(rem);
                rem &= rem - 1;
                var m = Rules.Simulate(_b, remaining, fills, bi);
                if (!m.Legal) continue;
                fills[m.Flower]++;
                bool ok = Dfs(remaining & ~(1UL << bi), fills);
                fills[m.Flower]--;
                if (ok) { _path.Add(bi); return true; }
                if (_aborted) return false;
            }
            _dead.Add(key);
            return false;
        }
    }
}
