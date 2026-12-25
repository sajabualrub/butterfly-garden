using ButterflyGarden.Game.Art;
using UnityEngine;

namespace ButterflyGarden.Game
{
    public static class SortOrder
    {
        public const int Sky = -100, Sun = -98, SkyButterflies = -97, Clouds = -96, HillsFar = -95, HillsMid = -94, Trees = -93, Fence = -92, Meadow = -91, Bushes = -90, Petals = -89, FlowerBed = -61, GrassFront = -60;
        public const int BoardShadow = -30, TileBorder = -20, Tile = -19, TileDecor = -18, Hedge = -15, Obstacle = -12;
        public const int FlowerLeaves = -8, FlowerGlow = -7, Petals2 = -6, FlowerCenter = -5, Slots = -4;
        public const int HintRing = 0, Butterfly = 10, Flying = 200, Effects = 300;
    }

    public static class SpriteUtil
    {
        public static SpriteRenderer Make(string name, Transform parent, string sprite, int order, Color? color = null, float scale = 1f)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localScale = Vector3.one * scale;
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = ArtLibrary.Get(sprite);
            sr.sortingOrder = order;
            if (color.HasValue) sr.color = color.Value;
            return sr;
        }

        public static void SetAlpha(SpriteRenderer sr, float a)
        {
            var c = sr.color; c.a = a; sr.color = c;
        }
    }
}
