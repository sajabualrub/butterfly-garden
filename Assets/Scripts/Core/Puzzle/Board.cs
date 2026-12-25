using System;

namespace ButterflyGarden.Core
{
    /// <summary>
    /// Fast, index-based runtime form of a level used by the rules, solver and generator.
    /// Tiles are mutable so a session can apply the Clear Stone booster; butterflies can be
    /// added incrementally by the generator.
    /// </summary>
    public sealed class Board
    {
        public const int MaxButterflies = 60;
        public const int MaxFlowers = 16;
        public const int MaxCapacity = 4;

        public readonly int Width, Height;
        public readonly TileKind[] Tiles;
        public readonly int[] Param;
        public readonly int[] FlowerAt;
        public readonly int[] ButterflyAt;

        public int ButterflyCount { get; private set; }
        public readonly int[] BCell = new int[MaxButterflies];
        public readonly int[] BDir = new int[MaxButterflies];
        public readonly int[] BColor = new int[MaxButterflies];

        public int FlowerCount { get; private set; }
        public readonly int[] FCell = new int[MaxFlowers];
        public readonly int[] FColor = new int[MaxFlowers];
        public readonly int[] FCap = new int[MaxFlowers];

        public Board(int width, int height)
        {
            Width = width;
            Height = height;
            int n = width * height;
            Tiles = new TileKind[n];
            Param = new int[n];
            FlowerAt = new int[n];
            ButterflyAt = new int[n];
            for (int i = 0; i < n; i++) { FlowerAt[i] = -1; ButterflyAt[i] = -1; }
        }

        public Board(LevelDefinition def) : this(def.width, def.height)
        {
            for (int i = 0; i < Tiles.Length; i++)
            {
                Tiles[i] = (TileKind)def.tiles[i];
                Param[i] = def.tileParam[i];
            }
            foreach (var f in def.flowers) AddFlower(def.Idx(f.x, f.y), f.color, f.capacity);
            foreach (var b in def.butterflies) AddButterfly(def.Idx(b.x, b.y), b.dir, b.color);
        }

        public Board Clone()
        {
            var c = new Board(Width, Height);
            Array.Copy(Tiles, c.Tiles, Tiles.Length);
            Array.Copy(Param, c.Param, Param.Length);
            for (int i = 0; i < FlowerCount; i++) c.AddFlower(FCell[i], FColor[i], FCap[i]);
            for (int i = 0; i < ButterflyCount; i++) c.AddButterfly(BCell[i], BDir[i], BColor[i]);
            return c;
        }

        public int Idx(int x, int y) => y * Width + x;
        public int X(int cell) => cell % Width;
        public int Y(int cell) => cell / Width;
        public bool InBounds(int x, int y) => x >= 0 && y >= 0 && x < Width && y < Height;

        public int AddFlower(int cell, int color, int capacity)
        {
            if (FlowerCount >= MaxFlowers) throw new InvalidOperationException("Too many flowers");
            int i = FlowerCount++;
            FCell[i] = cell; FColor[i] = color; FCap[i] = capacity;
            FlowerAt[cell] = i;
            return i;
        }

        public int AddButterfly(int cell, int dir, int color)
        {
            if (ButterflyCount >= MaxButterflies) throw new InvalidOperationException("Too many butterflies");
            int i = ButterflyCount++;
            BCell[i] = cell; BDir[i] = dir; BColor[i] = color;
            ButterflyAt[cell] = i;
            return i;
        }

        /// <summary>Moves an existing butterfly (generator use only).</summary>
        public void RelocateButterfly(int index, int cell, int dir)
        {
            if (ButterflyAt[BCell[index]] == index) ButterflyAt[BCell[index]] = -1;
            BCell[index] = cell; BDir[index] = dir;
            ButterflyAt[cell] = index;
        }

        public void RemoveLastButterfly()
        {
            int i = --ButterflyCount;
            if (ButterflyAt[BCell[i]] == i) ButterflyAt[BCell[i]] = -1;
        }

        /// <summary>True when a cell can hold a butterfly or flower.</summary>
        public bool IsFreeGrass(int cell) => Tiles[cell] == TileKind.Grass && FlowerAt[cell] < 0 && ButterflyAt[cell] < 0;

        public ulong AllButterfliesMask => ButterflyCount >= 64 ? ulong.MaxValue : ((1UL << ButterflyCount) - 1UL);
    }
}
