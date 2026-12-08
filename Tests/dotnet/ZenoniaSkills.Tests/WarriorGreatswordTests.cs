using System.Linq;
using UnityEngine;
using Xunit;
using ZenoniaProto.Rpg;

/// <summary>Warrior = two-handed greatsword only (08/12/2026): no shield anywhere, shield template removed (old shield items are dropped on load).</summary>
public class WarriorGreatswordTests
{
    static Item LegacyShield(string uid, int itemLevel, int enhance)
    {
        return new Item { uid = uid, templateId = "shield", slot = Slots.Offhand, name = "Frost Shield", rarity = "rare", itemLevel = itemLevel, enhance = enhance, classId = "warrior", stats = new ItemStats { def = 9, maxHp = 30 } };
    }

    static SaveData OldWarriorSave()
    {
        PlayerState p = PlayerState.NewGame("warrior");
        p.Level = 45; p.Gold = 100; p.UpgradeStone = 3;
        SaveData d = SaveSerializer.Capture(p, false, 0f, 0f, false);
        d.equipment.Add(LegacyShield("worn-shield", 40, 7));
        d.inventory.Add(LegacyShield("bag-shield", 5, 0));
        return d;
    }

    [Fact]
    public void NewWarriorHasNoOffhandAndWizardKeepsHis()
    {
        Assert.True(RpgClasses.IsTwoHanded("warrior"));
        Assert.Null(PlayerState.NewGame("warrior").GetEquipped(Slots.Offhand));
        Assert.NotNull(PlayerState.NewGame("warrior").GetEquipped(Slots.Weapon));
        foreach (string cls in RpgClasses.Ids.Where(c => c != "warrior"))
        {
            Assert.False(RpgClasses.IsTwoHanded(cls));
            Assert.NotNull(PlayerState.NewGame(cls).GetEquipped(Slots.Offhand));
        }
    }

    [Fact]
    public void WarriorCannotEquipAShield()
    {
        PlayerState p = PlayerState.NewGame("warrior");
        Assert.Null(ItemFactory.Sanitize(LegacyShield("s", 1, 0))); // template gone
        Item book = ItemFactory.CreateStarterItem(Slots.Offhand, "wizard"); book.classId = "warrior";
        p.Inventory.Add(book);
        Assert.False(p.Equip(book).Ok);
        Assert.Null(p.GetEquipped(Slots.Offhand));
    }

    [Fact]
    public void NoDropShopOrStarterEverMakesAShield()
    {
        for (int seed = 0; seed < 400; seed++)
        {
            var rng = new System.Random(seed);
            Item it = ItemFactory.Generate(() => rng.NextDouble(), 1 + seed % 95, null, null, "warrior");
            Assert.NotEqual("shield", it.templateId);
            Assert.NotEqual(Slots.Offhand, it.slot);
            Item drop = ItemFactory.RollEquipmentDrop(1 + seed % 95, true, () => rng.NextDouble());
            Assert.NotEqual("shield", drop.templateId);
        }
        int offhand = System.Array.IndexOf(Slots.Generated, Slots.Offhand);
        Assert.False(GearCatalog.SoldTo(offhand, "warrior"));
        Assert.True(GearCatalog.SoldTo(offhand, "wizard"));
        PlayerState p = PlayerState.NewGame("warrior"); p.Gold = 100000;
        Assert.False(p.BuyGear(0, offhand).Ok);
        Assert.Equal(100000, p.Gold);
        Assert.True(p.BuyGear(0, 0).Ok); // the greatsword row still sells
        Assert.Equal("Starbreaker Greatsword", p.Inventory.Last().name);
    }

    [Fact]
    public void OldSaveShieldsAreDroppedOnParse()
    {
        SaveData d = OldWarriorSave();
        SaveData back = SaveSerializer.Parse(JsonUtility.ToJson(d));
        Assert.DoesNotContain(back.inventory.Concat(back.equipment), i => i.templateId == "shield");
        Assert.Equal(100, back.gold); // no refund (game not in production)
        PlayerState p = SaveSerializer.Restore(back);
        Assert.Null(p.GetEquipped(Slots.Offhand));
        Assert.Equal(EnhanceStats.Level(p.GetEquipped(Slots.Weapon)), p.Second.Level); // the greatsword drives the second-weapon stats
    }
}
