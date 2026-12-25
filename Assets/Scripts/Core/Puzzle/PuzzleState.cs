using System;

namespace ButterflyGarden.Core
{
    /// <summary>Dynamic part of a puzzle: which butterflies are still waiting and how full each flower is.</summary>
    public sealed class PuzzleState
    {
        public ulong Remaining;
        public byte[] Fills;

        public PuzzleState(ulong remaining, byte[] fills) { Remaining = remaining; Fills = fills; }

        public static PuzzleState Initial(Board b) => new PuzzleState(b.AllButterfliesMask, new byte[b.FlowerCount]);

        public PuzzleState Clone() => new PuzzleState(Remaining, (byte[])Fills.Clone());

        public bool IsSolved => Remaining == 0;
        public bool IsWaiting(int butterfly) => ((Remaining >> butterfly) & 1UL) != 0;
        public int RemainingCount => PopCount(Remaining);

        public StateKey Key => new StateKey(Remaining, PackFills(Fills));

        public static ulong PackFills(byte[] fills)
        {
            ulong v = 0;
            for (int i = 0; i < fills.Length; i++) v |= (ulong)(fills[i] & 0xF) << (i * 4);
            return v;
        }

        public static int PopCount(ulong v)
        {
            int c = 0;
            while (v != 0) { v &= v - 1; c++; }
            return c;
        }

        public bool SameAs(PuzzleState o)
        {
            if (o == null || o.Remaining != Remaining || o.Fills.Length != Fills.Length) return false;
            for (int i = 0; i < Fills.Length; i++) if (Fills[i] != o.Fills[i]) return false;
            return true;
        }
    }

    public readonly struct StateKey : IEquatable<StateKey>
    {
        public readonly ulong A, B;
        public StateKey(ulong a, ulong b) { A = a; B = b; }
        public bool Equals(StateKey o) => A == o.A && B == o.B;
        public override bool Equals(object obj) => obj is StateKey k && Equals(k);
        public override int GetHashCode()
        {
            ulong h = A * 0x9E3779B97F4A7C15UL ^ (B + 0x632BE59BD9B4E019UL) * 0xC2B2AE3D27D4EB4FUL;
            return (int)(h ^ (h >> 32));
        }
    }
}
