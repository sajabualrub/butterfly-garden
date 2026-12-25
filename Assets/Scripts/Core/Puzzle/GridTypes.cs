using System;

namespace ButterflyGarden.Core
{
    public enum Dir { Up = 0, Right = 1, Down = 2, Left = 3 }

    /// <summary>Static terrain of a garden cell. Butterflies and flowers live on Grass cells.</summary>
    public enum TileKind { Void = 0, Grass = 1, Stone = 2, Breeze = 3, Vine = 4 }

    public static class DirUtil
    {
        public static readonly int[] DX = { 0, 1, 0, -1 };
        public static readonly int[] DY = { 1, 0, -1, 0 };

        public static Dir Opposite(Dir d) => (Dir)(((int)d + 2) & 3);
        public static Dir RotateCW(Dir d) => (Dir)(((int)d + 1) & 3);
        public static char ToChar(Dir d) => "URDL"[(int)d];

        public static Dir FromChar(char c)
        {
            switch (char.ToUpperInvariant(c))
            {
                case 'U': return Dir.Up;
                case 'R': return Dir.Right;
                case 'D': return Dir.Down;
                case 'L': return Dir.Left;
                default: throw new ArgumentException("Unknown direction '" + c + "'");
            }
        }
    }

    public static class PuzzleColors
    {
        public const int Count = 6;
        public static readonly string[] Names = { "Rose", "Sunflower", "Sky", "Lavender", "Mint", "Coral" };
        public static readonly char[] Codes = { 'r', 'y', 's', 'l', 'm', 'c' };

        public static int FromCode(char c)
        {
            int i = Array.IndexOf(Codes, char.ToLowerInvariant(c));
            if (i < 0) throw new ArgumentException("Unknown color code '" + c + "'");
            return i;
        }
    }
}
