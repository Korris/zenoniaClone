using System;

namespace ZenoniaProto.Rpg
{
    /// <summary>
    /// One tier of wings (MU Online style back slot, plans/261208-1100-warrior-wings). COSMETIC ONLY (user 08/12/2026, ChatGPT advice: no stats,
    /// no speed, mounts keep the speed role): wearing them makes the hero hover. A wings item carries no stats (like a hat). Id = NetAppearance.Wings (0 = none), stable, never reused.
    /// </summary>
    public sealed class WingsDef
    {
        public int Id, Tier, ItemLevel, Price;
        public string Key, Name, Rarity;
        /// <summary>Classes that may wear it (one class per tier set: every class has its own 3 tiers, 08/12/2026).</summary>
        public string[] ClassIds;
        /// <summary>Upgrade stones also paid for T2 / T3 (the game has no boss-material items yet: stones stand in for "boss / rare material").</summary>
        public int Stones;
        /// <summary>Sparkle motes around the wings (Particle System, not sprite frames): 0 none, 1 subtle (T2), 2 strong (T3).</summary>
        public int Glow;
        /// <summary>Wings id given up when buying this one (the previous tier, 0 = none): T2 / T3 are an upgrade, not a second pair.</summary>
        public int UpgradeFrom;
        /// <summary>Sparkle mote colour of T2 / T3 ("#RRGGBB", fits that class's design); null = Warrior champagne gold.</summary>
        public string GlowColor;
        public string TemplateId { get { return "wings-" + Key; } }
        public bool Fits(string classId) { return Array.IndexOf(ClassIds, classId) >= 0; }
    }

    /// <summary>
    /// The wings tiers and their blacksmith price. Engine-free: the zone server, the offline game and the tests all read it; server-api rpg-constants.js
    /// WINGS_KEYS mirrors the keys (a test keeps them equal). The required hero level is EquipLevel of ItemLevel (Lv 20 / 50 / 80).
    /// </summary>
    public static class WingsCatalog
    {
        /// <summary>GearBuy Slot byte of a wings tier: ShopEntryBase + wings id (hats use 128 + id, gear 0..GearShops.EntryCount-1).</summary>
        public const int ShopEntryBase = 200;

        /// <summary>Tier set order = id blocks of 3 (id = 3 x index + tier). Only append: ids are saved and sent (NetAppearance.Wings).</summary>
        public static readonly string[] ClassOrder = { "warrior", "wizard", "mechanic", "cleric", "assassin", "archer" };

        static readonly int[] Levels = { 20, 50, 80 }, Prices = { 30000, 250000, 1200000 }, StonesOf = { 0, 30, 100 };
        static readonly string[] Rarities = { "uncommon", "rare", "epic" };

        // Names / looks: ChatGPT's own design per class (Tan Pham chats, docs/pending-tasks.md). Levels / prices: plan table, same for every class.
        // { T1, T2, T3 names, T2 / T3 glow colour }
        static readonly string[][] Designs =
        {
            new[] { "Comet Crest Wings", "Solar Aegis Wings", "Nova Dominion Wings", null },
            new[] { "Comet Puff Wings", "Comet Dash Wings", "Celestial Paragon Wings", "#9AF3FF" }, // T1/T2 redesigned 09/12 for Battlemage "Nova Street Fighter" (chat pham tan "Thiết kế cánh Battlemage"); T3 is still the old robe art until "Supernova Striker Wings" is drawn (docs/pending-tasks.md)
            new[] { "Gearglider Wings", "Aether Turbine Wings", "Astral Overdrive Wings", "#3FA8FF" },
            new[] { "Gracebloom Wings", "Seraphic Sanctuary Wings", "Eternal Benediction Wings", "#FFE6A0" },
            new[] { "Duskfang Wings", "Crimson Phantom Wings", "Eclipse Reaper Wings", "#FF528E" },
            new[] { "Verdant Scout Wings", "Emerald Windwarden Wings", "Sylvan Sovereign Wings", "#8CE8A0" }, // redesigned 09/12 for Verdant Vanguard (chat "Thiết kế cánh Verdant Vanguard")
        };

        public static readonly WingsDef[] All = Build();

        static WingsDef[] Build()
        {
            var all = new WingsDef[ClassOrder.Length * 3];
            for (int c = 0; c < ClassOrder.Length; c++)
                for (int t = 0; t < 3; t++)
                {
                    int id = c * 3 + t + 1;
                    all[id - 1] = new WingsDef
                    {
                        Id = id, Tier = t + 1, Key = ClassOrder[c] + "-t" + (t + 1), Name = Designs[c][t], Rarity = Rarities[t], ItemLevel = Levels[t], Price = Prices[t],
                        ClassIds = new[] { ClassOrder[c] }, UpgradeFrom = t == 0 ? 0 : id - 1, Stones = StonesOf[t], Glow = t, GlowColor = t == 0 ? null : Designs[c][3],
                    };
                }
            return all;
        }

        /// <summary>The wings of `classId` at tier 1..3 (dev-start "wings" is a tier), null when that class has none.</summary>
        public static WingsDef ForClass(string classId, int tier)
        {
            int c = Array.IndexOf(ClassOrder, classId);
            return c >= 0 && tier >= 1 && tier <= 3 ? All[c * 3 + tier - 1] : null;
        }

        public static int Count { get { return All.Length; } }

        public static WingsDef Get(int id) { return id >= 1 && id <= All.Length ? All[id - 1] : null; }

        public static WingsDef ByTemplate(string templateId)
        {
            if (templateId == null) return null;
            foreach (WingsDef d in All) if (d.TemplateId == templateId) return d;
            return null;
        }

        /// <summary>Wings def of a worn / bag item, null for anything else.</summary>
        public static WingsDef Of(Item item) { return item != null && item.slot == Slots.Wings ? ByTemplate(item.templateId) : null; }

        public static int IdOf(Item item) { WingsDef d = Of(item); return d != null ? d.Id : 0; }

        public static Item CreateItem(WingsDef d, Rand rand, string uid = null)
        {
            if (d == null) return null;
            return new Item
            {
                uid = uid ?? d.TemplateId + "-" + (long)Math.Floor((rand ?? RpgRandom.Default)() * 1e9), templateId = d.TemplateId, slot = Slots.Wings,
                name = d.Name, rarity = d.Rarity, itemLevel = d.ItemLevel, classId = d.ClassIds[0], stats = new ItemStats(),
            };
        }

        public static int ShopEntry(int wingsId) { return ShopEntryBase + wingsId; }

        /// <summary>A GearBuy Slot byte that names a wings tier.</summary>
        public static bool TryShopWings(int entry, out WingsDef wings)
        {
            wings = entry > ShopEntryBase ? Get(entry - ShopEntryBase) : null;
            return wings != null;
        }

        /// <summary>Shop line: what the purchase costs besides gold.</summary>
        public static string CostLine(WingsDef d)
        {
            if (d == null) return "";
            return d.UpgradeFrom == 0 ? "Cosmetic wings, you hover" : "Trade in " + Get(d.UpgradeFrom).Name + " + " + d.Stones + " stones";
        }
    }
}
