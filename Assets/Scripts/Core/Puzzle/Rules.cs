using System.Collections.Generic;

namespace ButterflyGarden.Core
{
    public enum BlockReason { None, Edge, Hedge, Stone, Butterfly, Flower, Vine, Loop }

    public struct MoveResult
    {
        public bool Legal;
        public int Butterfly;
        public int Flower;        // landing flower when legal
        public BlockReason Reason;
        public int BlockCell;     // cell that stopped the flight, -1 for garden edge
        public int BloomsPassed;  // number of full flowers flown over
    }

    /// <summary>
    /// The Butterfly Garden rules.
    ///
    /// Tapping a butterfly sends it flying straight ahead, cell by cell:
    ///  * Breeze tiles turn it to the breeze direction.
    ///  * A flower of its own color with free room is where it lands (the move succeeds).
    ///  * A flower that is completely full has bloomed open: butterflies fly over it.
    ///  * Any other flower, a waiting butterfly, a stone, a hedge, a closed vine or the edge of
    ///    the garden stops the flight and the butterfly returns: the move is not made.
    ///  * A vine of color C stays closed until some flower of color C is full.
    ///
    /// Because filling a flower opens it up, the order of moves changes where later butterflies
    /// can fly. That is what creates real dead ends and planning.
    /// </summary>
    public static class Rules
    {
        public static bool IsFull(Board b, byte[] fills, int flower) => fills[flower] >= b.FCap[flower];

        public static bool VineOpen(Board b, byte[] fills, int color)
        {
            for (int f = 0; f < b.FlowerCount; f++)
                if (b.FColor[f] == color && fills[f] >= b.FCap[f]) return true;
            return false;
        }

        public static MoveResult Simulate(Board b, PuzzleState s, int butterfly, List<int> path = null)
            => Simulate(b, s.Remaining, s.Fills, butterfly, path);

        public static MoveResult Simulate(Board b, ulong remaining, byte[] fills, int bi, List<int> path = null)
        {
            var r = new MoveResult { Butterfly = bi, Flower = -1, BlockCell = -1 };
            path?.Clear();
            if (((remaining >> bi) & 1UL) == 0) { r.Reason = BlockReason.Butterfly; return r; }

            int w = b.Width;
            int cell = b.BCell[bi];
            int x = cell % w, y = cell / w;
            int dir = b.BDir[bi];
            int color = b.BColor[bi];
            path?.Add(cell);

            int maxSteps = b.Width * b.Height * 4 + 4;
            for (int step = 0; step < maxSteps; step++)
            {
                int nx = x + DirUtil.DX[dir], ny = y + DirUtil.DY[dir];
                if (!b.InBounds(nx, ny)) { r.Reason = BlockReason.Edge; return r; }
                int nc = ny * w + nx;
                TileKind t = b.Tiles[nc];
                if (t == TileKind.Void) { r.Reason = BlockReason.Hedge; r.BlockCell = nc; return r; }
                if (t == TileKind.Stone) { r.Reason = BlockReason.Stone; r.BlockCell = nc; return r; }
                if (t == TileKind.Vine && !VineOpen(b, fills, b.Param[nc])) { r.Reason = BlockReason.Vine; r.BlockCell = nc; return r; }

                int occ = b.ButterflyAt[nc];
                if (occ >= 0 && occ != bi && ((remaining >> occ) & 1UL) != 0)
                {
                    r.Reason = BlockReason.Butterfly; r.BlockCell = nc; return r;
                }

                int f = b.FlowerAt[nc];
                if (f >= 0)
                {
                    if (fills[f] < b.FCap[f])
                    {
                        if (b.FColor[f] == color)
                        {
                            path?.Add(nc);
                            r.Legal = true;
                            r.Flower = f;
                            r.Reason = BlockReason.None;
                            return r;
                        }
                        r.Reason = BlockReason.Flower; r.BlockCell = nc; return r;
                    }
                    r.BloomsPassed++;
                }

                path?.Add(nc);
                if (t == TileKind.Breeze) dir = b.Param[nc];
                x = nx; y = ny;
            }
            r.Reason = BlockReason.Loop;
            return r;
        }

        public static void Apply(PuzzleState s, MoveResult m)
        {
            s.Remaining &= ~(1UL << m.Butterfly);
            s.Fills[m.Flower]++;
        }

        public static int LegalMoves(Board b, ulong remaining, byte[] fills, List<MoveResult> output)
        {
            output?.Clear();
            int count = 0;
            ulong rem = remaining;
            while (rem != 0)
            {
                int bi = TrailingZeros(rem);
                rem &= rem - 1;
                var m = Simulate(b, remaining, fills, bi);
                if (m.Legal) { count++; output?.Add(m); }
            }
            return count;
        }

        public static int TrailingZeros(ulong v)
        {
            if (v == 0) return 64;
            int n = 0;
            while ((v & 1UL) == 0) { v >>= 1; n++; }
            return n;
        }
    }
}
