namespace ButterflyGarden.Core
{
    /// <summary>
    /// Reusable garden shapes. Hedge cells (Void) inside the bounds become walls and bottlenecks.
    /// </summary>
    public static class LayoutTemplates
    {
        public const int Full = 0, RoundedCorners = 1, Pond = 2, Notched = 3, Hourglass = 4, TwinGardens = 5, Ring = 6, Hedgerows = 7;
        public const int Count = 8;

        public static readonly string[] Names = { "Open Lawn", "Soft Corners", "Lily Pond", "Notched Beds", "Hourglass", "Twin Gardens", "Ring Path", "Hedgerows" };

        public static bool[] Build(int template, int w, int h, Rng rng)
        {
            var g = new bool[w * h];
            for (int i = 0; i < g.Length; i++) g[i] = true;
            void Cut(int x, int y) { if (x >= 0 && y >= 0 && x < w && y < h) g[y * w + x] = false; }

            switch (template)
            {
                case RoundedCorners:
                    Cut(0, 0); Cut(w - 1, 0); Cut(0, h - 1); Cut(w - 1, h - 1);
                    break;
                case Pond:
                {
                    int cx = w / 2, cy = h / 2;
                    Cut(cx, cy); Cut(cx, cy - 1);
                    if (w % 2 == 0) { Cut(cx - 1, cy); Cut(cx - 1, cy - 1); }
                    break;
                }
                case Notched:
                    Cut(0, h - 1); Cut(1, h - 1); Cut(0, h - 2);
                    Cut(w - 1, 0); Cut(w - 2, 0); Cut(w - 1, 1);
                    break;
                case Hourglass:
                {
                    int my = h / 2;
                    Cut(0, my); Cut(w - 1, my);
                    if (w >= 6) { Cut(1, my); }
                    break;
                }
                case TwinGardens:
                {
                    int my = h / 2;
                    int bridgeA = rng.Range(0, w), bridgeB = (bridgeA + w / 2) % w;
                    for (int x = 0; x < w; x++) if (x != bridgeA && x != bridgeB) Cut(x, my);
                    break;
                }
                case Ring:
                {
                    int x0 = w / 2 - 1, y0 = h / 2 - 1;
                    int iw = w >= 7 ? 3 : 2, ih = h >= 8 ? 3 : 2;
                    for (int y = y0; y < y0 + ih; y++)
                        for (int x = x0; x < x0 + iw; x++)
                            if (x > 0 && x < w - 1 && y > 0 && y < h - 1) Cut(x, y);
                    break;
                }
                case Hedgerows:
                {
                    int cuts = 2 + (w * h) / 22;
                    for (int i = 0; i < cuts; i++) Cut(rng.Range(1, w - 1), rng.Range(1, h - 1));
                    break;
                }
            }
            return g;
        }
    }
}
