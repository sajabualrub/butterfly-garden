using System;
using System.Collections.Generic;

namespace ButterflyGarden.Core
{
    /// <summary>
    /// Single entry point for level content. Levels 1-10 are hand-designed; from 11 on, each level
    /// is generated from seeds derived from its index, so level N is identical on every run and device
    /// running the same generator version. There is no final level.
    /// </summary>
    public sealed class LevelProvider
    {
        public const int GeneratorVersion = 1;
        const ulong Salt = 0x42F7A3C19D5E8B61UL;
        const ulong DailySalt = 0x7D1E5A93C2B4F608UL;

        readonly Dictionary<int, LevelDefinition> _cache = new Dictionary<int, LevelDefinition>();
        readonly object _lock = new object();

        public static ulong SeedFor(int index, int attempt) => Rng.Hash(Salt, (ulong)index, (ulong)attempt, GeneratorVersion);

        public LevelDefinition GetLevel(int index)
        {
            if (index < 1) throw new ArgumentOutOfRangeException(nameof(index));
            lock (_lock)
            {
                if (_cache.TryGetValue(index, out var c)) return c.Clone();
            }
            var def = index <= IntroLevels.Count ? IntroLevels.Get(index) : GenerateBest(index);
            lock (_lock) { _cache[index] = def; }
            return def.Clone();
        }

        public bool IsCached(int index) { lock (_lock) return _cache.ContainsKey(index); }

        /// <summary>Rebuilds a generated level from its saved seed (used when restoring a session).</summary>
        public LevelDefinition Restore(int index, long seed)
        {
            if (index <= IntroLevels.Count) return IntroLevels.Get(index);
            if (seed == index) return GetLevel(index); // fallback levels use their index as seed
            var spec = Progression.SpecFor(index);
            var def = LevelGenerator.Generate(spec, (ulong)seed);
            if (def == null) return GetLevel(index);
            Decorate(def, spec);
            return def;
        }

        LevelDefinition GenerateBest(int index)
        {
            var spec = Progression.SpecFor(index);
            LevelDefinition best = null;
            float bestErr = float.MaxValue;
            int found = 0;
            for (int a = 0; a < spec.candidates * 3 && found < spec.candidates; a++)
            {
                var def = LevelGenerator.Generate(spec, SeedFor(index, a));
                if (def == null || !def.metrics.verified) continue;
                found++;
                // Overshooting the target is penalised more than undershooting: no sudden spikes.
                float delta = def.metrics.difficulty - spec.targetDifficulty;
                float err = delta > 0 ? delta * 1.8f : -delta;
                if (def.metrics.difficulty > spec.maxDifficulty) err += 5f;
                if (err < bestErr) { best = def; bestErr = err; }
            }
            if (best == null) best = FallbackLibrary.Get(index);
            Decorate(best, spec);
            return best;
        }

        static void Decorate(LevelDefinition def, LevelSpec spec)
        {
            def.index = spec.index;
            def.isChallenge = spec.isChallenge;
            def.isRecovery = spec.isRecovery;
            def.isMilestone = spec.isMilestone;
            def.newMechanic = spec.newMechanic;
            def.tip = spec.tip;
            def.name = LevelNames.For((ulong)def.seed, spec.isChallenge);
        }

        public static int DateKey(DateTime date) => date.Year * 10000 + date.Month * 100 + date.Day;

        /// <summary>The daily challenge for a calendar date. Same date → same puzzle.</summary>
        public LevelDefinition GetDaily(int yyyymmdd, int playerLevel)
        {
            // Bucket the player's level so the daily puzzle for a date stays fixed through a session.
            int bucket = Math.Max(30, (playerLevel / 25) * 25);
            var spec = Progression.DailySpec(yyyymmdd, bucket);
            LevelDefinition def = null;
            for (int a = 0; a < 20 && def == null; a++)
                def = LevelGenerator.Generate(spec, Rng.Hash(DailySalt, (ulong)yyyymmdd, (ulong)bucket, (ulong)a, GeneratorVersion));
            if (def == null) def = FallbackLibrary.Get(yyyymmdd);
            def.index = -yyyymmdd;
            def.isDaily = true;
            def.tip = spec.tip;
            def.name = "Daily Garden";
            return def;
        }
    }

    /// <summary>Verified backup puzzles: intro gardens mirrored and recolored. Used only if generation fails.</summary>
    public static class FallbackLibrary
    {
        public static LevelDefinition Get(int index)
        {
            int baseLevel = 5 + Math.Abs(index) % 6;
            var def = IntroLevels.Get(baseLevel);
            int t = Math.Abs(index) / 6;
            if ((t & 1) != 0) def = LevelTransforms.MirrorX(def);
            if ((t & 2) != 0) def = LevelTransforms.MirrorY(def);
            var perm = new List<int> { 0, 1, 2, 3, 4, 5 };
            new Rng((ulong)index).Shuffle(perm);
            def = LevelTransforms.PermuteColors(def, perm.ToArray());
            def.isIntro = false;
            def.isFallback = true;
            def.seed = index;
            def.solution = new int[0];
            def.metrics = LevelAnalyzer.Analyze(def);
            return def;
        }
    }

    public static class LevelTransforms
    {
        static Dir MirrorDirX(Dir d) => d == Dir.Left ? Dir.Right : d == Dir.Right ? Dir.Left : d;
        static Dir MirrorDirY(Dir d) => d == Dir.Up ? Dir.Down : d == Dir.Down ? Dir.Up : d;

        public static LevelDefinition MirrorX(LevelDefinition src) => Map(src, (x, y) => (src.width - 1 - x, y), MirrorDirX);
        public static LevelDefinition MirrorY(LevelDefinition src) => Map(src, (x, y) => (x, src.height - 1 - y), MirrorDirY);

        static LevelDefinition Map(LevelDefinition src, Func<int, int, (int, int)> pos, Func<Dir, Dir> dir)
        {
            var d = src.Clone();
            for (int y = 0; y < src.height; y++)
                for (int x = 0; x < src.width; x++)
                {
                    var (nx, ny) = pos(x, y);
                    int si = src.Idx(x, y), di = d.Idx(nx, ny);
                    d.tiles[di] = src.tiles[si];
                    d.tileParam[di] = src.tiles[si] == (int)TileKind.Breeze ? (int)dir((Dir)src.tileParam[si]) : src.tileParam[si];
                }
            for (int i = 0; i < src.butterflies.Count; i++)
            {
                var b = src.butterflies[i];
                var (nx, ny) = pos(b.x, b.y);
                d.butterflies[i] = new ButterflySpec(nx, ny, dir((Dir)b.dir), b.color);
            }
            for (int i = 0; i < src.flowers.Count; i++)
            {
                var f = src.flowers[i];
                var (nx, ny) = pos(f.x, f.y);
                d.flowers[i] = new FlowerSpec(nx, ny, f.color, f.capacity);
            }
            return d;
        }

        public static LevelDefinition PermuteColors(LevelDefinition src, int[] perm)
        {
            var d = src.Clone();
            foreach (var b in d.butterflies) b.color = perm[b.color];
            foreach (var f in d.flowers) f.color = perm[f.color];
            for (int i = 0; i < d.tiles.Length; i++)
                if (d.tiles[i] == (int)TileKind.Vine) d.tileParam[i] = perm[d.tileParam[i]];
            return d;
        }
    }

    public static class LevelNames
    {
        static readonly string[] A = { "Dewdrop", "Clover", "Honeyed", "Willow", "Sunlit", "Mossy", "Lilac", "Amber", "Whispering", "Bramble", "Velvet", "Misty", "Golden", "Hidden", "Silver", "Meadow", "Bluebell", "Fern", "Petal", "Twilight" };
        static readonly string[] B = { "Meadow", "Glade", "Hollow", "Terrace", "Arbor", "Orchard", "Thicket", "Grove", "Lawn", "Bower", "Patch", "Nook", "Dell", "Brook", "Garden", "Path", "Court", "Rise", "Bank", "Corner" };

        public static string For(ulong seed, bool challenge)
        {
            var r = new Rng(seed ^ 0x51ED270B27C4D5A3UL);
            string n = A[r.Range(0, A.Length)] + " " + B[r.Range(0, B.Length)];
            return challenge ? n + " Challenge" : n;
        }
    }
}
