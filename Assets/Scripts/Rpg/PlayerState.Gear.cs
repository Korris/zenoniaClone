namespace ZenoniaProto.Rpg
{
    /// <summary>PlayerState: buying basic gear from a village blacksmith (GearCatalog). Same shape as BuyPotion.</summary>
    public sealed partial class PlayerState
    {
        /// <summary>Pays and puts a new +0 common piece in the bag. Whether this seller may sell this (tier, slot) entry is the caller's check (GearShops.Refusal).</summary>
        public ActionResult BuyGear(int tier, int slotIndex, Rand rand = null)
        {
            if (tier < 0 || tier >= GearShops.Tiers || slotIndex < 0 || slotIndex >= Slots.Generated.Length) return ActionResult.Fail("Not sold here");
            if (!GearCatalog.SoldTo(slotIndex, ClassId)) return ActionResult.Fail("Not sold here");
            if (Inventory.Count >= InventorySize) return ActionResult.Fail("Inventory full");
            int price = GearCatalog.Price(tier, slotIndex);
            if (Gold < price) return ActionResult.Fail("Not enough gold");
            Item item = GearCatalog.Buy(tier, slotIndex, ClassId, rand ?? RpgRandom.Default);
            Gold -= price;
            Inventory.Add(item);
            return ActionResult.Success("Bought " + item.name);
        }

        /// <summary>Buys a shop hat (HeadgearCatalog, Source = shop) into the bag. Seller and reach are the caller's check (GearShops.Refusal).</summary>
        public ActionResult BuyHeadgear(int hatId, Rand rand = null)
        {
            HeadgearDef hat = HeadgearCatalog.Get(hatId);
            if (hat == null || hat.Source != HeadgearSource.Shop) return ActionResult.Fail("Not sold here");
            if (Inventory.Count >= InventorySize) return ActionResult.Fail("Inventory full");
            if (Gold < hat.Price) return ActionResult.Fail("Not enough gold");
            Gold -= hat.Price;
            Inventory.Add(HeadgearCatalog.CreateItem(hat, rand ?? RpgRandom.Default));
            return ActionResult.Success("Bought " + hat.Name);
        }
    
        /// <summary>
        /// Buys a wings tier (WingsCatalog) into the bag. T2 / T3 are upgrades: the previous tier (worn first, else from the bag) is given up.
        /// Seller and reach are the caller's check (GearShops.Refusal); class and gold are checked here (authority).
        /// </summary>
        public ActionResult BuyWings(int wingsId, Rand rand = null)
        {
            WingsDef w = WingsCatalog.Get(wingsId);
            if (w == null) return ActionResult.Fail("Not sold here");
            if (!w.Fits(ClassId)) return ActionResult.Fail("Wrong class");
            if (Gold < w.Price) return ActionResult.Fail("Not enough gold");
            if (UpgradeStone < w.Stones) return ActionResult.Fail("Needs " + w.Stones + " upgrade stones");
            bool wornOld = false; Item bagOld = null;
            if (w.UpgradeFrom != 0)
            {
                wornOld = WingsCatalog.IdOf(GetEquipped(Slots.Wings)) == w.UpgradeFrom;
                if (!wornOld) bagOld = Inventory.Find(i => WingsCatalog.IdOf(i) == w.UpgradeFrom);
                if (!wornOld && bagOld == null) return ActionResult.Fail("Needs " + WingsCatalog.Get(w.UpgradeFrom).Name);
            }
            if (!wornOld && bagOld == null && Inventory.Count >= InventorySize) return ActionResult.Fail("Inventory full");
            Item item = WingsCatalog.CreateItem(w, rand ?? RpgRandom.Default);
            if (wornOld && !MeetsLevel(item) && Inventory.Count >= InventorySize) return ActionResult.Fail("Inventory full");
            Gold -= w.Price; UpgradeStone -= w.Stones;
            if (wornOld)
            {
                // the worn pair turns into the new one in place when the hero can wear it, else the new pair goes to the bag
                SetEquippedRaw(Slots.Wings, null);
                if (MeetsLevel(item)) SetEquippedRaw(Slots.Wings, item); else Inventory.Add(item);
                RecomputeStats();
            }
            else
            {
                if (bagOld != null) RemoveFromInventory(bagOld.uid);
                Inventory.Add(item);
            }
            return ActionResult.Success("Bought " + item.name);
        }
}
}
