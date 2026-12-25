using System;
using System.Collections.Generic;

namespace ButterflyGarden.Core
{
    [Serializable]
    public class ButterflySpec
    {
        public int x, y, dir, color;
        public ButterflySpec() { }
        public ButterflySpec(int x, int y, Dir dir, int color) { this.x = x; this.y = y; this.dir = (int)dir; this.color = color; }
    }

    [Serializable]
    public class FlowerSpec
    {
        public int x, y, color, capacity;
        public FlowerSpec() { }
        public FlowerSpec(int x, int y, int color, int capacity) { this.x = x; this.y = y; this.color = color; this.capacity = capacity; }
    }

    [Serializable]
    public class LevelMetrics
    {
        public bool verified;
        public int butterflies, flowers, colors, stones, breezes, vines;
        public int initialLegalMoves, dependencyEdges, maxChainDepth, solverNodes, bloomPassMoves;
        public float avgLegalMoves, randomFailRate, difficulty;
    }

    /// <summary>
    /// Serializable description of one puzzle. Coordinates: x grows right, y grows up, (0,0) bottom-left.
    /// </summary>
    [Serializable]
    public class LevelDefinition
    {
        public int index;
        public long seed;
        public int generatorVersion;
        public string name = "";
        public string tip = "";
        public string newMechanic = "";
        public bool isIntro, isChallenge, isRecovery, isMilestone, isDaily, isFallback;
        public int templateId;

        public int width, height;
        public int[] tiles;      // TileKind per cell, index = y * width + x
        public int[] tileParam;  // Breeze: Dir. Vine: color.

        public List<ButterflySpec> butterflies = new List<ButterflySpec>();
        public List<FlowerSpec> flowers = new List<FlowerSpec>();

        /// <summary>A verified solution: butterfly indices in move order.</summary>
        public int[] solution = new int[0];
        public LevelMetrics metrics = new LevelMetrics();

        public LevelDefinition() { }

        public LevelDefinition(int width, int height)
        {
            this.width = width;
            this.height = height;
            tiles = new int[width * height];
            tileParam = new int[width * height];
            for (int i = 0; i < tiles.Length; i++) tiles[i] = (int)TileKind.Grass;
        }

        public int Idx(int x, int y) => y * width + x;
        public bool InBounds(int x, int y) => x >= 0 && y >= 0 && x < width && y < height;
        public TileKind GetTile(int x, int y) => (TileKind)tiles[Idx(x, y)];

        public void SetTile(int x, int y, TileKind kind, int param = 0)
        {
            tiles[Idx(x, y)] = (int)kind;
            tileParam[Idx(x, y)] = param;
        }

        public LevelDefinition Clone()
        {
            var c = (LevelDefinition)MemberwiseClone();
            c.tiles = (int[])tiles.Clone();
            c.tileParam = (int[])tileParam.Clone();
            c.solution = solution == null ? new int[0] : (int[])solution.Clone();
            c.butterflies = new List<ButterflySpec>();
            foreach (var b in butterflies) c.butterflies.Add(new ButterflySpec { x = b.x, y = b.y, dir = b.dir, color = b.color });
            c.flowers = new List<FlowerSpec>();
            foreach (var f in flowers) c.flowers.Add(new FlowerSpec { x = f.x, y = f.y, color = f.color, capacity = f.capacity });
            c.metrics = metrics == null ? new LevelMetrics() : (LevelMetrics)metrics.MemberwiseCloneSafe();
            return c;
        }

        public int CountTiles(TileKind kind)
        {
            int n = 0;
            for (int i = 0; i < tiles.Length; i++) if (tiles[i] == (int)kind) n++;
            return n;
        }

        /// <summary>Canonical text form, used to compare levels for reproducibility.</summary>
        public string Fingerprint()
        {
            var sb = new System.Text.StringBuilder();
            sb.Append(width).Append('x').Append(height).Append('|');
            for (int i = 0; i < tiles.Length; i++) sb.Append(tiles[i]).Append(tileParam[i]);
            sb.Append('|');
            foreach (var b in butterflies) sb.Append(b.x).Append(',').Append(b.y).Append(',').Append(b.dir).Append(',').Append(b.color).Append(';');
            sb.Append('|');
            foreach (var f in flowers) sb.Append(f.x).Append(',').Append(f.y).Append(',').Append(f.color).Append(',').Append(f.capacity).Append(';');
            return sb.ToString();
        }
    }

    internal static class MetricsCloneExt
    {
        public static LevelMetrics MemberwiseCloneSafe(this LevelMetrics m)
        {
            return new LevelMetrics
            {
                verified = m.verified, butterflies = m.butterflies, flowers = m.flowers, colors = m.colors,
                stones = m.stones, breezes = m.breezes, vines = m.vines, initialLegalMoves = m.initialLegalMoves,
                dependencyEdges = m.dependencyEdges, maxChainDepth = m.maxChainDepth, solverNodes = m.solverNodes,
                bloomPassMoves = m.bloomPassMoves, avgLegalMoves = m.avgLegalMoves, randomFailRate = m.randomFailRate,
                difficulty = m.difficulty
            };
        }
    }
}
