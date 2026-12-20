using System;

namespace ZenoniaProto.Rpg
{
    /// <summary>
    /// Who sells basic gear and where (same shape as PotionShops / PetConfig): a blacksmith's tier range, map and reach check.
    /// One catalog entry = (tier, slot), encoded as tier * Slots.Generated.Length + slotIndex -- the byte InvOp.GearBuy's Slot carries, the same
    /// way PotionBuy packs a size and PetBuy an index. World map step 1 (plans/261113-0106-world-map-step1): smithBram (Oakhaven) T0-T1,
    /// smithHolt (Thatchwick) T1-T2, blacksmithKhaled (Sunspire) T2-T3 (since 16/11/2026, EquipLevel). Later villages (docs/world-map-2-design.md) add higher tiers the same way.
    /// </summary>
    public static class GearShops
    {
        public const int Tiers = 10; // ItemDefs.EquipmentTier range (0..9)
        public const int EntryCount = Tiers * 6; // 6 = Slots.Generated.Length, pinned so a slot reorder cannot silently shift the wire format

        /// <summary>The map a seller works on; null = this villager sells no gear.</summary>
        public static string MapOf(string npcId)
        {
            switch (npcId)
            {
                case "harborFinn": return "christmasHarbor";
                case "smithBram": return PotionShops.Oakhaven;
                case "tauBram": return PotionShops.TauWillowbrook;
                case "smithHolt": return PotionShops.Thatchwick;
                case "blacksmithKhaled": return PotionShops.Sunspire;
                case "solaraKarim": return PotionShops.SolaraOasis;
                case "aetherBrannoc": return PotionShops.Aetherhaven;
                default: return null;
            }
        }

        /// <summary>
        /// Inclusive tier range this seller stocks (every Slots.Generated piece at each of those tiers). Since the 16/11/2026 equip table (T(n) = Lv n*10)
        /// each village sells what its own region can wear (was T2-T3 / T4-T5, needing Lv 20-50 there).
        /// </summary>
        public static bool TierRange(string npcId, out int minTier, out int maxTier)
        {
            switch (npcId)
            {
                case "harborFinn":
                case "smithBram": minTier = 0; maxTier = 1; return true;
                case "tauBram": minTier = 0; maxTier = 1; return true; // Taurus: Willowbrook sells what Lv 1-10 can wear
                case "smithHolt": minTier = 1; maxTier = 2; return true;        // Thatchwick, region Lv 11-20: T1 Lv 10, T2 Lv 20
                case "blacksmithKhaled": minTier = 2; maxTier = 3; return true; // Sunspire, region Lv 21-30: T2 Lv 20, T3 Lv 30
                case "solaraKarim": minTier = 7; maxTier = 7; return true;      // Solara Oasis (Leo), region Lv 72-78: T7 Lv 70
                case "aetherBrannoc": minTier = 8; maxTier = 8; return true;    // Aetherhaven (Aquarius), region Lv 79-84: T8 Lv 80
                default: minTier = maxTier = 0; return false;
            }
        }

        public static bool IsSeller(string npcId) { return MapOf(npcId) != null; }

        /// <summary>entryIndex -> (tier, slotIndex); false when the index is out of range (nothing was decoded).</summary>
        public static bool Decode(int entryIndex, out int tier, out int slotIndex)
        {
            if (entryIndex < 0 || entryIndex >= EntryCount) { tier = slotIndex = 0; return false; }
            tier = entryIndex / 6;
            slotIndex = entryIndex % 6;
            return true;
        }

        public static int Encode(int tier, int slotIndex) { return tier * 6 + slotIndex; }

        public static bool Sells(string npcId, int entryIndex)
        {
            int tier, slotIndex, minTier, maxTier;
            return Decode(entryIndex, out tier, out slotIndex) && TierRange(npcId, out minTier, out maxTier) && tier >= minTier && tier <= maxTier;
        }

        /// <summary>Null when this hero may buy: the seller stocks this entry, works on the hero's map and stands in reach.</summary>
        public static string Refusal(string npcId, string mapId, int entryIndex, float distance)
        {
            if ((mapId == "christmasHarbor2" || mapId == "christmasHarbor3") && npcId == "harborFinn") mapId = "christmasHarbor";
            if (!IsSeller(npcId) || MapOf(npcId) != mapId) return "Nobody sells that here";
            HeadgearDef hat; WingsDef wings;
            if (!Sells(npcId, entryIndex) && !HeadgearCatalog.TryShopHat(entryIndex, out hat) && !WingsCatalog.TryShopWings(entryIndex, out wings)) return "Not sold here"; // every blacksmith also sells the shop hats and the wings
            if (distance > PotionShops.ReachUnits) return "Too far from the shop";
            return null;
        }
    }

    /// <summary>
    /// Generates and prices one basic-gear entry (tier, slot): always +0, common rarity, the tier's lowest item level, so a farmed or traded
    /// piece (enhanced, a better rarity, a higher roll) always keeps an edge over what the shop sells.
    /// </summary>
    public static class GearCatalog
    {
        /// <summary>Lowest itemLevel of an art tier (ItemDefs.EquipmentTier: itemLevel / 10): 1, 10, 20 ... 90.</summary>
        public static int FloorItemLevel(int tier) { return tier <= 0 ? 1 : tier * 10; }

        // Gold price: a per-tier base (quadratic, gentle at low tiers where starter gear already covers weapon/offhand) times a per-slot
        // weight (weapon costliest, jewellery/gloves/boots cheapest). Tuned against the existing economy (LootTable gold drops, PotionCatalog
        // prices); always increases with tier, revisit once higher villages (docs/world-map-2-design.md) need real numbers.
        static readonly double[] SlotWeight = { 1.0, 0.4, 0.5, 0.35, 0.35, 0.85 }; // Weapon, Helmet, Armor, Gloves, Boots, Offhand (Slots.Generated order)

        /// <summary>False for the offhand row of a two-handed class (Warrior greatsword): the shop shows no shield and refuses the buy.</summary>
        public static bool SoldTo(int slotIndex, string classId) { return !(slotIndex >= 0 && slotIndex < Slots.Generated.Length && Slots.Generated[slotIndex] == Slots.Offhand && RpgClasses.IsTwoHanded(classId)); }

        public static int Price(int tier, int slotIndex)
        {
            double basePrice = 20.0 * (tier + 1) * (tier + 1);
            return Math.Max(5, RpgMath.Round(basePrice * SlotWeight[slotIndex]));
        }

        /// <summary>
        /// The item this entry sells for `classId` (only weapon / offhand carry a class, same as ItemFactory.CreateStarterItem). Deterministic:
        /// the same tier + slot + class always names and rolls the same piece, so the shop row and the purchase never disagree.
        /// </summary>
        public static Item Preview(int tier, int slotIndex, string classId)
        {
            string slot = Slots.Generated[slotIndex];
            return ItemFactory.Generate(() => 0.0, FloorItemLevel(tier), slot, "common", classId);
        }

        /// <summary>A fresh instance of Preview() with its own uid (rand only touches the uid, never the template or stats).</summary>
        public static Item Buy(int tier, int slotIndex, string classId, Rand rand)
        {
            Item item = Preview(tier, slotIndex, classId);
            item.uid = item.templateId + "-shop" + (long)Math.Floor(rand() * 1e9);
            return item;
        }
    }
}
