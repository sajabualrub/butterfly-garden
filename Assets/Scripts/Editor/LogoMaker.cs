using System;
using System.Collections.Generic;
using System.IO;
using ButterflyGarden.Game;
using ButterflyGarden.Game.Art;
using UnityEditor;
using UnityEngine;

namespace ButterflyGarden.EditorTools
{
    /// <summary>
    /// Paints the Butterfly Garden title logo: playful outlined lettering ("Butterfly" in rose,
    /// "Garden" in gold on a leafy ribbon) with a butterfly perched on the title and flowers at the ends.
    /// Letters are rasterized from Unity's built-in font, then styled here (gradient, thick outline,
    /// highlight, shadow), so the result is an original image with no external assets.
    /// </summary>
    public static class LogoMaker
    {
        public const string LogoPath = "Assets/Resources/Art/logo.png";
        public const string SplashPath = "Assets/Art/AppIcon/splash_logo.png";
        const int W = 1400, H = 900;

        [MenuItem("Butterfly Garden/Make Logo")]
        public static void Make()
        {
            var font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            var line1 = RasterText(font, "Butterfly", 245, W, H, 700, 590, true);
            var line2 = RasterText(font, "Garden", 215, W, H, 700, 270, false);

            var p = new Painter(W, H);
            float S = p.S;   // units: 1 = H pixels

            // --- Ribbon behind "Garden": a curved leafy banner with folded tails.
            Painter.Sdf ribbonBody = (x, y) =>
            {
                float cx = x - 0.5f * W / S;
                float curve = 0.04f * (cx * cx);
                return Sd.Box(x, y - curve, 0.5f * W / S, 0.37f, 0.55f, 0.12f, 0.06f);
            };
            Painter.Sdf tails = (x, y) => Mathf.Min(
                Sd.Poly(x, y, new[] { 0.03f, 0.43f, 0.3f, 0.43f, 0.3f, 0.23f, 0.03f, 0.23f, 0.12f, 0.33f }),
                Sd.Poly(x, y, new[] { 1.53f, 0.43f, 1.26f, 0.43f, 1.26f, 0.23f, 1.53f, 0.23f, 1.44f, 0.33f }));
            p.Fill((x, y) => Mathf.Min(ribbonBody(x, y + 0.02f), tails(x, y + 0.02f)) - 0.01f, Pal.Gray(0f, 0.25f), 0.02f);
            p.Fill((x, y) => tails(x, y) - 0.012f, Pal.Hex("#1f5126"));
            p.Fill(tails, (x, y) => Color.Lerp(Pal.Hex("#2f7c37"), Pal.Hex("#4fa04a"), (y - 0.23f) / 0.2f));
            p.Fill((x, y) => ribbonBody(x, y) - 0.014f, Pal.Hex("#1f5126"));
            p.Fill(ribbonBody, (x, y) => Color.Lerp(Pal.Hex("#3f9a45"), Pal.Hex("#7cc966"), Mathf.Clamp01((y - 0.27f) / 0.2f)));
            p.Fill((x, y) => Mathf.Max(ribbonBody(x, y), -(y - 0.44f)), Pal.Gray(1f, 0.18f));
            // Little leaves along the ribbon edges.
            for (int i = 0; i < 12; i++)
            {
                float lx = 0.3f + i * 0.087f, ly = (i % 2 == 0 ? 0.5f : 0.24f) + 0.04f * Mathf.Pow(lx - 0.5f * W / S, 2);
                float ang = i % 2 == 0 ? 20f + i * 7f : 160f + i * 5f;
                p.Fill((x, y) => Sd.Petal(x, y, lx, ly, 0.08f, 0.045f, ang) - 0.006f, Pal.Hex("#1f5126"), 0f, 1f, lx - 0.1f, ly - 0.1f, lx + 0.1f, ly + 0.1f);
                p.Fill((x, y) => Sd.Petal(x, y, lx, ly, 0.08f, 0.045f, ang), Pal.Hex("#8fd16b"), 0f, 1f, lx - 0.1f, ly - 0.1f, lx + 0.1f, ly + 0.1f);
            }

            // --- Lettering.
            StyleText(p, line2, 16, 6, Pal.Hex("#7a3d00"), Pal.Hex("#fff3a6"), Pal.Hex("#f5a524"));
            StyleText(p, line1, 20, 8, Pal.Hex("#5e1834"), Pal.Hex("#ffb3cb"), Pal.Hex("#e8467a"));

            // --- Flowers at the ribbon ends.
            DrawFlower(p, 0.13f, 0.2f, 0.1f, ArtLibrary.PuzzleColor(3), 1);
            DrawFlower(p, 1.43f, 0.21f, 0.11f, ArtLibrary.PuzzleColor(2), 0);
            DrawFlower(p, 1.29f, 0.11f, 0.065f, ArtLibrary.PuzzleColor(1), 0);

            // --- Butterflies dancing above the title.
            DrawButterfly(p, 0.15f, 0.86f, 0.13f, -18f, ArtLibrary.PuzzleColor(2));
            DrawButterfly(p, 1.42f, 0.88f, 0.085f, 24f, ArtLibrary.PuzzleColor(4));

            // Sparkles.
            foreach (var s in new[] { new Vector3(0.05f, 0.6f, 0.035f), new Vector3(1.45f, 0.62f, 0.03f), new Vector3(0.82f, 0.95f, 0.025f), new Vector3(0.36f, 0.08f, 0.025f) })
            {
                var sp = s;
                p.Fill((x, y) => Sd.Star(x, y, sp.x, sp.y, sp.z * 1.6f, sp.z * 0.25f, 4) - 0.004f, Pal.Hex("#b07800"), 0f, 1f, sp.x - 0.08f, sp.y - 0.08f, sp.x + 0.08f, sp.y + 0.08f);
                p.Fill((x, y) => Sd.Star(x, y, sp.x, sp.y, sp.z * 1.6f, sp.z * 0.25f, 4), Pal.Hex("#fff4b3"), 0f, 1f, sp.x - 0.08f, sp.y - 0.08f, sp.x + 0.08f, sp.y + 0.08f);
            }

            var tex = p.ToTexture("logo");
            Directory.CreateDirectory(Path.GetDirectoryName(LogoPath));
            File.WriteAllBytes(LogoPath, tex.EncodeToPNG());
            Directory.CreateDirectory(Path.GetDirectoryName(SplashPath));
            File.WriteAllBytes(SplashPath, tex.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(tex);
            AssetDatabase.Refresh();

            var imp = (TextureImporter)AssetImporter.GetAtPath(LogoPath);
            imp.textureType = TextureImporterType.Sprite;
            imp.spriteImportMode = SpriteImportMode.Single;
            imp.mipmapEnabled = false;
            imp.alphaIsTransparency = true;
            imp.textureCompression = TextureImporterCompression.Uncompressed;
            imp.spritePixelsPerUnit = 100;
            imp.SetPlatformTextureSettings(new TextureImporterPlatformSettings
            {
                name = "Android", overridden = true, format = TextureImporterFormat.ASTC_4x4, maxTextureSize = 1024, compressionQuality = 100,
            });
            imp.SaveAndReimport();

            var simp = (TextureImporter)AssetImporter.GetAtPath(SplashPath);
            simp.textureType = TextureImporterType.Sprite;
            simp.mipmapEnabled = false;
            simp.alphaIsTransparency = true;
            simp.textureCompression = TextureImporterCompression.Uncompressed;
            simp.SaveAndReimport();
            Debug.Log("Butterfly Garden: logo written to " + LogoPath);
        }

        /// <summary>Applies the logo style to a text coverage mask.</summary>
        static void StyleText(Painter p, float[] mask, float outlinePx, float shadowPx, Color outline, Color top, Color bottom)
        {
            var px = p.Pixels;
            var dist = DistanceOutside(mask, W, H);
            // Find text vertical extent for the gradient.
            int minY = H, maxY = 0;
            for (int y = 0; y < H; y++) for (int x = 0; x < W; x++) if (mask[y * W + x] > 0.5f) { minY = Mathf.Min(minY, y); maxY = Mathf.Max(maxY, y); }
            float span = Mathf.Max(1, maxY - minY);

            // Shadow, outline, fill, highlight (each composited over what is already there).
            for (int y = 0; y < H; y++)
                for (int x = 0; x < W; x++)
                {
                    int i = y * W + x;
                    int sy = y + (int)shadowPx, sx = x - (int)(shadowPx * 0.5f);
                    float sh = 0;
                    if (sy < H && sx >= 0)
                    {
                        float d = dist[sy * W + sx];
                        sh = Mathf.Clamp01(outlinePx + 1f - d);
                    }
                    if (sh > 0) Over(px, i, new Color(0.15f, 0.08f, 0.15f, 0.35f * sh));
                }
            for (int i = 0; i < px.Length; i++)
            {
                float o = Mathf.Clamp01(outlinePx + 0.5f - dist[i]);
                if (o > 0) Over(px, i, new Color(outline.r, outline.g, outline.b, o));
            }
            for (int y = 0; y < H; y++)
                for (int x = 0; x < W; x++)
                {
                    int i = y * W + x;
                    float m = mask[i];
                    if (m <= 0) continue;
                    float t = Mathf.Clamp01((y - minY) / span);
                    Color c = Color.Lerp(bottom, top, Mathf.SmoothStep(0, 1, t));
                    // Glossy band on the upper part of the letters.
                    if (t > 0.62f && t < 0.86f) c = Color.Lerp(c, Color.white, 0.35f * Mathf.Sin((t - 0.62f) / 0.24f * Mathf.PI));
                    c.a = m;
                    Over(px, i, c);
                }
        }

        static void Over(Color[] px, int i, Color c)
        {
            Color d = px[i];
            float a = c.a, outA = a + d.a * (1 - a);
            if (outA <= 1e-5f) return;
            float k = d.a * (1 - a);
            px[i] = new Color((c.r * a + d.r * k) / outA, (c.g * a + d.g * k) / outA, (c.b * a + d.b * k) / outA, outA);
        }

        /// <summary>Approximate Euclidean distance (pixels) from each pixel to the text (two-pass chamfer).</summary>
        static float[] DistanceOutside(float[] mask, int w, int h)
        {
            const float INF = 1e9f, D1 = 1f, D2 = 1.4142f;
            var d = new float[w * h];
            for (int i = 0; i < d.Length; i++) d[i] = mask[i] >= 0.5f ? 0f : (mask[i] > 0f ? 0.5f - mask[i] + 0.5f : INF);
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    int i = y * w + x;
                    float v = d[i];
                    if (x > 0) v = Mathf.Min(v, d[i - 1] + D1);
                    if (y > 0)
                    {
                        v = Mathf.Min(v, d[i - w] + D1);
                        if (x > 0) v = Mathf.Min(v, d[i - w - 1] + D2);
                        if (x < w - 1) v = Mathf.Min(v, d[i - w + 1] + D2);
                    }
                    d[i] = v;
                }
            for (int y = h - 1; y >= 0; y--)
                for (int x = w - 1; x >= 0; x--)
                {
                    int i = y * w + x;
                    float v = d[i];
                    if (x < w - 1) v = Mathf.Min(v, d[i + 1] + D1);
                    if (y < h - 1)
                    {
                        v = Mathf.Min(v, d[i + w] + D1);
                        if (x < w - 1) v = Mathf.Min(v, d[i + w + 1] + D2);
                        if (x > 0) v = Mathf.Min(v, d[i + w - 1] + D2);
                    }
                    d[i] = v;
                }
            return d;
        }

        /// <summary>
        /// Rasterizes a line of text into a coverage mask (y up) centered at (cx, baselineY), with a playful
        /// per-letter bounce. Glyphs are read from the font atlas, which is blitted to a readable texture.
        /// </summary>
        static float[] RasterText(Font font, string text, int size, int w, int h, float cx, float baseY, bool bounce)
        {
            font.RequestCharactersInTexture(text, size, FontStyle.Bold);
            var atlasSrc = font.material.mainTexture;
            var rt = RenderTexture.GetTemporary(atlasSrc.width, atlasSrc.height, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.Linear);
            Graphics.Blit(atlasSrc, rt);
            var prev = RenderTexture.active;
            RenderTexture.active = rt;
            var atlas = new Texture2D(rt.width, rt.height, TextureFormat.RGBA32, false, true);
            atlas.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0);
            atlas.Apply();
            RenderTexture.active = prev;
            RenderTexture.ReleaseTemporary(rt);

            var infos = new List<CharacterInfo>();
            float total = 0;
            float tracking = size * 0.02f;
            foreach (char ch in text)
            {
                font.GetCharacterInfo(ch, out var ci, size, FontStyle.Bold);
                infos.Add(ci);
                total += ci.advance + tracking;
            }
            var mask = new float[w * h];
            float penX = cx - total / 2f;
            for (int k = 0; k < infos.Count; k++)
            {
                var ci = infos[k];
                float dy = bounce ? Mathf.Sin(k * 1.3f) * size * 0.05f : Mathf.Sin(k * 1.1f + 0.5f) * size * 0.035f;
                float scale = 1f + (bounce ? 0.04f * Mathf.Cos(k * 1.7f) : 0f);
                int gx0 = Mathf.FloorToInt(penX + ci.minX * scale), gx1 = Mathf.CeilToInt(penX + ci.maxX * scale);
                int gy0 = Mathf.FloorToInt(baseY + dy + ci.minY * scale), gy1 = Mathf.CeilToInt(baseY + dy + ci.maxY * scale);
                float gw = Mathf.Max(1, (ci.maxX - ci.minX) * scale), gh = Mathf.Max(1, (ci.maxY - ci.minY) * scale);
                for (int y = Mathf.Max(0, gy0); y < Mathf.Min(h, gy1); y++)
                    for (int x = Mathf.Max(0, gx0); x < Mathf.Min(w, gx1); x++)
                    {
                        float u = (x + 0.5f - (penX + ci.minX * scale)) / gw;
                        float v = (y + 0.5f - (baseY + dy + ci.minY * scale)) / gh;
                        if (u < 0 || u > 1 || v < 0 || v > 1) continue;
                        // Bilinear blend of the four corner UVs handles flipped/rotated glyphs in the atlas.
                        Vector2 bottom = Vector2.Lerp(ci.uvBottomLeft, ci.uvBottomRight, u);
                        Vector2 top = Vector2.Lerp(ci.uvTopLeft, ci.uvTopRight, u);
                        Vector2 uv = Vector2.Lerp(bottom, top, v);
                        float a = atlas.GetPixelBilinear(uv.x, uv.y).a;
                        int i = y * w + x;
                        mask[i] = Mathf.Max(mask[i], a);
                    }
                penX += (ci.advance + tracking) * scale;
            }
            UnityEngine.Object.DestroyImmediate(atlas);
            return mask;
        }

        static void DrawFlower(Painter p, float cx, float cy, float r, Color color, int style)
        {
            float k = r / 0.45f;
            Painter.Sdf petals = (x, y) => ArtCatalog.PetalShape(style, 0.5f + (x - cx) / k, 0.5f + (y - cy) / k) * k;
            float b = r + 0.05f;
            p.Fill((x, y) => petals(x, y) - 0.008f, Pal.Hex("#3b2a3f"), 0f, 1f, cx - b, cy - b, cx + b, cy + b);
            p.Fill(petals, (x, y) => Color.Lerp(color, Color.white, 0.3f * Mathf.Clamp01(1f - Sd.Len(x - cx, y - cy) / r)), 0f, 1f, cx - b, cy - b, cx + b, cy + b);
            p.FillCircle(cx, cy, r * 0.28f, Pal.Hex("#e39a2d"));
            p.FillCircle(cx - r * 0.07f, cy + r * 0.07f, r * 0.1f, Pal.Hex("#fbe1a0"));
        }

        static void DrawButterfly(Painter p, float cx, float cy, float size, float deg, Color color)
        {
            float b = size * 1.6f;
            foreach (int side in new[] { -1, 1 })
            {
                int sd = side;
                Painter.Sdf wing = (x, y) =>
                {
                    Sd.Rot(ref x, ref y, cx, cy, deg);
                    return ArtCatalog.Wing(x * sd / size + 0.04f, y / size + 0.5f) * size;
                };
                p.Fill((x, y) => wing(x, y) - 0.008f, Pal.Hex("#2a1a33"), 0f, 1f, cx - b, cy - b, cx + b, cy + b);
                p.Fill(wing, (x, y) => Color.Lerp(color, Color.white, 0.3f), 0f, 1f, cx - b, cy - b, cx + b, cy + b);
                Painter.Sdf spot = (x, y) =>
                {
                    Sd.Rot(ref x, ref y, cx, cy, deg);
                    return Sd.Circle(x * sd, y, size * 0.62f, size * 0.25f, size * 0.07f);
                };
                p.Fill(spot, Color.white, 0f, 1f, cx - b, cy - b, cx + b, cy + b);
            }
            Painter.Sdf body = (x, y) =>
            {
                Sd.Rot(ref x, ref y, cx, cy, deg);
                float d = Sd.Ellipse(x, y, 0, -size * 0.02f, size * 0.07f, size * 0.36f);
                d = Mathf.Min(d, Sd.Segment(x, y, -size * 0.03f, size * 0.3f, -size * 0.16f, size * 0.56f, size * 0.022f));
                return Mathf.Min(d, Sd.Segment(x, y, size * 0.03f, size * 0.3f, size * 0.16f, size * 0.56f, size * 0.022f));
            };
            p.Fill(body, Pal.Hex("#2a1a33"), 0f, 1f, cx - b, cy - b, cx + b, cy + b);
        }
    }
}
