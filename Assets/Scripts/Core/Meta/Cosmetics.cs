using System.Collections.Generic;

namespace ButterflyGarden.Core
{
    public enum CosmeticKind { Wings, Flower }

    public sealed class CosmeticDef
    {
        public string id, name, description;
        public CosmeticKind kind;
        public int cost;
        public int styleIndex;   // art style index for the renderer
    }

    public static class CosmeticCatalog
    {
        public static readonly List<CosmeticDef> All = new List<CosmeticDef>
        {
            new CosmeticDef { id = "wings_classic", name = "Meadow Wings", kind = CosmeticKind.Wings, cost = 0, styleIndex = 0, description = "Soft classic wings." },
            new CosmeticDef { id = "wings_dotted", name = "Dewdrop Wings", kind = CosmeticKind.Wings, cost = 120, styleIndex = 1, description = "Speckled with morning dew." },
            new CosmeticDef { id = "wings_striped", name = "Tiger Wings", kind = CosmeticKind.Wings, cost = 200, styleIndex = 2, description = "Bold veined stripes." },
            new CosmeticDef { id = "wings_stardust", name = "Stardust Wings", kind = CosmeticKind.Wings, cost = 350, styleIndex = 3, description = "Glittering night sky." },
            new CosmeticDef { id = "wings_lace", name = "Lacewing", kind = CosmeticKind.Wings, cost = 500, styleIndex = 4, description = "Delicate lace edges." },
            new CosmeticDef { id = "flower_daisy", name = "Daisy", kind = CosmeticKind.Flower, cost = 0, styleIndex = 0, description = "A cheerful daisy." },
            new CosmeticDef { id = "flower_tulip", name = "Tulip Cup", kind = CosmeticKind.Flower, cost = 150, styleIndex = 1, description = "Rounded tulip petals." },
            new CosmeticDef { id = "flower_lotus", name = "Lotus", kind = CosmeticKind.Flower, cost = 300, styleIndex = 2, description = "Layered pointed petals." },
            new CosmeticDef { id = "flower_star", name = "Starbloom", kind = CosmeticKind.Flower, cost = 450, styleIndex = 3, description = "A five-pointed bloom." },
        };

        public static CosmeticDef Get(string id) => All.Find(c => c.id == id);
    }

    public sealed class CosmeticService
    {
        readonly SaveSystem _save;
        readonly Wallet _wallet;

        public CosmeticService(SaveSystem save, Wallet wallet) { _save = save; _wallet = wallet; }

        CosmeticData D => _save.Data.cosmetics;

        public bool IsOwned(string id)
        {
            var def = CosmeticCatalog.Get(id);
            return def != null && (def.cost == 0 || D.owned.Contains(id));
        }

        public int OwnedCount
        {
            get { int n = 0; foreach (var c in CosmeticCatalog.All) if (c.cost > 0 && IsOwned(c.id)) n++; return n; }
        }

        public string Equipped(CosmeticKind k) => k == CosmeticKind.Wings ? D.wings : D.flower;

        public CosmeticDef EquippedDef(CosmeticKind k) => CosmeticCatalog.Get(Equipped(k)) ?? CosmeticCatalog.All.Find(c => c.kind == k && c.cost == 0);

        public bool TryBuy(string id)
        {
            var def = CosmeticCatalog.Get(id);
            if (def == null || IsOwned(id)) return false;
            if (!_wallet.TrySpend(def.cost, "Cosmetic: " + def.name)) return false;
            D.owned.Add(id);
            _save.Save();
            return true;
        }

        public bool Equip(string id)
        {
            var def = CosmeticCatalog.Get(id);
            if (def == null || !IsOwned(id)) return false;
            if (def.kind == CosmeticKind.Wings) D.wings = id; else D.flower = id;
            _save.Save();
            return true;
        }

        /// <summary>Gives the cheapest locked cosmetic for free (daily reward). Null if everything is owned.</summary>
        public string GrantCheapestLocked(string reasonKey)
        {
            CosmeticDef best = null;
            foreach (var c in CosmeticCatalog.All)
                if (!IsOwned(c.id) && (best == null || c.cost < best.cost)) best = c;
            if (best == null) return null;
            D.owned.Add(best.id);
            _save.Save();
            return best.id;
        }
    }
}
