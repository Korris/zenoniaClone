using System;
using System.Collections.Generic;
using System.Globalization;

namespace ZenoniaProto.Rpg
{
    /// <summary>One Star Gem top-up pack of the Star Gem Center (ChatGPT approved table 06/12, docs/reference/ui/star-gem-shop/fantasy/star-gem-fantasy-chatgpt-spec-and-scores.txt).</summary>
    public sealed class StarGemPack
    {
        public readonly string Sku;
        /// <summary>Gems bought, the regular bonus on top, and the fallback price in VND shown until a store price is known.</summary>
        public readonly int BaseGems, Bonus, FallbackVnd;
        /// <summary>Art piece of the pack (ro-soft star-gem-pack-*).</summary>
        public readonly string Art;

        public StarGemPack(string sku, int baseGems, int bonus, int vnd, string art) { Sku = sku; BaseGems = baseGems; Bonus = bonus; FallbackVnd = vnd; Art = art; }

        /// <summary>Gems of a regular purchase (base + bonus).</summary>
        public int RegularTotal { get { return BaseGems + Bonus; } }
        /// <summary>Gems of the first purchase of this pack: the BASE doubled, the regular bonus does not stack (ChatGPT table: 500 pack first time = 1,000).</summary>
        public int FirstPurchaseTotal { get { return BaseGems * 2; } }
    }

    /// <summary>
    /// The Star Gem top-up catalog (display side) and the hook phase 02 (real IAP / PC top-up) plugs into. user 06/12: "giá lấy theo store":
    /// once a store answers, its localized price string replaces the VND fallback (StorePrice); buying goes through Purchase, a stub until then.
    /// The server owns the first-purchase x2 flag per pack (FirstPurchaseUsed): unknown = the ribbon shows. Gems are only credited by the server after it verifies a payment.
    /// </summary>
    public static class StarGemPacks
    {
        public static readonly StarGemPack[] All =
        {
            new StarGemPack("gems.200", 200, 0, 20000, "star-gem-pack-1"),
            new StarGemPack("gems.500", 500, 25, 50000, "star-gem-pack-2"),
            new StarGemPack("gems.1000", 1000, 100, 100000, "star-gem-pack-3"),
            new StarGemPack("gems.2000", 2000, 300, 200000, "star-gem-pack-4"),
            new StarGemPack("gems.5000", 5000, 1000, 500000, "star-gem-pack-5"),
        };

        /// <summary>Phase 02: the store's localized price for a SKU ("₫20.000", "$0.99"), null while unknown. Null = no store yet.</summary>
        public static Func<string, string> StorePrice;

        /// <summary>Phase 02: starts the real purchase of a SKU. Null = no payment path yet (the UI says "coming soon").</summary>
        public static Action<string> Purchase;

        /// <summary>SKUs whose first-purchase x2 the server reports as used (empty until the server sends it: the ribbon shows).</summary>
        public static readonly HashSet<string> FirstPurchaseUsed = new HashSet<string>();

        public static bool CanPurchase { get { return Purchase != null; } }

        public static bool FirstBonusAvailable(StarGemPack p) { return p != null && !FirstPurchaseUsed.Contains(p.Sku); }

        /// <summary>The price label of a pack button: the store string when known, else "20,000 VND".</summary>
        public static string PriceLabel(StarGemPack p)
        {
            if (p == null) return "";
            string s = StorePrice != null ? StorePrice(p.Sku) : null;
            return string.IsNullOrEmpty(s) ? Number(p.FallbackVnd) + " VND" : s;
        }

        /// <summary>"1,350" (invariant thousands separator, as every counter of the shop UI).</summary>
        public static string Number(int n) { return n.ToString("N0", CultureInfo.InvariantCulture); }
    }
}
