using System.Collections.Generic;

namespace ButterflyGarden.Core
{
    /// <summary>
    /// Deterministic SplitMix64 generator. System.Random is avoided so seeds reproduce identically
    /// across Mono, IL2CPP and editor test runs.
    /// </summary>
    public sealed class Rng
    {
        ulong _state;

        public Rng(ulong seed) { _state = seed ^ 0x6A09E667F3BCC909UL; }

        public ulong NextU64()
        {
            ulong z = (_state += 0x9E3779B97F4A7C15UL);
            z = (z ^ (z >> 30)) * 0xBF58476D1CE4E5B9UL;
            z = (z ^ (z >> 27)) * 0x94D049BB133111EBUL;
            return z ^ (z >> 31);
        }

        /// <summary>Integer in [min, maxExclusive). Returns min when the range is empty.</summary>
        public int Range(int min, int maxExclusive)
        {
            if (maxExclusive <= min) return min;
            return min + (int)(NextU64() % (ulong)(maxExclusive - min));
        }

        public float NextFloat() => (NextU64() >> 40) / 16777216f;
        public bool Chance(float p) => NextFloat() < p;

        public void Shuffle<T>(IList<T> list)
        {
            for (int i = list.Count - 1; i > 0; i--)
            {
                int j = Range(0, i + 1);
                T t = list[i]; list[i] = list[j]; list[j] = t;
            }
        }

        public T Pick<T>(IList<T> list) => list[Range(0, list.Count)];

        public static ulong Hash(params ulong[] parts)
        {
            ulong h = 0xCBF29CE484222325UL;
            foreach (var p in parts)
            {
                h ^= p + 0x9E3779B97F4A7C15UL + (h << 6) + (h >> 2);
                h *= 0x100000001B3UL;
                h ^= h >> 29;
            }
            return h;
        }
    }
}
