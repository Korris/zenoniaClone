using UnityEngine;
using UnityEngine.UI;
using ZenoniaProto.Rpg;
using U = ZenoniaProto.StarJournalUi;

namespace ZenoniaProto
{
    /// <summary>
    /// Left page "Equipment" (spec 3.4 A): heading with laurels, the zodiac ring behind the real hero in his gear (HeroPortraitView), two
    /// columns of 72-unit worn slots (Hat / Armor / Gloves / Boots, Weapon / Necklace / Offhand / Pet: the account Combat pet sits where the wings slot was, wings removed 22/12/2026), "Warrior  Lv. 80" under him and
    /// the Pet shortcut (the Pet chapter). A greatsword class shows the offhand slot locked with a faint copy of the sword.
    /// </summary>
    public sealed partial class StarJournalBagSpread
    {
        const float WornSize = 72f, WornLeftX = 185f, WornRightX = 485f, WornTopY = 151f, WornStep = 76f;
        static readonly string[] WornOrder = { Slots.Headgear, Slots.Armor, Slots.Gloves, Slots.Boots, Slots.Weapon, Slots.Helmet, Slots.Offhand, Slots.Pet };

        readonly StarJournalCell[] worn = new StarJournalCell[Slots.All.Length];
        Text heroName, heroLevel;
        RawImage heroImage;

        void BuildEquip(RectTransform left)
        {
            StarJournalDecor.Heading(left, "Equipment", 198f, 80f, 340f, 60f, 50);
            U.Img(left, "Zodiac", 227f, 146f, 264f, 264f, "zodiac-character").color = StarJournalUi.Zodiac; // R1 B03: clearly visible cyan ring
            U.Img(left, "SparkA", 262f, 168f, 16f, 16f, "heading-star");
            U.Img(left, "SparkB", 452f, 196f, 13f, 13f, "heading-star");
            U.Img(left, "SparkC", 252f, 352f, 12f, 12f, "heading-star");
            Image ground = U.Img(left, "GroundShadow", 282f, 398f, 155f, 22f, "ground-shadow"); ground.preserveAspect = false; ground.color = new Color(1f, 1f, 1f, 0.7f);
            RectTransform heroRect = UiKit.Rect(left, "Hero", 363f - 210f, 151f, 420f, 330f); // feet at y ~409 (R1 B02)
            heroImage = heroRect.gameObject.AddComponent<RawImage>();
            heroImage.raycastTarget = false;
            for (int i = 0; i < WornOrder.Length; i++)
            {
                int slot = Slots.Index(WornOrder[i]);
                float x = i < 4 ? WornLeftX : WornRightX, y = WornTopY + (i % 4) * WornStep;
                worn[slot] = new StarJournalCell(left, "Worn_" + WornOrder[i], x, y, WornSize, WornSize, "slot-equip", () => OnWorn(slot));
            }
            heroName = U.Txt(left, "HeroName", 250f, 419f, 110f, 32f, "", 25, U.HeadingInk, TextAnchor.MiddleRight, U.HeadingFont, FontStyle.BoldAndItalic);
            heroLevel = U.Txt(left, "HeroLevel", 372f, 419f, 100f, 32f, "", 25, U.HeadingInk, TextAnchor.MiddleLeft, U.HeadingFont, FontStyle.BoldAndItalic);
            U.Img(left, "NameRuleL", 222f, 434f, 24f, 4f, "rule-short").preserveAspect = false;
            Image pet = U.Img(left, "PetShortcut", 452f, 416f, 36f, 36f, "pet-shortcut", true);
            U.Clickable(pet, () => StarJournal.Open(JournalTab.Pet));
            BuildCard(left);
        }

        void RefreshEquip(PlayerState p, HeroController hero)
        {
            HeroPortraitView view = StarJournal.Instance.HeroView;
            if (heroImage.texture == null) StarJournal.Instance.BindHero(heroImage);
            view.Show(hero.Class, p.GetEquipped(Slots.Weapon), p.GetEquipped(Slots.Offhand), p);
            heroName.text = hero.Class.Name;
            heroLevel.text = "Lv. " + p.Level;
            Color ghost = new Color(1f, 1f, 1f);
            foreach (string slot in WornOrder)
            {
                int i = Slots.Index(slot);
                StarJournalCell v = worn[i];
                if (slot == Slots.Pet) // the Pet Companion (account pet), not an item: a tap opens the Pet chapter
                {
                    PetDef pet = p.Pet;
                    v.SetState(i == model.Worn, pet == null);
                    v.SetCount(pet != null ? PetArt.Stars(p.PetStars) : "", false);
                    if (pet != null) v.SetIcon(PetArt.Icon(pet), PetArt.TintOf(pet), 0.84f);
                    else v.SetIcon(PetArt.Icon(PetConfig.All[0]), ghost, 0.62f);
                    ItemEnhanceSlotFx.Show(v.Icon, null);
                    continue;
                }
                Item item = p.GetEquipped(slot);
                v.SetState(i == model.Worn, item == null);
                int plus = EnhanceStats.Level(item);
                v.SetCount(plus > 0 ? "+" + plus : "", false);
                if (item != null) v.SetIcon(LootSprites.Icon(item), Color.white, 0.84f);
                else if (slot == Slots.Offhand && RpgClasses.IsTwoHanded(p.ClassId))
                    v.SetIcon(LootSprites.Icon(p.GetEquipped(Slots.Weapon) ?? new Item { slot = Slots.Weapon, itemLevel = 1, classId = p.ClassId }), new Color(1f, 1f, 1f, 0.22f), 0.62f);
                else
                {
                    bool classGear = slot == Slots.Weapon || slot == Slots.Offhand;
                    v.SetIcon(LootSprites.Icon(new Item { slot = slot, itemLevel = 1, classId = classGear ? p.ClassId : null }), ghost, 0.62f);
                }
                ItemEnhanceSlotFx.Show(v.Icon, item);
            }
        }

        /// <summary>Capture runs: select this worn slot.</summary>
        public void TestSelectWorn(string slot) { OnWorn(Slots.Index(slot)); }
    }
}
