using System;
using System.Collections.Generic;

namespace ButterflyGarden.Core
{
    /// <summary>
    /// Builds puzzles by working backwards from the solved garden.
    ///
    /// Start with every flower full and no butterflies. Repeatedly take one butterfly out of a
    /// flower and place it somewhere on the board from which, given the board as it is at that
    /// moment of the forward game, its flight ends in exactly that flower. Butterflies placed
    /// later in this backward process move earlier in the forward game, so they may sit on the
    /// flight paths of butterflies placed before them. That is how ordering dependencies appear.
    /// Flowers that are full in the forward game are flown over, so the order also decides
    /// where a flight ends, and that is where real dead ends appear.
    ///
    /// The placement order, reversed, is a valid solution. The level is then checked again by
    /// the independent solver in <see cref="LevelAnalyzer"/> before it can be used.
    /// </summary>
    public static class LevelGenerator
    {
        const int BuildAttempts = 14;

        public static LevelDefinition Generate(LevelSpec spec, ulong seed)
        {
            var rng = new Rng(seed);
            for (int attempt = 0; attempt < BuildAttempts; attempt++)
            {
                var def = TryBuild(spec, rng);
                if (def == null) continue;
                def.seed = (long)seed;
                def.generatorVersion = LevelProvider.GeneratorVersion;
                def.metrics = LevelAnalyzer.Analyze(def);
                if (def.metrics.verified) return def;
            }
            return null;
        }

        struct Candidate { public int Cell, Dir; public float Weight; }

        static LevelDefinition TryBuild(LevelSpec spec, Rng rng)
        {
            int w = spec.width, h = spec.height;
            int template = spec.templates[rng.Range(0, spec.templates.Length)];
            bool[] grass = LayoutTemplates.Build(template, w, h, rng);
            var board = new Board(w, h);
            var free = new List<int>();
            for (int i = 0; i < grass.Length; i++)
            {
                board.Tiles[i] = grass[i] ? TileKind.Grass : TileKind.Void;
                if (grass[i]) free.Add(i);
            }

            // Keep the garden readable: at most ~40% of the lawn holds butterflies.
            int n = Math.Min(spec.butterflies, Math.Max(3, (int)(free.Count * 0.4f)));

            // Colors and butterfly counts per color.
            var palette = new List<int> { 0, 1, 2, 3, 4, 5 };
            rng.Shuffle(palette);
            int colorCount = Math.Max(1, Math.Min(spec.colors, n));
            var counts = new int[colorCount];
            for (int c = 0; c < colorCount; c++) counts[c] = 1;
            for (int i = colorCount; i < n; i++) counts[rng.Range(0, colorCount)]++;

            // Split each color's butterflies into flowers.
            var flowerColors = new List<int>();
            var flowerCaps = new List<int>();
            SplitFlowers(spec, rng, palette, counts, flowerColors, flowerCaps, true);
            if (flowerColors.Count > Board.MaxFlowers) SplitFlowers(spec, rng, palette, counts, flowerColors, flowerCaps, false);
            if (flowerColors.Count > Board.MaxFlowers) return null;

            int obstacleCells = spec.stones + spec.breezes + spec.vines;
            if (free.Count < n + flowerColors.Count + obstacleCells + 3) return null;

            rng.Shuffle(free);
            int cursor = 0;
            return Populate(spec, rng, board, free, cursor, palette, colorCount, flowerColors, flowerCaps, n, template);
        }

        static void SplitFlowers(LevelSpec spec, Rng rng, List<int> palette, int[] counts, List<int> flowerColors, List<int> flowerCaps, bool allowSplit)
        {
            flowerColors.Clear();
            flowerCaps.Clear();
            for (int c = 0; c < counts.Length; c++)
            {
                int rem = counts[c];
                bool split = allowSplit && rng.Chance(spec.multiFlowerChance);
                while (rem > 0)
                {
                    int maxc = Math.Min(Math.Min(spec.maxCapacity, Board.MaxCapacity), rem);
                    int cap = split ? rng.Range(1, maxc + 1) : maxc;
                    flowerColors.Add(palette[c]);
                    flowerCaps.Add(cap);
                    rem -= cap;
                }
            }
        }

        static LevelDefinition Populate(LevelSpec spec, Rng rng, Board board, List<int> free, int cursor, List<int> palette,
            int colorCount, List<int> flowerColors, List<int> flowerCaps, int n, int template)
        {
            // Flowers prefer cells beside hedges or the garden edge, where flowers naturally grow.
            var flowerSlots = new List<int>(free);
            flowerSlots.Sort((a, b) => EdgeScore(board, b).CompareTo(EdgeScore(board, a)));
            var used = new HashSet<int>();
            for (int f = 0; f < flowerColors.Count; f++)
            {
                int pick = -1;
                for (int tries = 0; tries < 20 && pick < 0; tries++)
                {
                    // Mostly edge cells, sometimes interior.
                    int range = rng.Chance(0.75f) ? Math.Max(1, flowerSlots.Count / 2) : flowerSlots.Count;
                    int c = flowerSlots[rng.Range(0, range)];
                    if (!used.Contains(c)) pick = c;
                }
                if (pick < 0) return null;
                used.Add(pick);
                board.AddFlower(pick, flowerColors[f], flowerCaps[f]);
            }

            // Obstacles.
            void PlaceTile(TileKind kind, int count, Func<int> param)
            {
                for (int i = 0; i < count; i++)
                {
                    while (cursor < free.Count && (used.Contains(free[cursor]) || board.Tiles[free[cursor]] != TileKind.Grass)) cursor++;
                    if (cursor >= free.Count) return;
                    int c = free[cursor++];
                    used.Add(c);
                    board.Tiles[c] = kind;
                    board.Param[c] = param();
                }
            }
            PlaceTile(TileKind.Stone, spec.stones, () => 0);
            PlaceTile(TileKind.Breeze, spec.breezes, () => rng.Range(0, 4));
            PlaceTile(TileKind.Vine, spec.vines, () => palette[rng.Range(0, colorCount)]);

            // Backward placement.
            var fills = new byte[board.FlowerCount];
            for (int f = 0; f < board.FlowerCount; f++) fills[f] = (byte)board.FCap[f];
            var paths = new List<HashSet<int>>();
            var path = new List<int>();
            var candidates = new List<Candidate>();
            var flowerOrder = new List<int>();

            for (int k = 0; k < n; k++)
            {
                flowerOrder.Clear();
                for (int f = 0; f < board.FlowerCount; f++) if (fills[f] > 0) flowerOrder.Add(f);
                rng.Shuffle(flowerOrder);

                bool placed = false;
                for (int fi = 0; fi < flowerOrder.Count && fi < 4 && !placed; fi++)
                {
                    int f = flowerOrder[fi];
                    fills[f]--;
                    int color = board.FColor[f];
                    int bi = board.AddButterfly(FirstFreeCell(board, free), 0, color);
                    ulong remaining = board.AllButterfliesMask;

                    candidates.Clear();
                    foreach (int cell in free)
                    {
                        if (board.Tiles[cell] != TileKind.Grass || board.FlowerAt[cell] >= 0) continue;
                        int occ = board.ButterflyAt[cell];
                        if (occ >= 0 && occ != bi) continue;
                        for (int d = 0; d < 4; d++)
                        {
                            board.RelocateButterfly(bi, cell, d);
                            var m = Rules.Simulate(board, remaining, fills, bi, path);
                            if (!m.Legal || m.Flower != f) continue;
                            candidates.Add(new Candidate { Cell = cell, Dir = d, Weight = Score(spec, board, paths, path, cell, m) });
                        }
                    }

                    if (candidates.Count == 0)
                    {
                        board.RemoveLastButterfly();
                        fills[f]++;
                        continue;
                    }

                    var chosen = WeightedPick(candidates, rng);
                    board.RelocateButterfly(bi, chosen.Cell, chosen.Dir);
                    Rules.Simulate(board, remaining, fills, bi, path);
                    paths.Add(new HashSet<int>(path));
                    placed = true;
                }
                if (!placed) return null;
            }

            // Remove breezes and vines that no solution flight uses; they would only add noise.
            var usedCells = new HashSet<int>();
            foreach (var p in paths) usedCells.UnionWith(p);
            for (int c = 0; c < board.Tiles.Length; c++)
            {
                if ((board.Tiles[c] == TileKind.Breeze || board.Tiles[c] == TileKind.Vine) && !usedCells.Contains(c))
                {
                    board.Tiles[c] = TileKind.Grass;
                    board.Param[c] = 0;
                }
            }

            return ToDefinition(board, template, rng);
        }

        static int FirstFreeCell(Board b, List<int> free)
        {
            foreach (int c in free) if (b.IsFreeGrass(c)) return c;
            return free[0];
        }

        static int EdgeScore(Board b, int cell)
        {
            int x = b.X(cell), y = b.Y(cell), s = 0;
            for (int d = 0; d < 4; d++)
            {
                int nx = x + DirUtil.DX[d], ny = y + DirUtil.DY[d];
                if (!b.InBounds(nx, ny) || b.Tiles[b.Idx(nx, ny)] == TileKind.Void) s++;
            }
            return s;
        }

        static float Score(LevelSpec spec, Board b, List<HashSet<int>> paths, List<int> path, int cell, MoveResult m)
        {
            int len = path.Count - 1;
            float s = 1f + Math.Min(len, 6) * 0.25f;
            int deps = 0;
            foreach (var p in paths) if (p.Contains(cell)) deps++;
            s += deps * spec.dependencyBias * 2.5f;
            if (m.BloomsPassed > 0) s += spec.bloomBias * 2.5f;
            for (int i = 1; i < path.Count; i++)
            {
                var t = b.Tiles[path[i]];
                if (t == TileKind.Breeze) { s += spec.breezeBias * 2f; break; }
            }
            for (int i = 1; i < path.Count; i++)
                if (b.Tiles[path[i]] == TileKind.Vine) { s += 2f; break; }
            if (len <= 1) s *= 0.4f;
            return s * s;
        }

        static Candidate WeightedPick(List<Candidate> list, Rng rng)
        {
            float total = 0;
            foreach (var c in list) total += c.Weight;
            float r = rng.NextFloat() * total;
            foreach (var c in list)
            {
                r -= c.Weight;
                if (r <= 0) return c;
            }
            return list[list.Count - 1];
        }

        static LevelDefinition ToDefinition(Board b, int template, Rng rng)
        {
            var def = new LevelDefinition(b.Width, b.Height) { templateId = template };
            for (int i = 0; i < b.Tiles.Length; i++)
            {
                def.tiles[i] = (int)b.Tiles[i];
                def.tileParam[i] = b.Param[i];
            }
            for (int f = 0; f < b.FlowerCount; f++)
                def.flowers.Add(new FlowerSpec(b.X(b.FCell[f]), b.Y(b.FCell[f]), b.FColor[f], b.FCap[f]));

            // Shuffle butterfly indices so the stored order reveals nothing; remap the solution.
            int n = b.ButterflyCount;
            var order = new List<int>();
            for (int i = 0; i < n; i++) order.Add(i);
            rng.Shuffle(order);
            var newIndexOf = new int[n];
            for (int newI = 0; newI < n; newI++)
            {
                int old = order[newI];
                newIndexOf[old] = newI;
                def.butterflies.Add(new ButterflySpec(b.X(b.BCell[old]), b.Y(b.BCell[old]), (Dir)b.BDir[old], b.BColor[old]));
            }
            // Placement order 0..n-1 is backward time; the forward solution is the reverse.
            def.solution = new int[n];
            for (int k = 0; k < n; k++) def.solution[k] = newIndexOf[n - 1 - k];
            return def;
        }
    }
}
