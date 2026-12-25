using System.Collections.Generic;
using UnityEngine;

namespace ButterflyGarden.Game.Art
{
    /// <summary>
    /// Sprite lookup. Uses the baked PNGs in Resources/Art (see the editor menu
    /// "Butterfly Garden/Bake Art"); paints any missing sprite at runtime so the game never
    /// shows a broken image.
    /// </summary>
    public static class ArtLibrary
    {
        public const string ResourceFolder = "Art";
        static readonly Dictionary<string, Sprite> Cache = new Dictionary<string, Sprite>();
        static Dictionary<string, SpriteSpec> _specs;
        public static int RuntimePainted { get; private set; }

        static Dictionary<string, SpriteSpec> Specs
        {
            get
            {
                if (_specs != null) return _specs;
                _specs = new Dictionary<string, SpriteSpec>();
                foreach (var s in ArtCatalog.All) _specs[s.Name] = s;
                return _specs;
            }
        }

        public static Sprite Get(string name)
        {
            if (Cache.TryGetValue(name, out var s) && s != null) return s;
            s = Resources.Load<Sprite>(ResourceFolder + "/" + name);
            if (s == null && Specs.TryGetValue(name, out var spec))
            {
                s = Paint(spec);
                RuntimePainted++;
            }
            if (s == null) Debug.LogWarning("Missing sprite: " + name);
            Cache[name] = s;
            return s;
        }

        public static Sprite Paint(SpriteSpec spec)
        {
            var p = new Painter(spec.W, spec.H);
            spec.Draw(p);
            var tex = p.ToTexture(spec.Name);
            float ppu = spec.Ppu > 0 ? spec.Ppu : spec.W;
            return Sprite.Create(tex, new Rect(0, 0, spec.W, spec.H), spec.Pivot, ppu, 0, SpriteMeshType.FullRect, spec.Border);
        }

        public static Color PuzzleColor(int c)
        {
            switch (c)
            {
                case 0: return Pal.Hex("#f2617f");
                case 1: return Pal.Hex("#f7b52c");
                case 2: return Pal.Hex("#3fa6e8");
                case 3: return Pal.Hex("#9d78e2");
                case 4: return Pal.Hex("#2fbf8c");
                default: return Pal.Hex("#ff8645");
            }
        }
    }
}
