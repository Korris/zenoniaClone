namespace ZenoniaProto.Rpg
{
    /// <summary>
    /// The Star Gem shop catalog (display side). The SERVER decides the price: server-api/src/rpg/gem-shop-catalog.json is the only price that is charged; this table only
    /// shows it, and ZenoniaSkills.Tests StarGemCatalogTests keeps the two equal (rewrite the json from here with ZENONIA_WRITE_GEM_CATALOG=1 when a price changes).
    /// The client never sends a price or an amount: only the SKU of the mount.
    /// </summary>
    public static class StarGemCatalog
    {
        /// <summary>Premium mounts in catalog order: {mount id, Star Gem price}. user 06/12: 990 each, no combo yet.</summary>
        public static readonly string[] MountIds = { "leon", "frostfang", "drake", "kirin", "aurora" };
        public const int MountPrice = 990;

        public static int PriceOf(string mountId) { return System.Array.IndexOf(MountIds, mountId) >= 0 ? MountPrice : 0; }

        /// <summary>The SKU server-api sells this mount under ("mount.leon").</summary>
        public static string Sku(string mountId) { return "mount." + mountId; }
    }
}
