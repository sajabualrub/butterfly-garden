using System.Collections.Generic;

namespace ButterflyGarden.Core
{
    public sealed class HintResult
    {
        public bool available;     // a safe move exists
        public bool deadEnd;       // current state cannot be solved: the player must undo or restart
        public int butterfly = -1;
        public int flower = -1;
        public List<int> path = new List<int>();
    }

    /// <summary>
    /// One play-through of one level: moves, undo history, restart and the puzzle side of every
    /// booster. Contains no payment or rendering logic.
    /// </summary>
    public sealed class GameSession
    {
        public const int SolverBudget = 250000;

        sealed class Snapshot
        {
            public PuzzleState State;
            public int Moves;
        }

        readonly Stack<Snapshot> _history = new Stack<Snapshot>();
        readonly Dictionary<StateKey, bool> _solvableCache = new Dictionary<StateKey, bool>();

        public LevelDefinition Level { get; }
        public Board Board { get; private set; }
        public PuzzleState State { get; private set; }

        public int Moves { get; private set; }
        public int UndosUsed { get; private set; }
        public int FreeUndosLeft { get; private set; }
        public int HintsUsed, RevealsUsed, AssistsUsed, StonesCleared;
        readonly int _freeUndos;

        public GameSession(LevelDefinition level, int freeUndos)
        {
            Level = level;
            _freeUndos = freeUndos;
            Restart();
            HintsUsed = RevealsUsed = AssistsUsed = StonesCleared = 0;
            UndosUsed = 0;
            FreeUndosLeft = freeUndos;
        }

        public bool IsComplete => State.IsSolved;
        public bool CanUndo => _history.Count > 0;
        public int RemainingButterflies => State.RemainingCount;

        public LevelOutcome Outcome() => new LevelOutcome
        {
            index = Level.index, isChallenge = Level.isChallenge, moves = Moves, undosUsed = UndosUsed,
            hintsUsed = HintsUsed, revealsUsed = RevealsUsed, assistsUsed = AssistsUsed, stonesCleared = StonesCleared
        };

        /// <summary>Resets butterflies and flowers. Free undos refill; booster usage stays recorded.</summary>
        public void Restart()
        {
            Board = new Board(Level);
            State = PuzzleState.Initial(Board);
            _history.Clear();
            _solvableCache.Clear();
            Moves = 0;
            FreeUndosLeft = _freeUndos;
        }

        public MoveResult Preview(int butterfly, List<int> path = null) => Rules.Simulate(Board, State, butterfly, path);

        /// <summary>Attempts the move. Illegal moves change nothing.</summary>
        public MoveResult TryMove(int butterfly, List<int> path = null)
        {
            if (butterfly < 0 || butterfly >= Board.ButterflyCount || IsComplete)
                return new MoveResult { Butterfly = butterfly, Flower = -1, Reason = BlockReason.Butterfly, BlockCell = -1 };
            var m = Rules.Simulate(Board, State, butterfly, path);
            if (!m.Legal) return m;
            _history.Push(new Snapshot { State = State.Clone(), Moves = Moves });
            Rules.Apply(State, m);
            Moves++;
            return m;
        }

        /// <summary>True when the next undo is free.</summary>
        public bool NextUndoFree => FreeUndosLeft > 0;

        /// <summary>Restores the complete previous state (butterflies, flower fills, move counter).</summary>
        public bool Undo()
        {
            if (_history.Count == 0) return false;
            var s = _history.Pop();
            State = s.State;
            Moves = s.Moves;
            UndosUsed++;
            if (FreeUndosLeft > 0) FreeUndosLeft--;
            return true;
        }

        public bool IsSolvableNow()
        {
            if (State.IsSolved) return true;
            var key = State.Key;
            if (_solvableCache.TryGetValue(key, out bool v)) return v;
            v = Solver.Solve(Board, State, SolverBudget).Solved;
            _solvableCache[key] = v;
            return v;
        }

        /// <summary>
        /// A move that keeps the puzzle solvable. Never returns a dead-end move: if the player is
        /// already in a dead end, <see cref="HintResult.deadEnd"/> is set instead.
        /// </summary>
        public HintResult FindSafeMove()
        {
            var h = new HintResult();
            if (State.IsSolved) return h;
            var sol = Solver.Solve(Board, State, SolverBudget);
            if (!sol.Solved || sol.Moves.Length == 0)
            {
                h.deadEnd = !sol.Aborted;
                if (sol.Aborted) h.deadEnd = !IsSolvableNow();
                return h;
            }
            h.available = true;
            h.butterfly = sol.Moves[0];
            var m = Rules.Simulate(Board, State, h.butterfly, h.path);
            h.flower = m.Flower;
            return h;
        }

        /// <summary>
        /// Moves needed so that <paramref name="butterfly"/> reaches its flower, using only legal moves
        /// and keeping the puzzle solvable. Returns null when no such plan exists.
        /// </summary>
        public List<int> AssistPlan(int butterfly, int maxPrefix = 4)
        {
            if (!State.IsWaiting(butterfly)) return null;
            for (int depth = 0; depth <= maxPrefix; depth++)
            {
                var plan = new List<int>();
                int budget = 20000;
                if (AssistSearch(State.Clone(), butterfly, depth, plan, ref budget)) return plan;
            }
            return null;
        }

        bool AssistSearch(PuzzleState s, int target, int depth, List<int> plan, ref int budget)
        {
            if (--budget < 0) return false;
            var m = Rules.Simulate(Board, s, target);
            if (m.Legal)
            {
                var after = s.Clone();
                Rules.Apply(after, m);
                if (after.IsSolved || Solver.Solve(Board, after, SolverBudget).Solved)
                {
                    plan.Add(target);
                    return true;
                }
            }
            if (depth == 0) return false;
            var moves = new List<MoveResult>();
            Rules.LegalMoves(Board, s.Remaining, s.Fills, moves);
            foreach (var mv in moves)
            {
                if (mv.Butterfly == target) continue;
                var next = s.Clone();
                Rules.Apply(next, mv);
                plan.Add(mv.Butterfly);
                if (AssistSearch(next, target, depth - 1, plan, ref budget)) return true;
                plan.RemoveAt(plan.Count - 1);
            }
            return false;
        }

        public bool HasStones
        {
            get { foreach (var t in Board.Tiles) if (t == TileKind.Stone) return true; return false; }
        }

        /// <summary>Removes a stone for the rest of this attempt. Only ever adds legal moves, so a solvable puzzle stays solvable.</summary>
        public bool ClearStone(int cell)
        {
            if (cell < 0 || cell >= Board.Tiles.Length || Board.Tiles[cell] != TileKind.Stone) return false;
            Board.Tiles[cell] = TileKind.Grass;
            _solvableCache.Clear();
            StonesCleared++;
            return true;
        }
    }
}
