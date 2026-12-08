namespace ZenoniaProto.Rpg
{
    /// <summary>PlayerState: bag, equipment slots, starter gear, consumables and pickups.</summary>
    public sealed partial class PlayerState
    {
        // ---- bag + equipment ----

        /// <summary>Class gear (weapon / offhand carry classId) only fits its own class; armor fits everyone.</summary>
        public bool CanEquip(Item item) { return (string.IsNullOrEmpty(item.classId) || item.classId == ClassId) && !(item.slot == Slots.Offhand && RpgClasses.IsTwoHanded(ClassId)); } // two-handed (Warrior greatsword): nothing goes in the offhand

        /// <summary>Weapon / off-hand level gate (EquipLevel). Checked only when equipping: what is already worn stays worn, and trade / drop / store ignore it.</summary>
        public bool MeetsLevel(Item item) { return EquipLevel.Meets(item, Level); }

        public bool AddToInventory(Item item)
        {
            if (Inventory.Count >= InventorySize) return false;
            Inventory.Add(item);
            return true;
        }

        public bool RemoveFromInventory(string uid)
        {
            int i = Inventory.FindIndex(x => x.uid == uid);
            if (i < 0) return false;
            Inventory.RemoveAt(i);
            return true;
        }

        /// <summary>Equips an item (from the bag or fresh), swapping the previous one into the bag. Recomputes stats on success.</summary>
        public ActionResult Equip(Item item)
        {
            int slot = Slots.Index(item.slot);
            if (slot < 0) return ActionResult.Fail("Invalid slot");
            if (item.slot == Slots.Pet) return ActionResult.Fail("Pets live in the Pet window now"); // old durability pets only wait for AccountPets.Migrate
            if (!CanEquip(item)) return ActionResult.Fail("Wrong class");
            if (!MeetsLevel(item)) return ActionResult.Fail("Requires level " + EquipLevel.Required(item));
            bool inBag = Inventory.Exists(i => i.uid == item.uid);
            Item previous = equipment[slot];
            int after = Inventory.Count - (inBag ? 1 : 0) + (previous != null ? 1 : 0);
            if (after > InventorySize) return ActionResult.Fail("Inventory full");
            if (inBag) RemoveFromInventory(item.uid);
            equipment[slot] = item;
            if (previous != null) Inventory.Add(previous);
            RecomputeStats();
            return ActionResult.Success();
        }

        /// <summary>Unequips a slot back into the bag (fails when the bag is full).</summary>
        public ActionResult Unequip(string slot)
        {
            int i = Slots.Index(slot);
            if (i < 0 || equipment[i] == null) return ActionResult.Fail("Empty slot");
            if (Inventory.Count >= InventorySize) return ActionResult.Fail("Inventory full");
            Inventory.Add(equipment[i]);
            equipment[i] = null;
            RecomputeStats();
            return ActionResult.Success();
        }

        /// <summary>Fills EMPTY weapon / offhand slots with the class starter (never replaces gear, never duplicates a starter in the bag).</summary>
        public bool EquipStarterGear()
        {
            bool changed = false;
            foreach (string slot in new[] { Slots.Weapon, Slots.Offhand })
            {
                if (slot == Slots.Offhand && RpgClasses.IsTwoHanded(ClassId)) continue; // the greatsword takes both hands
                if (GetEquipped(slot) != null || Inventory.Exists(i => i.uid == "starter-" + slot)) continue;
                SetEquippedRaw(slot, ItemFactory.CreateStarterItem(slot, ClassId));
                changed = true;
            }
            if (changed) RecomputeStats();
            return changed;
        }

        // ---- consumables ----

        /// <summary>Applies a picked-up drop (web applyPickup). Equipment fails with "Inventory full" when the bag has no room.</summary>
        public ActionResult ApplyPickup(LootEntry drop)
        {
            switch (drop.Kind)
            {
                case LootKind.Coin: Gold += drop.Value; return ActionResult.Success("+" + drop.Value + " G");
                case LootKind.HpPotion: HpPotions++; return ActionResult.Success("+1 HP Potion");
                case LootKind.MpPotion: MpPotions++; return ActionResult.Success("+1 MP Potion");
                case LootKind.UpgradeStone:
                    int n = System.Math.Max(1, drop.Value);
                    UpgradeStone = System.Math.Min(MaxStones, UpgradeStone + n);
                    return ActionResult.Success("+" + n + " Upgrade Stone" + (n > 1 ? "s" : ""));
                case LootKind.Equipment:
                    if (drop.Item == null) return ActionResult.Fail("");
                    return AddToInventory(drop.Item) ? ActionResult.Success(EnhanceStats.DisplayName(drop.Item)) : ActionResult.Fail("Inventory full");
                default: return ActionResult.Fail("");
            }
        }
    }
}
