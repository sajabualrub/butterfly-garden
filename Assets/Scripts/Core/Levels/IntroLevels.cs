using System.Collections.Generic;

namespace ButterflyGarden.Core
{
    /// <summary>Hand-designed tutorial levels. Each teaches one idea; all are solver-verified by tests.</summary>
    public static class IntroLevels
    {
        public const int Count = 10;

        static readonly string[] Open5x6 = { ".....", ".....", ".....", ".....", ".....", "....." };
        static readonly string[] Open5x7 = { ".....", ".....", ".....", ".....", ".....", ".....", "....." };

        struct Entry
        {
            public string Name, Tip, Mechanic;
            public string[] Map, Entities;
        }

        static readonly Entry[] Entries =
        {
            new Entry { Name = "First Flight", Mechanic = "tap",
                Tip = "Tap a butterfly to send it flying to the flower of its color.",
                Map = Open5x6, Entities = new[] { "B 2 1 U r", "F 2 4 r 1", "B 4 0 U s", "F 4 5 s 1" } },
            new Entry { Name = "Every Which Way", Mechanic = "direction",
                Tip = "Butterflies always fly the way they are facing.",
                Map = Open5x6, Entities = new[] { "B 0 2 R r", "F 4 2 r 1", "B 3 4 L s", "F 0 4 s 1", "B 2 5 D y", "F 2 0 y 1" } },
            new Entry { Name = "Make Way", Mechanic = "order",
                Tip = "A waiting butterfly blocks the way. Clear the path first.",
                Map = Open5x6, Entities = new[] { "B 2 0 U r", "F 2 5 r 1", "B 2 2 R s", "F 4 2 s 1", "B 0 4 D y", "F 0 0 y 1" } },
            new Entry { Name = "Stepping Stones", Mechanic = "stone",
                Tip = "Stones and hedges stop a flight. Plan around them.",
                Map = new[] { ".....", ".....", "..o..", "..o..", ".....", "....." },
                Entities = new[] { "B 0 1 R r", "F 4 1 r 1", "B 4 4 L s", "F 0 4 s 1", "B 3 2 U y", "F 3 5 y 1", "B 1 5 D l", "F 1 0 l 1" } },
            new Entry { Name = "Chain Reaction", Mechanic = "chain",
                Tip = "Untangle the chain one butterfly at a time.",
                Map = Open5x6, Entities = new[] { "B 2 0 U r", "F 2 5 r 1", "B 2 3 L s", "F 0 3 s 1", "B 1 3 D y", "F 1 0 y 1", "B 4 5 D l", "F 4 0 l 1" } },
            new Entry { Name = "Twin Bloom", Mechanic = "capacity",
                Tip = "Some flowers have room for more than one butterfly.",
                Map = Open5x6, Entities = new[] { "F 2 5 r 2", "B 2 1 U r", "B 0 5 R r", "F 4 3 s 2", "B 4 1 U s", "B 2 3 R s" } },
            new Entry { Name = "Open Petals", Mechanic = "bloom",
                Tip = "A full flower blooms open, and butterflies fly right over it. Order matters!",
                Map = Open5x7, Entities = new[] { "F 0 5 r 1", "F 0 6 r 1", "B 0 1 U r", "B 2 5 L r", "B 4 1 U s", "F 4 6 s 1", "B 3 3 L y", "F 0 3 y 1" } },
            new Entry { Name = "Garden Breeze", Mechanic = "breeze",
                Tip = "A breeze turns every butterfly that flies through it.",
                Map = new[] { ".....", ".....", ".....", ".....", "..^..", ".....", "....." },
                Entities = new[] { "B 0 2 R r", "F 2 5 r 1", "B 2 0 U s", "F 2 6 s 1", "B 4 4 L y", "F 0 4 y 1" } },
            new Entry { Name = "Blooming Paths", Mechanic = "mix",
                Tip = "Combine everything you have learned.",
                Map = new[] { ".....", ".....", ".....", ".o.o.", ".....", ".....", "....." },
                Entities = new[] { "F 2 6 r 2", "B 2 0 U r", "B 0 6 R r", "B 2 2 R s", "F 4 2 s 1", "B 4 5 D y", "F 4 0 y 1", "B 0 0 U l", "F 0 5 l 1" } },
            new Entry { Name = "Milestone Meadow", Mechanic = "mix",
                Tip = "Milestone meadow! Take your time and watch the breeze.",
                Map = new[] { "......", "......", "......", "...<..", "......", "......", "......" },
                Entities = new[] { "F 1 3 r 1", "F 0 3 r 1", "B 3 0 U r", "B 5 3 L r", "B 1 6 D s", "F 1 0 s 1", "F 5 6 y 2", "B 5 0 U y", "B 3 6 R y" } },
        };

        static readonly Dictionary<int, LevelDefinition> Cache = new Dictionary<int, LevelDefinition>();

        /// <summary>Returns a fresh copy of intro level <paramref name="index"/> (1-based).</summary>
        public static LevelDefinition Get(int index)
        {
            LevelDefinition cached;
            lock (Cache)
            {
                if (!Cache.TryGetValue(index, out cached))
                {
                    var e = Entries[index - 1];
                    cached = LevelText.Parse(e.Map, e.Entities);
                    cached.index = index;
                    cached.name = e.Name;
                    cached.tip = e.Tip;
                    cached.newMechanic = e.Mechanic;
                    cached.isIntro = true;
                    cached.isMilestone = index % 10 == 0;
                    cached.seed = index;
                    cached.metrics = LevelAnalyzer.Analyze(cached);
                    Cache[index] = cached;
                }
            }
            return cached.Clone();
        }
    }
}
