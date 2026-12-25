using System;
using UnityEngine;

namespace ButterflyGarden.Game.Art
{
    /// <summary>
    /// Small CPU vector painter: fills signed-distance shapes with anti-aliased edges and
    /// per-pixel shading. Coordinates are in units of the texture's shorter side, y up.
    /// </summary>
    public sealed class Painter
    {
        public delegate float Sdf(float x, float y);
        public delegate Color Shade(float x, float y);

        public readonly int W, H;
        public readonly float S;
        readonly Color[] _px;

        public Painter(int w, int h)
        {
            W = w; H = h;
            S = Mathf.Min(w, h);
            _px = new Color[w * h];
        }

        public float MaxX => W / S;
        public float MaxY => H / S;

        public void Fill(Sdf sdf, Color color, float blur = 0f, float opacity = 1f)
            => Fill(sdf, (x, y) => color, blur, opacity, 0, 0, MaxX, MaxY);

        public void Fill(Sdf sdf, Shade shade, float blur = 0f, float opacity = 1f)
            => Fill(sdf, shade, blur, opacity, 0, 0, MaxX, MaxY);

        public void Fill(Sdf sdf, Color color, float blur, float opacity, float x0, float y0, float x1, float y1)
            => Fill(sdf, (x, y) => color, blur, opacity, x0, y0, x1, y1);

        public void Fill(Sdf sdf, Shade shade, float blur, float opacity, float x0, float y0, float x1, float y1)
        {
            int px0 = Mathf.Clamp((int)(x0 * S) - 2, 0, W), px1 = Mathf.Clamp((int)(x1 * S) + 2, 0, W);
            int py0 = Mathf.Clamp((int)(y0 * S) - 2, 0, H), py1 = Mathf.Clamp((int)(y1 * S) + 2, 0, H);
            float ramp = 1f / S + blur;
            for (int py = py0; py < py1; py++)
            {
                float y = (py + 0.5f) / S;
                int row = py * W;
                for (int px = px0; px < px1; px++)
                {
                    float x = (px + 0.5f) / S;
                    float d = sdf(x, y);
                    float cov = 0.5f - d / ramp;
                    if (cov <= 0f) continue;
                    if (cov > 1f) cov = 1f;
                    Color c = shade(x, y);
                    Blend(row + px, c, c.a * cov * opacity);
                }
            }
        }

        public void FillCircle(float cx, float cy, float r, Color c, float blur = 0f, float opacity = 1f)
            => Fill((x, y) => Sd.Circle(x, y, cx, cy, r), (x, y) => c, blur, opacity, cx - r - blur * 2, cy - r - blur * 2, cx + r + blur * 2, cy + r + blur * 2);

        void Blend(int i, Color c, float a)
        {
            Color d = _px[i];
            float outA = a + d.a * (1f - a);
            if (outA <= 1e-5f) return;
            float k = d.a * (1f - a);
            _px[i] = new Color((c.r * a + d.r * k) / outA, (c.g * a + d.g * k) / outA, (c.b * a + d.b * k) / outA, outA);
        }

        /// <summary>Multiplies alpha by a mask shape (keeps only what lies inside).</summary>
        public void Mask(Sdf sdf)
        {
            float ramp = 1f / S;
            for (int py = 0; py < H; py++)
                for (int px = 0; px < W; px++)
                {
                    float cov = Mathf.Clamp01(0.5f - sdf((px + 0.5f) / S, (py + 0.5f) / S) / ramp);
                    int i = py * W + px;
                    var c = _px[i];
                    c.a *= cov;
                    _px[i] = c;
                }
        }

        public Texture2D ToTexture(string name)
        {
            var t = new Texture2D(W, H, TextureFormat.RGBA32, false) { name = name, wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
            // Bleed color into transparent pixels so bilinear filtering never shows dark fringes.
            var outPx = new Color[_px.Length];
            for (int i = 0; i < _px.Length; i++)
            {
                var c = _px[i];
                outPx[i] = c.a > 0.004f ? c : new Color(c.r, c.g, c.b, 0f);
            }
            t.SetPixels(outPx);
            t.Apply(false, false);
            return t;
        }

        public Color[] Pixels => _px;
    }

    /// <summary>Signed distance functions (negative inside).</summary>
    public static class Sd
    {
        public static float Len(float x, float y) => Mathf.Sqrt(x * x + y * y);
        public static float Circle(float x, float y, float cx, float cy, float r) => Len(x - cx, y - cy) - r;
        public static float Ring(float x, float y, float cx, float cy, float r, float t) => Mathf.Abs(Circle(x, y, cx, cy, r)) - t;

        public static void Rot(ref float x, ref float y, float cx, float cy, float deg)
        {
            float a = -deg * Mathf.Deg2Rad, cs = Mathf.Cos(a), sn = Mathf.Sin(a);
            float dx = x - cx, dy = y - cy;
            x = dx * cs - dy * sn;
            y = dx * sn + dy * cs;
        }

        public static float Ellipse(float x, float y, float cx, float cy, float rx, float ry, float deg = 0f)
        {
            Rot(ref x, ref y, cx, cy, deg);
            float k = Len(x / rx, y / ry);
            return (k - 1f) * Mathf.Min(rx, ry);
        }

        public static float Box(float x, float y, float cx, float cy, float hw, float hh, float r = 0f, float deg = 0f)
        {
            Rot(ref x, ref y, cx, cy, deg);
            float qx = Mathf.Abs(x) - hw + r, qy = Mathf.Abs(y) - hh + r;
            return Len(Mathf.Max(qx, 0), Mathf.Max(qy, 0)) + Mathf.Min(Mathf.Max(qx, qy), 0) - r;
        }

        public static float Segment(float x, float y, float ax, float ay, float bx, float by, float r)
        {
            float pax = x - ax, pay = y - ay, bax = bx - ax, bay = by - ay;
            float h = Mathf.Clamp01((pax * bax + pay * bay) / (bax * bax + bay * bay + 1e-9f));
            return Len(pax - bax * h, pay - bay * h) - r;
        }

        /// <summary>Pointed lens-shaped petal along its local +y axis, base at (cx,cy).</summary>
        public static float Petal(float x, float y, float cx, float cy, float length, float width, float deg)
        {
            Rot(ref x, ref y, cx, cy, deg);
            y -= length * 0.5f;
            float L = length * 0.5f, w = width * 0.5f;
            float R = (L * L + w * w) / (2f * w);
            float off = R - w;
            return Mathf.Max(Circle(x, y, -off, 0, R), Circle(x, y, off, 0, R));
        }

        public static float Star(float x, float y, float cx, float cy, float r, float inner, int points, float deg = 0f, float round = 0f)
        {
            Rot(ref x, ref y, cx, cy, deg);
            float a = Mathf.Atan2(x, y);
            float seg = Mathf.PI * 2f / points;
            float t = Mathf.Repeat(a, seg) / seg;           // 0..1 within a point
            float f = Mathf.Abs(t - 0.5f) * 2f;               // 1 at tips, 0 between
            float rr = Mathf.Lerp(inner, r, f * f * (3 - 2 * f));
            return (Len(x, y) - rr) * 0.8f - round;
        }

        public static float Union(float a, float b) => Mathf.Min(a, b);
        public static float Inter(float a, float b) => Mathf.Max(a, b);
        public static float Sub(float a, float b) => Mathf.Max(a, -b);

        public static float SmoothUnion(float a, float b, float k)
        {
            float h = Mathf.Clamp01(0.5f + 0.5f * (b - a) / k);
            return Mathf.Lerp(b, a, h) - k * h * (1f - h);
        }

        /// <summary>Signed distance to a polygon (points as x0,y0,x1,y1,...).</summary>
        public static float Poly(float x, float y, float[] p)
        {
            int n = p.Length / 2;
            float d = float.MaxValue;
            float s = 1f;
            for (int i = 0, j = n - 1; i < n; j = i, i++)
            {
                float vix = p[i * 2], viy = p[i * 2 + 1], vjx = p[j * 2], vjy = p[j * 2 + 1];
                float ex = vjx - vix, ey = vjy - viy, wx = x - vix, wy = y - viy;
                float h = Mathf.Clamp01((wx * ex + wy * ey) / (ex * ex + ey * ey));
                float bx = wx - ex * h, by = wy - ey * h;
                d = Mathf.Min(d, bx * bx + by * by);
                bool c1 = y >= viy, c2 = y < vjy, c3 = ex * wy > ey * wx;
                if ((c1 && c2 && c3) || (!c1 && !c2 && !c3)) s = -s;
            }
            return s * Mathf.Sqrt(d);
        }

        /// <summary>Ring arc between two angles (degrees, counterclockwise from +x).</summary>
        public static float Arc(float x, float y, float cx, float cy, float r, float t, float a0, float a1)
        {
            float dx = x - cx, dy = y - cy;
            float ang = Mathf.Atan2(dy, dx) * Mathf.Rad2Deg;
            float span = Mathf.Repeat(a1 - a0, 360f);
            float rel = Mathf.Repeat(ang - a0, 360f);
            if (rel <= span) return Mathf.Abs(Len(dx, dy) - r) - t;
            float e0x = cx + Mathf.Cos(a0 * Mathf.Deg2Rad) * r, e0y = cy + Mathf.Sin(a0 * Mathf.Deg2Rad) * r;
            float e1x = cx + Mathf.Cos(a1 * Mathf.Deg2Rad) * r, e1y = cy + Mathf.Sin(a1 * Mathf.Deg2Rad) * r;
            return Mathf.Min(Len(x - e0x, y - e0y), Len(x - e1x, y - e1y)) - t;
        }
    }

    public static class Pal
    {
        public static Color Hex(string hex, float a = 1f)
        {
            ColorUtility.TryParseHtmlString(hex, out var c);
            c.a = a;
            return c;
        }

        public static Color Gray(float v, float a = 1f) => new Color(v, v, v, a);

        public static float Hash(float x, float y)
        {
            float h = Mathf.Sin(x * 127.1f + y * 311.7f) * 43758.5453f;
            return h - Mathf.Floor(h);
        }

        public static float Noise(float x, float y)
        {
            float ix = Mathf.Floor(x), iy = Mathf.Floor(y), fx = x - ix, fy = y - iy;
            float a = Hash(ix, iy), b = Hash(ix + 1, iy), c = Hash(ix, iy + 1), d = Hash(ix + 1, iy + 1);
            float ux = fx * fx * (3 - 2 * fx), uy = fy * fy * (3 - 2 * fy);
            return Mathf.Lerp(Mathf.Lerp(a, b, ux), Mathf.Lerp(c, d, ux), uy);
        }
    }
}
