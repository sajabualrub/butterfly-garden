using System;
using System.Collections.Generic;
using UnityEngine;

namespace ButterflyGarden.Game.Art
{
    public sealed class SpriteSpec
    {
        public string Name;
        public int W, H;
        public Vector2 Pivot = new Vector2(0.5f, 0.5f);
        public Vector4 Border;      // 9-slice border in pixels (L, B, R, T)
        public float Ppu;           // 0 = texture width (one world unit wide)
        public Action<Painter> Draw;
    }

    /// <summary>
    /// Every sprite in Butterfly Garden, drawn procedurally. Grayscale parts are tinted at runtime
    /// (butterfly wings, petals, buttons) so one drawing serves all six puzzle colors.
    /// </summary>
    public static class ArtCatalog
    {
        public const int WingStyles = 5;
        public const int FlowerStyles = 4;

        static List<SpriteSpec> _all;
        public static List<SpriteSpec> All => _all ?? (_all = Build());

        static SpriteSpec Spec(string name, int w, int h, Action<Painter> draw, float px = 0.5f, float py = 0.5f, float ppu = 0f, Vector4 border = default)
            => new SpriteSpec { Name = name, W = w, H = h, Draw = draw, Pivot = new Vector2(px, py), Ppu = ppu, Border = border };

        static List<SpriteSpec> Build()
        {
            var l = new List<SpriteSpec>();
            for (int s = 0; s < WingStyles; s++)
            {
                int style = s;
                l.Add(Spec("wing_base_" + s, 256, 256, p => DrawWingBase(p, style), 0.04f, 0.5f));
                l.Add(Spec("wing_pattern_" + s, 256, 256, p => DrawWingPattern(p, style), 0.04f, 0.5f));
            }
            l.Add(Spec("butterfly_body", 256, 256, DrawBody));
            l.Add(Spec("shadow", 128, 128, p => p.Fill((x, y) => Sd.Ellipse(x, y, 0.5f, 0.5f, 0.4f, 0.3f), Pal.Gray(0f, 0.55f), 0.12f)));

            for (int s = 0; s < FlowerStyles; s++)
            {
                int style = s;
                l.Add(Spec("flower_petals_" + s, 256, 256, p => DrawPetals(p, style)));
            }
            l.Add(Spec("flower_center", 128, 128, DrawFlowerCenter));
            l.Add(Spec("flower_leaves", 256, 256, DrawLeaves));
            l.Add(Spec("slot_empty", 64, 64, p => { p.Fill((x, y) => Sd.Circle(x, y, 0.5f, 0.5f, 0.36f), Pal.Gray(0.25f, 0.55f)); p.Fill((x, y) => Sd.Ring(x, y, 0.5f, 0.5f, 0.3f, 0.07f), Color.white); }));
            l.Add(Spec("slot_full", 64, 64, p => { p.Fill((x, y) => Sd.Circle(x, y, 0.5f, 0.5f, 0.42f), Pal.Gray(0.2f, 0.6f)); p.Fill((x, y) => Sd.Circle(x, y, 0.5f, 0.5f, 0.33f), (x, y) => Pal.Gray(Mathf.Lerp(0.85f, 1f, y))); }));

            l.Add(Spec("tile_grass", 128, 128, DrawGrassTile));
            l.Add(Spec("tile_border", 128, 128, p => p.Fill((x, y) => Sd.Box(x, y, 0.5f, 0.5f, 0.5f, 0.5f, 0.2f), Color.white)));
            l.Add(Spec("tile_hedge", 128, 128, DrawHedge));
            l.Add(Spec("tile_stone", 128, 128, DrawStone));
            l.Add(Spec("tile_breeze", 128, 128, DrawBreeze));
            l.Add(Spec("tile_vine", 128, 128, DrawVine));
            l.Add(Spec("vine_bud", 64, 64, p => { p.Fill((x, y) => Sd.Petal(x, y, 0.5f, 0.12f, 0.78f, 0.52f, 0) + 0.04f, Pal.Gray(0.35f)); p.Fill((x, y) => Sd.Petal(x, y, 0.5f, 0.12f, 0.78f, 0.52f, 0), (x, y) => Pal.Gray(Mathf.Lerp(0.8f, 1f, y))); }));

            l.Add(Spec("glow", 128, 128, p => p.Fill((x, y) => Sd.Circle(x, y, 0.5f, 0.5f, 0.12f), Color.white, 0.36f)));
            l.Add(Spec("ring", 128, 128, p => p.Fill((x, y) => Sd.Ring(x, y, 0.5f, 0.5f, 0.4f, 0.035f), Color.white, 0.02f)));
            l.Add(Spec("sparkle", 64, 64, p => { p.Fill((x, y) => Sd.Star(x, y, 0.5f, 0.5f, 0.48f, 0.08f, 4), Color.white); p.FillCircle(0.5f, 0.5f, 0.08f, Color.white, 0.1f); }));
            l.Add(Spec("petal", 64, 64, p => p.Fill((x, y) => Sd.Ellipse(x, y, 0.5f, 0.5f, 0.22f, 0.4f, 20f), (x, y) => Pal.Gray(Mathf.Lerp(0.8f, 1f, y)))));
            l.Add(Spec("dot", 32, 32, p => p.FillCircle(0.5f, 0.5f, 0.4f, Color.white)));
            l.Add(Spec("cross", 64, 64, p => p.Fill((x, y) => Mathf.Min(Sd.Segment(x, y, 0.22f, 0.22f, 0.78f, 0.78f, 0.09f), Sd.Segment(x, y, 0.22f, 0.78f, 0.78f, 0.22f, 0.09f)), Color.white)));
            l.Add(Spec("gem", 128, 128, DrawGem));

            AddIcons(l);
            AddUi(l);
            AddBackground(l);
            return l;
        }

        // ---------------------------------------------------------------- Butterfly

        public static float UpperWing(float x, float y) =>
            Sd.SmoothUnion(Sd.Ellipse(x, y, 0.48f, 0.68f, 0.40f, 0.26f, 26f), Sd.Circle(x, y, 0.13f, 0.56f, 0.11f), 0.08f);

        public static float LowerWing(float x, float y) =>
            Sd.SmoothUnion(Sd.Ellipse(x, y, 0.36f, 0.30f, 0.27f, 0.21f, -38f), Sd.Circle(x, y, 0.12f, 0.43f, 0.1f), 0.07f);

        public static float Wing(float x, float y) => Sd.SmoothUnion(UpperWing(x, y), LowerWing(x, y), 0.025f);

        static void DrawWingBase(Painter p, int style)
        {
            p.Fill((x, y) => Wing(x, y) - 0.022f, Pal.Gray(0.42f));
            p.Fill(Wing, (x, y) =>
            {
                float t = Mathf.Clamp01(Sd.Len(x - 0.05f, y - 0.5f) / 0.85f);
                float v = Mathf.Lerp(0.74f, 1f, Mathf.Sqrt(t));
                return Pal.Gray(v);
            });
            // Soft sheen on the upper wing.
            p.Fill((x, y) => Sd.Ellipse(x, y, 0.5f, 0.74f, 0.25f, 0.09f, 26f), Pal.Gray(1f, 0.35f), 0.05f);
        }

        static void DrawWingPattern(Painter p, int style)
        {
            Painter.Sdf inside = (x, y) => Wing(x, y) + 0.012f;
            Color dark = new Color(0.12f, 0.08f, 0.16f, 1f);
            switch (style)
            {
                case 0: // classic: veins, dark tip band, white spots
                    for (int i = 0; i < 5; i++)
                    {
                        float a = Mathf.Lerp(-55f, 60f, i / 4f) * Mathf.Deg2Rad;
                        float ex = 0.05f + Mathf.Cos(a) * 0.8f, ey = 0.5f + Mathf.Sin(a) * 0.8f;
                        p.Fill((x, y) => Mathf.Max(Sd.Segment(x, y, 0.06f, 0.5f, ex, ey, 0.007f), inside(x, y)), new Color(dark.r, dark.g, dark.b, 0.25f));
                    }
                    p.Fill((x, y) => Mathf.Max(Sd.Circle(x, y, 0.95f, 0.9f, 0.32f), inside(x, y)), new Color(dark.r, dark.g, dark.b, 0.55f));
                    p.FillCircle(0.74f, 0.82f, 0.04f, Color.white);
                    p.FillCircle(0.82f, 0.74f, 0.032f, Color.white);
                    p.FillCircle(0.66f, 0.88f, 0.026f, Color.white);
                    break;
                case 1: // dotted
                    for (int i = 0; i < 9; i++)
                    {
                        float t = i / 8f;
                        float a = Mathf.Lerp(-10f, 125f, t) * Mathf.Deg2Rad;
                        float cx = 0.48f + Mathf.Cos(a) * 0.32f, cy = 0.68f + Mathf.Sin(a) * 0.19f;
                        p.Fill((x, y) => Mathf.Max(Sd.Circle(x, y, cx, cy, 0.035f), inside(x, y)), Color.white);
                    }
                    for (int i = 0; i < 5; i++)
                    {
                        float a = Mathf.Lerp(-150f, -40f, i / 4f) * Mathf.Deg2Rad;
                        float cx = 0.36f + Mathf.Cos(a) * 0.19f, cy = 0.30f + Mathf.Sin(a) * 0.14f;
                        p.Fill((x, y) => Mathf.Max(Sd.Circle(x, y, cx, cy, 0.03f), inside(x, y)), Color.white);
                    }
                    p.Fill((x, y) => Mathf.Max(Sd.Circle(x, y, 0.42f, 0.66f, 0.07f), inside(x, y)), new Color(1, 1, 1, 0.8f));
                    p.Fill((x, y) => Mathf.Max(Sd.Ring(x, y, 0.42f, 0.66f, 0.09f, 0.018f), inside(x, y)), new Color(dark.r, dark.g, dark.b, 0.5f));
                    break;
                case 2: // tiger stripes
                    p.Fill((x, y) =>
                    {
                        float a = Mathf.Atan2(y - 0.5f, x - 0.04f);
                        float band = Mathf.Abs(Mathf.Sin(a * 9f)) - 0.35f;
                        return Mathf.Max(band * 0.08f, inside(x, y));
                    }, new Color(dark.r, dark.g, dark.b, 0.55f));
                    p.Fill((x, y) => Mathf.Max(-(Wing(x, y) + 0.05f), inside(x, y)), new Color(dark.r, dark.g, dark.b, 0.75f));
                    break;
                case 3: // stardust
                    p.Fill((x, y) => Mathf.Max(-(Sd.Circle(x, y, 0.05f, 0.5f, 0.42f)), inside(x, y)), (x, y) =>
                    {
                        float t = Mathf.Clamp01((Sd.Len(x - 0.05f, y - 0.5f) - 0.4f) / 0.4f);
                        return new Color(0.1f, 0.1f, 0.3f, 0.35f + 0.4f * t);
                    }, 0.06f);
                    var r = new ButterflyGarden.Core.Rng(77);
                    for (int i = 0; i < 26; i++)
                    {
                        float cx = 0.15f + r.NextFloat() * 0.8f, cy = 0.1f + r.NextFloat() * 0.85f;
                        if (Wing(cx, cy) > -0.03f) continue;
                        float s = 0.012f + r.NextFloat() * 0.03f;
                        p.Fill((x, y) => Sd.Star(x, y, cx, cy, s * 2f, s * 0.3f, 4), Color.white, 0f, 0.9f, cx - 0.08f, cy - 0.08f, cx + 0.08f, cy + 0.08f);
                    }
                    break;
                case 4: // lace
                    p.Fill((x, y) => Mathf.Max(-(Wing(x, y) + 0.06f), inside(x, y)), new Color(1, 1, 1, 0.85f));
                    p.Fill((x, y) =>
                    {
                        float holes = Mathf.Sin(x * 70f) * Mathf.Sin(y * 70f) - 0.55f;
                        return Mathf.Max(Mathf.Max(holes * 0.02f, -(Wing(x, y) + 0.05f)), inside(x, y));
                    }, new Color(dark.r, dark.g, dark.b, 0.35f));
                    p.Fill((x, y) => Mathf.Max(Sd.Ring(x, y, 0.47f, 0.66f, 0.12f, 0.012f), inside(x, y)), new Color(1, 1, 1, 0.9f));
                    p.Fill((x, y) => Mathf.Max(Sd.Ring(x, y, 0.33f, 0.3f, 0.08f, 0.01f), inside(x, y)), new Color(1, 1, 1, 0.9f));
                    break;
            }
        }

        static void DrawBody(Painter p)
        {
            Color outline = Pal.Hex("#22152a");
            Color body = Pal.Hex("#4a3352");
            Painter.Sdf shape = (x, y) => Mathf.Min(Mathf.Min(
                Sd.Ellipse(x, y, 0.5f, 0.36f, 0.075f, 0.25f),
                Sd.Ellipse(x, y, 0.5f, 0.64f, 0.085f, 0.095f)),
                Sd.Circle(x, y, 0.5f, 0.76f, 0.068f));
            Painter.Sdf antennae = (x, y) => Mathf.Min(
                Mathf.Min(Sd.Segment(x, y, 0.48f, 0.8f, 0.37f, 0.95f, 0.011f), Sd.Circle(x, y, 0.365f, 0.955f, 0.025f)),
                Mathf.Min(Sd.Segment(x, y, 0.52f, 0.8f, 0.63f, 0.95f, 0.011f), Sd.Circle(x, y, 0.635f, 0.955f, 0.025f)));
            p.Fill((x, y) => Mathf.Min(shape(x, y), antennae(x, y)) - 0.012f, outline);
            p.Fill(shape, (x, y) => Color.Lerp(body, Pal.Hex("#7a5a86"), Mathf.Clamp01(1f - Mathf.Abs(x - 0.48f) * 12f)));
            p.Fill(antennae, outline);
            for (int i = 0; i < 5; i++)
            {
                float yy = 0.18f + i * 0.07f;
                p.Fill((x, y) => Mathf.Max(Sd.Segment(x, y, 0.4f, yy, 0.6f, yy, 0.006f), shape(x, y)), new Color(0.1f, 0.05f, 0.12f, 0.45f));
            }
            p.FillCircle(0.475f, 0.775f, 0.018f, Pal.Gray(1f, 0.8f));
        }

        // ---------------------------------------------------------------- Flowers

        public static float PetalShape(int style, float x, float y)
        {
            float d = float.MaxValue;
            switch (style)
            {
                case 0:
                    for (int i = 0; i < 10; i++) d = Mathf.Min(d, Sd.Ellipse(x, y, 0.5f + Mathf.Sin(i * 36f * Mathf.Deg2Rad) * 0.25f, 0.5f + Mathf.Cos(i * 36f * Mathf.Deg2Rad) * 0.25f, 0.085f, 0.19f, -i * 36f));
                    break;
                case 1:
                    for (int i = 0; i < 6; i++) d = Mathf.Min(d, Sd.Circle(x, y, 0.5f + Mathf.Sin(i * 60f * Mathf.Deg2Rad) * 0.2f, 0.5f + Mathf.Cos(i * 60f * Mathf.Deg2Rad) * 0.2f, 0.19f));
                    break;
                case 2:
                    for (int i = 0; i < 8; i++) d = Mathf.Min(d, Sd.Petal(x, y, 0.5f, 0.5f, 0.44f, 0.2f, i * 45f));
                    for (int i = 0; i < 8; i++) d = Mathf.Min(d, Sd.Petal(x, y, 0.5f, 0.5f, 0.32f, 0.17f, i * 45f + 22.5f));
                    break;
                default:
                    d = Sd.Star(x, y, 0.5f, 0.5f, 0.47f, 0.26f, 5, 0f, 0.02f);
                    break;
            }
            return d;
        }

        static void DrawPetals(Painter p, int style)
        {
            p.Fill((x, y) => PetalShape(style, x, y) - 0.02f, Pal.Gray(0.45f));
            p.Fill((x, y) => PetalShape(style, x, y), (x, y) =>
            {
                float t = Mathf.Clamp01(Sd.Len(x - 0.5f, y - 0.5f) / 0.46f);
                return Pal.Gray(Mathf.Lerp(0.7f, 1f, Mathf.Sqrt(t)));
            });
            if (style == 2) // inner layer shading
                for (int i = 0; i < 8; i++)
                {
                    float a = i * 45f + 22.5f;
                    p.Fill((x, y) => Sd.Petal(x, y, 0.5f, 0.5f, 0.32f, 0.17f, a), (x, y) => Pal.Gray(Mathf.Lerp(0.82f, 1f, Mathf.Clamp01(Sd.Len(x - 0.5f, y - 0.5f) / 0.32f))));
                    p.Fill((x, y) => Sd.Petal(x, y, 0.5f, 0.5f, 0.32f, 0.17f, a), Pal.Gray(0.4f, 0.0f));
                }
            // Petal creases.
            int n = style == 0 ? 10 : style == 1 ? 6 : style == 2 ? 8 : 5;
            float step = 360f / n;
            for (int i = 0; i < n; i++)
            {
                float a = (i * step + (style == 3 ? 0 : 0)) * Mathf.Deg2Rad;
                float ex = 0.5f + Mathf.Sin(a) * 0.36f, ey = 0.5f + Mathf.Cos(a) * 0.36f;
                p.Fill((x, y) => Mathf.Max(Sd.Segment(x, y, 0.5f, 0.5f, ex, ey, 0.006f), PetalShape(style, x, y) + 0.03f), Pal.Gray(0.3f, 0.18f));
            }
        }

        static void DrawFlowerCenter(Painter p)
        {
            p.FillCircle(0.5f, 0.5f, 0.42f, Pal.Hex("#a8641c"));
            p.Fill((x, y) => Sd.Circle(x, y, 0.5f, 0.5f, 0.38f), (x, y) =>
                Color.Lerp(Pal.Hex("#f9d66b"), Pal.Hex("#e39a2d"), Mathf.Clamp01(Sd.Len(x - 0.42f, y - 0.6f) / 0.5f)));
            for (int i = 0; i < 22; i++)
            {
                float a = i * 137.5f * Mathf.Deg2Rad, rr = 0.06f * Mathf.Sqrt(i + 1) * 0.95f;
                if (rr > 0.32f) break;
                p.FillCircle(0.5f + Mathf.Cos(a) * rr, 0.5f + Mathf.Sin(a) * rr, 0.022f, Pal.Hex("#b8711f", 0.7f));
            }
            p.Fill((x, y) => Sd.Ellipse(x, y, 0.4f, 0.64f, 0.12f, 0.07f, 30f), Pal.Gray(1f, 0.55f), 0.03f);
        }

        static void DrawLeaves(Painter p)
        {
            Color dark = Pal.Hex("#2f6b34"), mid = Pal.Hex("#4f9e4a"), light = Pal.Hex("#7cc65f");
            float[] angles = { 130f, 230f, 180f, 95f, 265f };
            foreach (float a in angles)
            {
                float ang = a;
                p.Fill((x, y) => Sd.Petal(x, y, 0.5f, 0.5f, 0.48f, 0.2f, ang) - 0.015f, dark);
                p.Fill((x, y) => Sd.Petal(x, y, 0.5f, 0.5f, 0.48f, 0.2f, ang), (x, y) => Color.Lerp(mid, light, Mathf.Clamp01(Sd.Len(x - 0.5f, y - 0.5f) / 0.5f)));
                float ex = 0.5f + Mathf.Sin(ang * Mathf.Deg2Rad) * 0.42f, ey = 0.5f + Mathf.Cos(ang * Mathf.Deg2Rad) * 0.42f;
                p.Fill((x, y) => Sd.Segment(x, y, 0.5f, 0.5f, ex, ey, 0.006f), new Color(dark.r, dark.g, dark.b, 0.6f));
            }
        }

        // ---------------------------------------------------------------- Tiles

        static void DrawGrassTile(Painter p)
        {
            Color top = Pal.Hex("#a9dc78"), bottom = Pal.Hex("#8cc964");
            p.Fill((x, y) => Sd.Box(x, y, 0.5f, 0.5f, 0.47f, 0.47f, 0.16f), (x, y) =>
            {
                float n = Pal.Noise(x * 9f, y * 9f) * 0.6f + Pal.Noise(x * 23f, y * 23f) * 0.4f;
                Color c = Color.Lerp(bottom, top, y * 0.8f + 0.1f);
                return Color.Lerp(c, c * 0.92f, n * 0.5f);
            });
            var r = new ButterflyGarden.Core.Rng(5);
            for (int i = 0; i < 14; i++)
            {
                float bx = 0.12f + r.NextFloat() * 0.76f, by = 0.12f + r.NextFloat() * 0.7f, h = 0.05f + r.NextFloat() * 0.05f, lean = (r.NextFloat() - 0.5f) * 0.05f;
                p.Fill((x, y) => Sd.Segment(x, y, bx, by, bx + lean, by + h, 0.008f), Pal.Hex("#c7ec96", 0.75f), 0f, 1f, bx - 0.1f, by - 0.05f, bx + 0.1f, by + 0.15f);
            }
            p.Fill((x, y) => Sd.Box(x, y, 0.5f, 0.86f, 0.4f, 0.05f, 0.05f), Pal.Gray(1f, 0.12f), 0.04f);
        }

        static float HedgeShape(float x, float y)
        {
            float d = Sd.Box(x, y, 0.5f, 0.46f, 0.44f, 0.38f, 0.2f);
            d = Sd.SmoothUnion(d, Sd.Circle(x, y, 0.3f, 0.7f, 0.22f), 0.06f);
            d = Sd.SmoothUnion(d, Sd.Circle(x, y, 0.62f, 0.74f, 0.24f), 0.06f);
            d = Sd.SmoothUnion(d, Sd.Circle(x, y, 0.82f, 0.56f, 0.18f), 0.06f);
            d = Sd.SmoothUnion(d, Sd.Circle(x, y, 0.18f, 0.48f, 0.18f), 0.06f);
            return d;
        }

        static void DrawHedge(Painter p)
        {
            p.Fill((x, y) => Sd.Ellipse(x, y, 0.5f, 0.12f, 0.46f, 0.1f), Pal.Gray(0f, 0.35f), 0.05f);
            p.Fill((x, y) => HedgeShape(x, y) - 0.02f, Pal.Hex("#1f5229"));
            p.Fill(HedgeShape, (x, y) =>
            {
                float n = Pal.Noise(x * 14f, y * 14f);
                return Color.Lerp(Pal.Hex("#2f7a3a"), Pal.Hex("#4c9c48"), y * 0.8f + n * 0.3f);
            });
            var r = new ButterflyGarden.Core.Rng(9);
            for (int i = 0; i < 22; i++)
            {
                float cx = 0.12f + r.NextFloat() * 0.76f, cy = 0.15f + r.NextFloat() * 0.78f;
                if (HedgeShape(cx, cy) > -0.04f) continue;
                float ang = r.NextFloat() * 360f;
                Color c = cy > 0.55f ? Pal.Hex("#78c062", 0.9f) : Pal.Hex("#3b8a40", 0.9f);
                p.Fill((x, y) => Sd.Petal(x, y, cx, cy, 0.09f, 0.05f, ang), c, 0f, 1f, cx - 0.1f, cy - 0.1f, cx + 0.1f, cy + 0.1f);
            }
            for (int i = 0; i < 3; i++) p.FillCircle(0.25f + i * 0.25f, 0.66f + (i % 2) * 0.1f, 0.022f, Pal.Hex("#f5f0e1"));
        }

        static void DrawStone(Painter p)
        {
            Painter.Sdf shape = (x, y) => Sd.SmoothUnion(Sd.Ellipse(x, y, 0.5f, 0.46f, 0.36f, 0.27f, -8f), Sd.Ellipse(x, y, 0.4f, 0.56f, 0.2f, 0.16f, 20f), 0.08f);
            p.Fill((x, y) => Sd.Ellipse(x, y, 0.52f, 0.22f, 0.38f, 0.1f), Pal.Gray(0f, 0.35f), 0.06f);
            p.Fill((x, y) => shape(x, y) - 0.022f, Pal.Hex("#4a4b58"));
            p.Fill(shape, (x, y) =>
            {
                float n = Pal.Noise(x * 16f, y * 16f);
                return Color.Lerp(Pal.Hex("#7f8193"), Pal.Hex("#b9bccb"), Mathf.Clamp01(y * 1.4f - 0.3f + n * 0.25f));
            });
            p.Fill((x, y) => Sd.Ellipse(x, y, 0.4f, 0.62f, 0.12f, 0.05f, 15f), Pal.Gray(1f, 0.5f), 0.03f);
            p.Fill((x, y) => Mathf.Max(Sd.Ellipse(x, y, 0.66f, 0.32f, 0.16f, 0.08f, -10f), shape(x, y)), Pal.Hex("#6aa84f", 0.85f));
            p.FillCircle(0.6f, 0.33f, 0.025f, Pal.Hex("#8fd06b"));
        }

        static void DrawBreeze(Painter p)
        {
            p.FillCircle(0.5f, 0.5f, 0.42f, Pal.Hex("#e8fbff", 0.35f), 0.05f);
            p.Fill((x, y) => Sd.Arc(x, y, 0.5f, 0.5f, 0.3f, 0.03f, 200f, 470f), Pal.Gray(1f, 0.85f));
            p.Fill((x, y) => Sd.Arc(x, y, 0.5f, 0.5f, 0.18f, 0.022f, 20f, 290f), Pal.Gray(1f, 0.6f));
            // Direction chevron (points up).
            p.Fill((x, y) => Mathf.Min(Sd.Segment(x, y, 0.5f, 0.86f, 0.32f, 0.66f, 0.05f), Sd.Segment(x, y, 0.5f, 0.86f, 0.68f, 0.66f, 0.05f)), Pal.Hex("#2b7fb0"));
            p.Fill((x, y) => Mathf.Min(Sd.Segment(x, y, 0.5f, 0.86f, 0.32f, 0.66f, 0.03f), Sd.Segment(x, y, 0.5f, 0.86f, 0.68f, 0.66f, 0.03f)), Color.white);
            p.Fill((x, y) => Sd.Segment(x, y, 0.5f, 0.3f, 0.5f, 0.82f, 0.02f), Pal.Gray(1f, 0.7f));
        }

        static void DrawVine(Painter p)
        {
            Color dark = Pal.Hex("#24502a"), mid = Pal.Hex("#4c8f3c");
            for (int k = 0; k < 3; k++)
            {
                float phase = k * 2.1f, off = 0.25f + k * 0.25f;
                Painter.Sdf strand = (x, y) =>
                {
                    float cx = off + Mathf.Sin(y * 9f + phase) * 0.08f;
                    return Mathf.Abs(x - cx) - 0.03f;
                };
                p.Fill((x, y) => Mathf.Max(strand(x, y) - 0.015f, Sd.Box(x, y, 0.5f, 0.5f, 0.48f, 0.48f, 0.1f)), dark);
                p.Fill((x, y) => Mathf.Max(strand(x, y), Sd.Box(x, y, 0.5f, 0.5f, 0.48f, 0.48f, 0.1f)), mid);
            }
            var r = new ButterflyGarden.Core.Rng(12);
            for (int i = 0; i < 10; i++)
            {
                float cx = 0.15f + r.NextFloat() * 0.7f, cy = 0.1f + r.NextFloat() * 0.8f, ang = r.NextFloat() * 360f;
                p.Fill((x, y) => Sd.Petal(x, y, cx, cy, 0.14f, 0.08f, ang) - 0.01f, dark, 0f, 1f, cx - 0.16f, cy - 0.16f, cx + 0.16f, cy + 0.16f);
                p.Fill((x, y) => Sd.Petal(x, y, cx, cy, 0.14f, 0.08f, ang), Pal.Hex("#79c25c"), 0f, 1f, cx - 0.16f, cy - 0.16f, cx + 0.16f, cy + 0.16f);
            }
        }

        static void DrawGem(Painter p)
        {
            float[] outline = { 0.5f, 0.1f, 0.92f, 0.58f, 0.75f, 0.84f, 0.25f, 0.84f, 0.08f, 0.58f };
            p.Fill((x, y) => Sd.Poly(x, y, outline) - 0.03f, Pal.Hex("#155a87"));
            p.Fill((x, y) => Sd.Poly(x, y, new[] { 0.5f, 0.1f, 0.92f, 0.58f, 0.08f, 0.58f }), (x, y) => Color.Lerp(Pal.Hex("#1f8fcf"), Pal.Hex("#47c6ee"), y));
            p.Fill((x, y) => Sd.Poly(x, y, new[] { 0.5f, 0.1f, 0.5f, 0.58f, 0.08f, 0.58f }), Pal.Hex("#2fa9e0"));
            p.Fill((x, y) => Sd.Poly(x, y, new[] { 0.08f, 0.58f, 0.92f, 0.58f, 0.75f, 0.84f, 0.25f, 0.84f }), Pal.Hex("#7fe2fb"));
            p.Fill((x, y) => Sd.Poly(x, y, new[] { 0.3f, 0.58f, 0.5f, 0.84f, 0.7f, 0.58f }), Pal.Hex("#b9f3ff"));
            p.Fill((x, y) => Sd.Poly(x, y, new[] { 0.3f, 0.58f, 0.5f, 0.1f, 0.7f, 0.58f }), Pal.Hex("#5cd3f5"));
            p.Fill((x, y) => Sd.Star(x, y, 0.32f, 0.74f, 0.1f, 0.02f, 4), Color.white);
        }

        // ---------------------------------------------------------------- Icons (white, tinted in UI)

        static void Icon(List<SpriteSpec> l, string name, Painter.Sdf shape)
            => l.Add(Spec("icon_" + name, 128, 128, p => p.Fill(shape, Color.white), 0.5f, 0.5f, 100f));

        static void AddIcons(List<SpriteSpec> l)
        {
            Icon(l, "hint", (x, y) =>
            {
                float bulb = Sd.Circle(x, y, 0.5f, 0.58f, 0.24f);
                float neck = Sd.Box(x, y, 0.5f, 0.3f, 0.11f, 0.08f, 0.03f);
                float b = Mathf.Min(bulb, neck);
                float hole = Sd.Circle(x, y, 0.45f, 0.63f, 0.07f);
                float baseLine = Sd.Box(x, y, 0.5f, 0.17f, 0.08f, 0.03f, 0.02f);
                return Mathf.Min(Sd.Sub(b, hole), baseLine);
            });
            Icon(l, "undo", (x, y) => Mathf.Min(Sd.Arc(x, y, 0.52f, 0.46f, 0.25f, 0.06f, -100f, 150f),
                Sd.Poly(x, y, new[] { 0.12f, 0.62f, 0.36f, 0.8f, 0.38f, 0.48f })));
            Icon(l, "reveal", (x, y) =>
            {
                float eye = Mathf.Max(Sd.Circle(x, y, 0.5f, 0.2f, 0.48f), Sd.Circle(x, y, 0.5f, 0.8f, 0.48f));
                float inner = Mathf.Max(Sd.Circle(x, y, 0.5f, 0.25f, 0.4f), Sd.Circle(x, y, 0.5f, 0.75f, 0.4f));
                return Mathf.Min(Sd.Sub(eye, inner), Sd.Circle(x, y, 0.5f, 0.5f, 0.12f));
            });
            Icon(l, "stone", (x, y) =>
            {
                float blade = Sd.Poly(x, y, new[] { 0.18f, 0.18f, 0.52f, 0.3f, 0.3f, 0.52f });
                float handle = Sd.Segment(x, y, 0.4f, 0.4f, 0.78f, 0.78f, 0.05f);
                float grip = Sd.Segment(x, y, 0.72f, 0.84f, 0.84f, 0.72f, 0.05f);
                return Mathf.Min(Sd.SmoothUnion(blade, -0.0f + Sd.Circle(x, y, 0.3f, 0.3f, 0.12f), 0.05f), Mathf.Min(handle, grip));
            });
            Icon(l, "assist", (x, y) =>
            {
                float w1 = Sd.Ellipse(x, y, 0.31f, 0.58f, 0.18f, 0.13f, 30f), w2 = Sd.Ellipse(x, y, 0.69f, 0.58f, 0.18f, 0.13f, -30f);
                float w3 = Sd.Ellipse(x, y, 0.36f, 0.36f, 0.12f, 0.1f, -30f), w4 = Sd.Ellipse(x, y, 0.64f, 0.36f, 0.12f, 0.1f, 30f);
                float body = Sd.Ellipse(x, y, 0.5f, 0.48f, 0.04f, 0.2f);
                float star = Sd.Star(x, y, 0.84f, 0.84f, 0.12f, 0.03f, 4);
                return Mathf.Min(Mathf.Min(Mathf.Min(w1, w2), Mathf.Min(w3, w4)), Mathf.Min(body, star));
            });
            Icon(l, "pause", (x, y) => Mathf.Min(Sd.Box(x, y, 0.36f, 0.5f, 0.08f, 0.26f, 0.04f), Sd.Box(x, y, 0.64f, 0.5f, 0.08f, 0.26f, 0.04f)));
            Icon(l, "play", (x, y) => Sd.Poly(x, y, new[] { 0.34f, 0.22f, 0.8f, 0.5f, 0.34f, 0.78f }) - 0.03f);
            Icon(l, "home", (x, y) =>
            {
                float roof = Sd.Poly(x, y, new[] { 0.5f, 0.84f, 0.88f, 0.5f, 0.12f, 0.5f });
                float walls = Sd.Box(x, y, 0.5f, 0.35f, 0.26f, 0.2f, 0.03f);
                float door = Sd.Box(x, y, 0.5f, 0.24f, 0.07f, 0.1f, 0.02f);
                return Sd.Sub(Mathf.Min(roof, walls), door);
            });
            Icon(l, "restart", (x, y) => Mathf.Min(Sd.Arc(x, y, 0.5f, 0.5f, 0.27f, 0.06f, 120f, 60f),
                Sd.Poly(x, y, new[] { 0.6f, 0.86f, 0.86f, 0.74f, 0.62f, 0.6f })));
            Icon(l, "settings", (x, y) =>
            {
                float a = Mathf.Atan2(y - 0.5f, x - 0.5f);
                float teeth = 0.34f + 0.06f * Mathf.Clamp(Mathf.Sin(a * 8f) * 3f, -1f, 1f);
                float gear = Sd.Len(x - 0.5f, y - 0.5f) - teeth;
                return Sd.Sub(gear, Sd.Circle(x, y, 0.5f, 0.5f, 0.12f));
            });
            Icon(l, "close", (x, y) => Mathf.Min(Sd.Segment(x, y, 0.28f, 0.28f, 0.72f, 0.72f, 0.07f), Sd.Segment(x, y, 0.28f, 0.72f, 0.72f, 0.28f, 0.07f)));
            Icon(l, "check", (x, y) => Mathf.Min(Sd.Segment(x, y, 0.22f, 0.52f, 0.42f, 0.3f, 0.07f), Sd.Segment(x, y, 0.42f, 0.3f, 0.8f, 0.72f, 0.07f)));
            Icon(l, "lock", (x, y) => Mathf.Min(Sd.Box(x, y, 0.5f, 0.36f, 0.26f, 0.2f, 0.05f), Mathf.Max(Sd.Ring(x, y, 0.5f, 0.58f, 0.17f, 0.05f), -(y - 0.55f))));
            Icon(l, "star", (x, y) => Sd.Star(x, y, 0.5f, 0.48f, 0.44f, 0.2f, 5, 0f, 0.015f));
            Icon(l, "gift", (x, y) =>
            {
                float box = Sd.Box(x, y, 0.5f, 0.36f, 0.3f, 0.22f, 0.03f);
                float lid = Sd.Box(x, y, 0.5f, 0.62f, 0.35f, 0.07f, 0.03f);
                float bowL = Sd.Ring(x, y, 0.4f, 0.78f, 0.08f, 0.03f), bowR = Sd.Ring(x, y, 0.6f, 0.78f, 0.08f, 0.03f);
                float shape = Mathf.Min(Mathf.Min(box, lid), Mathf.Min(bowL, bowR));
                return Sd.Sub(shape, Mathf.Min(Sd.Box(x, y, 0.5f, 0.4f, 0.035f, 0.3f), Sd.Box(x, y, 0.5f, 0.55f, 0.4f, 0.015f)));
            });
            Icon(l, "trophy", (x, y) =>
            {
                float cup = Mathf.Max(Sd.Circle(x, y, 0.5f, 0.66f, 0.27f), y - 0.8f);
                float handles = Mathf.Min(Sd.Ring(x, y, 0.24f, 0.64f, 0.08f, 0.03f), Sd.Ring(x, y, 0.76f, 0.64f, 0.08f, 0.03f));
                float stem = Sd.Box(x, y, 0.5f, 0.32f, 0.05f, 0.1f);
                float bse = Sd.Box(x, y, 0.5f, 0.17f, 0.2f, 0.05f, 0.02f);
                return Mathf.Min(Mathf.Min(cup, handles), Mathf.Min(stem, bse));
            });
            Icon(l, "palette", (x, y) =>
            {
                float pal = Sd.Ellipse(x, y, 0.5f, 0.5f, 0.38f, 0.32f, -10f);
                float thumb = Sd.Circle(x, y, 0.62f, 0.34f, 0.07f);
                float d1 = Sd.Circle(x, y, 0.32f, 0.56f, 0.055f), d2 = Sd.Circle(x, y, 0.45f, 0.68f, 0.055f), d3 = Sd.Circle(x, y, 0.62f, 0.66f, 0.055f);
                return Sd.Sub(Sd.Sub(Sd.Sub(Sd.Sub(pal, thumb), d1), d2), d3);
            });
            Icon(l, "calendar", (x, y) =>
            {
                float b = Sd.Box(x, y, 0.5f, 0.45f, 0.32f, 0.3f, 0.05f);
                float hole = Sd.Box(x, y, 0.5f, 0.4f, 0.25f, 0.19f, 0.02f);
                float rings = Mathf.Min(Sd.Box(x, y, 0.36f, 0.78f, 0.04f, 0.08f, 0.02f), Sd.Box(x, y, 0.64f, 0.78f, 0.04f, 0.08f, 0.02f));
                float cell = Sd.Box(x, y, 0.38f, 0.44f, 0.06f, 0.05f, 0.01f);
                return Mathf.Min(Mathf.Min(Sd.Sub(b, hole), rings), cell);
            });
            Icon(l, "back", (x, y) => Mathf.Min(Sd.Segment(x, y, 0.62f, 0.22f, 0.36f, 0.5f, 0.07f), Sd.Segment(x, y, 0.36f, 0.5f, 0.62f, 0.78f, 0.07f)));
            Icon(l, "next", (x, y) => Mathf.Min(Sd.Segment(x, y, 0.38f, 0.22f, 0.64f, 0.5f, 0.07f), Sd.Segment(x, y, 0.64f, 0.5f, 0.38f, 0.78f, 0.07f)));
            Icon(l, "music", (x, y) => Mathf.Min(Mathf.Min(Sd.Ellipse(x, y, 0.36f, 0.28f, 0.11f, 0.08f, 20f), Sd.Box(x, y, 0.45f, 0.53f, 0.03f, 0.26f)),
                Sd.Poly(x, y, new[] { 0.42f, 0.79f, 0.76f, 0.7f, 0.76f, 0.58f, 0.42f, 0.66f })));
            Icon(l, "sound", (x, y) => Mathf.Min(Mathf.Min(Sd.Poly(x, y, new[] { 0.14f, 0.4f, 0.28f, 0.4f, 0.46f, 0.24f, 0.46f, 0.76f, 0.28f, 0.6f, 0.14f, 0.6f }),
                Sd.Arc(x, y, 0.46f, 0.5f, 0.16f, 0.035f, -45f, 45f)), Sd.Arc(x, y, 0.46f, 0.5f, 0.3f, 0.035f, -45f, 45f)));
            Icon(l, "levels", (x, y) => Mathf.Min(Mathf.Min(Sd.Box(x, y, 0.32f, 0.32f, 0.13f, 0.13f, 0.04f), Sd.Box(x, y, 0.68f, 0.32f, 0.13f, 0.13f, 0.04f)),
                Mathf.Min(Sd.Box(x, y, 0.32f, 0.68f, 0.13f, 0.13f, 0.04f), Sd.Box(x, y, 0.68f, 0.68f, 0.13f, 0.13f, 0.04f))));
            Icon(l, "crown", (x, y) => Mathf.Min(Sd.Poly(x, y, new[] { 0.16f, 0.3f, 0.84f, 0.3f, 0.88f, 0.72f, 0.67f, 0.5f, 0.5f, 0.8f, 0.33f, 0.5f, 0.12f, 0.72f }), Sd.Box(x, y, 0.5f, 0.24f, 0.34f, 0.05f, 0.02f)));
            Icon(l, "shop", (x, y) =>
            {
                float bag = Sd.Box(x, y, 0.5f, 0.38f, 0.3f, 0.26f, 0.06f);
                float handle = Mathf.Max(Sd.Ring(x, y, 0.5f, 0.64f, 0.14f, 0.04f), -(y - 0.62f));
                return Mathf.Min(bag, handle);
            });
            Icon(l, "leaf", (x, y) => Sd.Petal(x, y, 0.25f, 0.2f, 0.8f, 0.42f, 40f));
        }

        // ---------------------------------------------------------------- UI chrome

        static void AddUi(List<SpriteSpec> l)
        {
            l.Add(Spec("ui_panel", 128, 128, p =>
            {
                p.Fill((x, y) => Sd.Box(x, y, 0.5f, 0.5f, 0.48f, 0.48f, 0.25f), Pal.Gray(0.78f));
                p.Fill((x, y) => Sd.Box(x, y, 0.5f, 0.505f, 0.45f, 0.45f, 0.22f), (x, y) => Pal.Gray(Mathf.Lerp(0.95f, 1f, y)));
            }, 0.5f, 0.5f, 100f, new Vector4(46, 46, 46, 46)));
            l.Add(Spec("ui_button", 128, 128, p =>
            {
                p.Fill((x, y) => Sd.Box(x, y, 0.5f, 0.48f, 0.47f, 0.45f, 0.3f), Pal.Gray(0.55f));
                p.Fill((x, y) => Sd.Box(x, y, 0.5f, 0.55f, 0.46f, 0.4f, 0.29f), (x, y) => Pal.Gray(Mathf.Lerp(0.82f, 1f, (y - 0.15f) / 0.8f)));
                p.Fill((x, y) => Sd.Box(x, y, 0.5f, 0.78f, 0.36f, 0.08f, 0.08f), Pal.Gray(1f, 0.45f), 0.03f);
            }, 0.5f, 0.5f, 100f, new Vector4(48, 48, 48, 48)));
            l.Add(Spec("ui_circle", 128, 128, p =>
            {
                p.FillCircle(0.5f, 0.48f, 0.47f, Pal.Gray(0.55f));
                p.Fill((x, y) => Sd.Circle(x, y, 0.5f, 0.54f, 0.43f), (x, y) => Pal.Gray(Mathf.Lerp(0.8f, 1f, (y - 0.1f) / 0.85f)));
                p.Fill((x, y) => Sd.Ellipse(x, y, 0.5f, 0.78f, 0.24f, 0.08f), Pal.Gray(1f, 0.5f), 0.03f);
            }, 0.5f, 0.5f, 100f));
            l.Add(Spec("ui_shadow", 128, 128, p => p.Fill((x, y) => Sd.Box(x, y, 0.5f, 0.5f, 0.32f, 0.32f, 0.2f), Pal.Gray(0f, 0.5f), 0.12f), 0.5f, 0.5f, 100f, new Vector4(50, 50, 50, 50)));
            l.Add(Spec("ui_bar", 64, 64, p => p.Fill((x, y) => Sd.Box(x, y, 0.5f, 0.5f, 0.48f, 0.4f, 0.4f), Color.white), 0.5f, 0.5f, 100f, new Vector4(28, 28, 28, 28)));
            l.Add(Spec("ui_badge", 64, 64, p => { p.FillCircle(0.5f, 0.5f, 0.47f, Pal.Gray(0.65f)); p.FillCircle(0.5f, 0.52f, 0.42f, Color.white); }, 0.5f, 0.5f, 100f));
            l.Add(Spec("ui_round", 64, 64, p => p.FillCircle(0.5f, 0.5f, 0.48f, Color.white), 0.5f, 0.5f, 100f, new Vector4(30, 30, 30, 30)));
            l.Add(Spec("ui_glow", 128, 128, p => p.Fill((x, y) => Sd.Circle(x, y, 0.5f, 0.5f, 0.15f), Color.white, 0.33f), 0.5f, 0.5f, 100f));
            l.Add(Spec("ui_white", 8, 8, p => p.Fill((x, y) => -1f, Color.white), 0.5f, 0.5f, 100f, new Vector4(2, 2, 2, 2)));
            // Vertically tileable scalloped edge (four round bumps per tile) for the transition curtain.
            l.Add(Spec("ui_scallop", 64, 128, p =>
            {
                Painter.Sdf edge = (x, y) =>
                {
                    float d = x - 0.22f;
                    for (int i = 0; i < 5; i++) d = Mathf.Min(d, Sd.Circle(x, y, 0.22f, i * 0.5f, 0.25f));
                    return d;
                };
                p.Fill(edge, Color.white);
            }, 0f, 0.5f, 100f));
        }

        // ---------------------------------------------------------------- Background

        // ---- Background, drawn in the same language as the board: flat two-tone fills with dark
        //      outlines, deliberate shapes, no glows, light rays or random speckles.

        /// <summary>Fills a shape with a dark outline of the given thickness, like the board's pieces.</summary>
        static void Outlined(Painter p, Painter.Sdf shape, Painter.Shade fill, Color outline, float thickness)
        {
            p.Fill((x, y) => shape(x, y) - thickness, outline);
            p.Fill(shape, fill);
        }

        static Color Darker(Color c, float k) => new Color(c.r * k, c.g * k, c.b * k, c.a);

        static float Ridge(float x, float baseY, float a1, float f1, float p1, float a2, float f2, float p2)
            => baseY + a1 * Mathf.Sin(x * f1 + p1) + a2 * Mathf.Sin(x * f2 + p2);

        static void AddBackground(List<SpriteSpec> l)
        {
            // Sky: a clean cool gradient (no warm haze).
            l.Add(Spec("bg_sky", 32, 512, p => p.Fill((x, y) => -1f, (x, y) =>
            {
                float t = y / p.MaxY;
                Color top = Pal.Hex("#7fc6ec"), mid = Pal.Hex("#b6e1f4"), hor = Pal.Hex("#e6f6f1");
                return t > 0.45f ? Color.Lerp(mid, top, (t - 0.45f) / 0.55f) : Color.Lerp(hor, mid, t / 0.45f);
            })));

            // Sun: flat discs with a thin outline, like a sticker.
            l.Add(Spec("bg_sun", 256, 256, p =>
            {
                p.FillCircle(0.5f, 0.5f, 0.42f, Pal.Hex("#fff4c4", 0.55f));
                p.FillCircle(0.5f, 0.5f, 0.3f, Pal.Hex("#e9b84a"));
                p.FillCircle(0.5f, 0.5f, 0.285f, Pal.Hex("#ffe08a"));
                p.Fill((x, y) => Mathf.Max(Sd.Circle(x, y, 0.5f, 0.5f, 0.285f), -Sd.Circle(x, y, 0.56f, 0.44f, 0.25f)), Pal.Hex("#fff1bd"));
            }));

            // Cloud: outlined, flat white top with a soft-blue underside band.
            l.Add(Spec("bg_cloud", 256, 128, p =>
            {
                Painter.Sdf c = (x, y) => Mathf.Max(Mathf.Min(Mathf.Min(Sd.Circle(x, y, 0.62f, 0.42f, 0.22f), Sd.Circle(x, y, 1.0f, 0.52f, 0.3f)),
                    Mathf.Min(Sd.Circle(x, y, 1.38f, 0.42f, 0.21f), Sd.Box(x, y, 1.0f, 0.32f, 0.6f, 0.12f, 0.1f))), 0.2f - y);
                Outlined(p, c, (x, y) => y < 0.3f ? Pal.Hex("#dcecf7") : Color.white, Pal.Hex("#9cc9e2"), 0.022f);
            }));

            // Far hills: two flat bands with outlined round trees spaced along the ridge.
            l.Add(Spec("bg_hills_far", 1024, 256, p =>
            {
                Painter.Sdf back = (x, y) => y - Ridge(x, 0.62f, 0.12f, 1.4f, 0.4f, 0.05f, 3.7f, 1.1f);
                Painter.Sdf front = (x, y) => y - Ridge(x, 0.42f, 0.1f, 1.9f, 2.2f, 0.04f, 4.4f, 0.3f);
                for (int i = 0; i < 9; i++)
                {
                    float cx = 0.25f + i * 0.44f + (i % 2) * 0.1f;
                    float by = Ridge(cx, 0.62f, 0.12f, 1.4f, 0.4f, 0.05f, 3.7f, 1.1f);
                    float rr = 0.07f + (i % 3) * 0.015f;
                    Outlined(p, (x, y) => Sd.Circle(x, y, cx, by + rr * 0.9f, rr), (x, y) => Pal.Hex("#97cf8f"), Pal.Hex("#73b06f"), 0.012f);
                }
                Outlined(p, back, (x, y) => Pal.Hex("#addca6"), Pal.Hex("#80bf7c"), 0.012f);
                Outlined(p, front, (x, y) => Pal.Hex("#9dd394"), Pal.Hex("#73b06f"), 0.012f);
            }, 0.5f, 0f));

            // Mid hills: rolling field with curved crop rows.
            l.Add(Spec("bg_hills_mid", 1024, 320, p =>
            {
                Painter.Sdf hill = (x, y) => y - Ridge(x, 0.6f, 0.13f, 1.25f, 2f, 0.04f, 3.3f, 0.6f);
                Outlined(p, hill, (x, y) =>
                {
                    float top = Ridge(x, 0.6f, 0.13f, 1.25f, 2f, 0.04f, 3.3f, 0.6f);
                    float band = Mathf.Repeat((top - y) * 9f, 1f);
                    return band < 0.18f ? Pal.Hex("#78bd68") : Pal.Hex("#86c875");
                }, Pal.Hex("#5a9f52"), 0.014f);
            }, 0.5f, 0f));

            // White picket fence across the garden's edge.
            l.Add(Spec("bg_fence", 1024, 256, p =>
            {
                Color wood = Pal.Hex("#fffaf0"), shade = Pal.Hex("#ebe1cf"), line = Pal.Hex("#9c8c72");
                p.Fill((x, y) => Mathf.Abs(y - 0.07f) - 0.05f, Pal.Hex("#4f9a4a", 0.35f));
                for (int r = 0; r < 2; r++)
                {
                    float ry = r == 0 ? 0.3f : 0.62f;
                    Outlined(p, (x, y) => Sd.Box(x, y, 2f, ry, 2.1f, 0.035f), (x, y) => y < ry ? shade : wood, line, 0.014f);
                }
                for (int i = 0; i < 10; i++)
                {
                    float cx = 0.2f + i * 0.4f;
                    float[] picket = { cx - 0.08f, 0.1f, cx + 0.08f, 0.1f, cx + 0.08f, 0.76f, cx, 0.88f, cx - 0.08f, 0.76f };
                    Outlined(p, (x, y) => Sd.Poly(x, y, picket) - 0.012f, (x, y) => x > cx + 0.025f ? shade : wood, line, 0.014f);
                    p.FillCircle(cx, 0.3f, 0.012f, line);
                    p.FillCircle(cx, 0.62f, 0.012f, line);
                }
            }, 0.5f, 0f));

            // Meadow ground with gently curved mowing stripes.
            l.Add(Spec("bg_meadow", 1024, 384, p =>
            {
                Painter.Sdf ground = (x, y) => y - Ridge(x, 0.8f, 0.025f, 2.2f, 0.4f, 0.015f, 5f, 1f);
                Outlined(p, ground, (x, y) =>
                {
                    float stripe = Mathf.Repeat((y + 0.03f * Mathf.Sin(x * 1.3f)) * 6.5f, 1f);
                    return stripe < 0.5f ? Pal.Hex("#74c25f") : Pal.Hex("#6cb958");
                }, Pal.Hex("#559e4b"), 0.012f);
            }, 0.5f, 0f));

            // Tree: outlined canopy with flat light and shadow sides, and a few blossoms.
            l.Add(Spec("bg_tree", 256, 256, p =>
            {
                float[] trunk = { 0.44f, 0.0f, 0.56f, 0.0f, 0.535f, 0.42f, 0.465f, 0.42f };
                Outlined(p, (x, y) => Sd.Poly(x, y, trunk), (x, y) => x > 0.505f ? Pal.Hex("#74492f") : Pal.Hex("#8f5d3c"), Pal.Hex("#4e321f"), 0.014f);
                Painter.Sdf crown = (x, y) => Mathf.Min(Mathf.Min(Sd.Circle(x, y, 0.5f, 0.66f, 0.24f), Sd.Circle(x, y, 0.3f, 0.52f, 0.17f)),
                    Mathf.Min(Sd.Circle(x, y, 0.7f, 0.52f, 0.18f), Sd.Circle(x, y, 0.52f, 0.84f, 0.14f)));
                Outlined(p, crown, (x, y) =>
                {
                    if (Sd.Circle(x, y, 0.42f, 0.78f, 0.2f) < 0) return Pal.Hex("#74c064");
                    return y < 0.5f ? Pal.Hex("#479447") : Pal.Hex("#5aa956");
                }, Pal.Hex("#285f30"), 0.018f);
                float[][] blossoms = { new[] { 0.36f, 0.64f }, new[] { 0.6f, 0.74f }, new[] { 0.68f, 0.56f }, new[] { 0.46f, 0.88f }, new[] { 0.26f, 0.5f } };
                foreach (var b in blossoms)
                {
                    float bx = b[0], by = b[1];
                    p.FillCircle(bx, by, 0.028f, Pal.Hex("#b4566f"));
                    p.FillCircle(bx, by, 0.02f, Pal.Hex("#ffc6d4"));
                }
            }, 0.5f, 0f));

            // Bush: three outlined lobes with small daisies.
            l.Add(Spec("bg_bush", 256, 160, p =>
            {
                Painter.Sdf b = (x, y) => Mathf.Max(Mathf.Min(Mathf.Min(Sd.Circle(x, y, 0.45f, 0.24f, 0.27f), Sd.Circle(x, y, 0.85f, 0.36f, 0.3f)), Sd.Circle(x, y, 1.22f, 0.22f, 0.25f)), -y);
                Outlined(p, b, (x, y) => y > 0.42f || Sd.Circle(x, y, 0.75f, 0.5f, 0.2f) < 0 ? Pal.Hex("#6ab95d") : Pal.Hex("#4f9d4a"), Pal.Hex("#285f30"), 0.018f);
                float[][] daisies = { new[] { 0.42f, 0.3f }, new[] { 0.8f, 0.48f }, new[] { 1.05f, 0.26f }, new[] { 1.3f, 0.3f }, new[] { 0.62f, 0.16f } };
                for (int i = 0; i < daisies.Length; i++)
                {
                    float dx = daisies[i][0], dy = daisies[i][1];
                    Color petal = i % 2 == 0 ? Color.white : Pal.Hex("#fff3b0");
                    for (int k = 0; k < 5; k++)
                    {
                        float a = k * 72f * Mathf.Deg2Rad;
                        p.FillCircle(dx + Mathf.Sin(a) * 0.028f, dy + Mathf.Cos(a) * 0.028f, 0.022f, Pal.Hex("#8b8576"));
                        p.FillCircle(dx + Mathf.Sin(a) * 0.028f, dy + Mathf.Cos(a) * 0.028f, 0.017f, petal);
                    }
                    p.FillCircle(dx, dy, 0.016f, Pal.Hex("#e9a93a"));
                }
            }, 0.5f, 0f));

            // Front flower bed: the game's own flower shapes on stems, in the puzzle colors.
            l.Add(Spec("bg_flowerbed", 1024, 256, p =>
            {
                Color leaf = Pal.Hex("#4f9d48"), leafLine = Pal.Hex("#2b6431");
                string[] palette = { "#f2617f", "#f7b52c", "#3fa6e8", "#9d78e2", "#2fbf8c", "#ff8645" };
                for (int i = 0; i < 11; i++)
                {
                    float cx = 0.18f + i * 0.36f;
                    float h = 0.55f + 0.12f * Mathf.Sin(i * 1.7f);
                    int style = i % 4 == 3 ? 3 : i % 2;
                    Color col = Pal.Hex(palette[(i * 5) % palette.Length]);
                    Outlined(p, (x, y) => Sd.Segment(x, y, cx, 0f, cx + 0.02f * Mathf.Sin(i), h, 0.012f), (x, y) => leaf, leafLine, 0.008f);
                    float side = i % 2 == 0 ? 1f : -1f;
                    Outlined(p, (x, y) => Sd.Petal(x, y, cx, h * 0.35f, 0.16f, 0.07f, side * 55f), (x, y) => leaf, leafLine, 0.008f);
                    float r = 0.1f + 0.015f * (i % 3);
                    float k = r / 0.45f, fy = h;
                    Painter.Sdf head = (x, y) => PetalShape(style, 0.5f + (x - cx) / k, 0.5f + (y - fy) / k) * k;
                    Outlined(p, head, (x, y) => Color.Lerp(col, Color.white, 0.25f * Mathf.Clamp01(1f - Sd.Len(x - cx, y - fy) / r)), Darker(col, 0.55f), 0.01f);
                    p.FillCircle(cx, fy, r * 0.28f, Pal.Hex("#b8711f"));
                    p.FillCircle(cx, fy, r * 0.23f, Pal.Hex("#f2c14e"));
                }
                Outlined(p, (x, y) => y - Ridge(x, 0.14f, 0.04f, 3.1f, 0.2f, 0.02f, 7f, 1f), (x, y) => Pal.Hex("#4f9d48"), leafLine, 0.012f);
            }, 0.5f, 0f));

            // Foreground grass: evenly spaced outlined tufts.
            l.Add(Spec("bg_grass_front", 1024, 192, p =>
            {
                Color fill = Pal.Hex("#4d9d48"), light = Pal.Hex("#62b35a"), line = Pal.Hex("#2b6431");
                for (int i = 0; i < 18; i++)
                {
                    float cx = 0.15f + i * 0.3f;
                    float s = 0.8f + 0.25f * Mathf.Sin(i * 2.3f);
                    for (int b = -1; b <= 1; b++)
                    {
                        float bb = b;
                        Outlined(p, (x, y) => Sd.Petal(x, y, cx + bb * 0.05f, 0.05f, 0.55f * s * (b == 0 ? 1.15f : 0.85f), 0.09f, bb * 22f),
                            (x, y) => x < cx + bb * 0.05f ? light : fill, line, 0.01f);
                    }
                }
                Outlined(p, (x, y) => y - 0.16f, (x, y) => fill, line, 0.01f);
            }, 0.5f, 0f));

            l.Add(Spec("bg_flower_small", 64, 64, p =>
            {
                for (int i = 0; i < 5; i++)
                {
                    float a = i * 72f * Mathf.Deg2Rad;
                    p.FillCircle(0.5f + Mathf.Sin(a) * 0.2f, 0.5f + Mathf.Cos(a) * 0.2f, 0.2f, Pal.Gray(0.55f));
                    p.FillCircle(0.5f + Mathf.Sin(a) * 0.2f, 0.5f + Mathf.Cos(a) * 0.2f, 0.16f, Pal.Gray(0.97f));
                }
                p.FillCircle(0.5f, 0.5f, 0.13f, Pal.Hex("#b8711f"));
                p.FillCircle(0.5f, 0.5f, 0.1f, Pal.Hex("#f6c445"));
            }));
        }
    }
}
