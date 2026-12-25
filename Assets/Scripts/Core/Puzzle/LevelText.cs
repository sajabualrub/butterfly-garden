using System;

namespace ButterflyGarden.Core
{
    /// <summary>
    /// Compact text format for hand-authored levels.
    /// Map rows are written top to bottom: '.' grass, '#' hedge, 'o' stone, '^' '>' 'v' '&lt;' breeze.
    /// Entities: "B x y DIR color", "F x y color capacity", "V x y color" (vine), with color codes r y s l m c.
    /// </summary>
    public static class LevelText
    {
        public static LevelDefinition Parse(string[] rows, string[] entities)
        {
            int h = rows.Length;
            int w = rows[0].Length;
            var def = new LevelDefinition(w, h);
            for (int r = 0; r < h; r++)
            {
                if (rows[r].Length != w) throw new FormatException("Ragged map row " + r);
                int y = h - 1 - r;
                for (int x = 0; x < w; x++)
                {
                    char c = rows[r][x];
                    switch (c)
                    {
                        case '.': def.SetTile(x, y, TileKind.Grass); break;
                        case '#': def.SetTile(x, y, TileKind.Void); break;
                        case 'o': def.SetTile(x, y, TileKind.Stone); break;
                        case '^': def.SetTile(x, y, TileKind.Breeze, (int)Dir.Up); break;
                        case '>': def.SetTile(x, y, TileKind.Breeze, (int)Dir.Right); break;
                        case 'v': def.SetTile(x, y, TileKind.Breeze, (int)Dir.Down); break;
                        case '<': def.SetTile(x, y, TileKind.Breeze, (int)Dir.Left); break;
                        default: throw new FormatException("Unknown map char '" + c + "'");
                    }
                }
            }
            foreach (var e in entities)
            {
                var p = e.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
                int x = int.Parse(p[1]), y = int.Parse(p[2]);
                switch (p[0])
                {
                    case "B": def.butterflies.Add(new ButterflySpec(x, y, DirUtil.FromChar(p[3][0]), PuzzleColors.FromCode(p[4][0]))); break;
                    case "F": def.flowers.Add(new FlowerSpec(x, y, PuzzleColors.FromCode(p[3][0]), int.Parse(p[4]))); break;
                    case "V": def.SetTile(x, y, TileKind.Vine, PuzzleColors.FromCode(p[3][0])); break;
                    default: throw new FormatException("Unknown entity " + e);
                }
            }
            return def;
        }
    }
}
