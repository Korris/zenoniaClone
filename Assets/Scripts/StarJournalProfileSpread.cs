using System.Globalization;
using UnityEngine;
using UnityEngine.UI;
using ZenoniaProto.Rpg;
using U = ZenoniaProto.StarJournalUi;

namespace ZenoniaProto
{
    /// <summary>
    /// Profile chapter (mockup 1, pages 01-02): left "Asteria Star Journal", the hero on the zodiac ring (the same live portrait as the
    /// Bag page), class banner, Lv, HP and MP; right the current map's name and the journey so far (gold, Star Gems, companion, quests done).
    /// </summary>
    public sealed class StarJournalProfileSpread : StarJournalSpread
    {
        RawImage hero;
        Text className, level, hp, mp, area, journal;
        StarJournalDecor.HeadingBox heading;
        RawImage map;
        string mapShown;

        public override int FirstPage { get { return 1; } }

        protected override void Build(RectTransform left, RectTransform right)
        {
            Text t = U.Heading(left, "Title", 180f, 72f, 375f, 110f, "Asteria\nStar Journal", 46);
            t.lineSpacing = 0.82f;
            U.Img(left, "LaurelL", 192f, 120f, 40f, 48f, "laurel-left");
            U.Img(left, "LaurelR", 520f, 120f, 40f, 48f, "laurel-right");
            U.Img(left, "Zodiac", 245f, 196f, 250f, 250f, "zodiac-character").color = new Color(1f, 1f, 1f, 0.85f);
            hero = UiKit.Rect(left, "Hero", 370f - 210f, 176f, 420f, 330f).gameObject.AddComponent<RawImage>();
            hero.raycastTarget = false;
            Image banner = U.Img(left, "Banner", 250f, 452f, 240f, 44f, "btn-primary");
            className = U.OnButton(banner.transform, "", 24);
            level = U.Txt(left, "Level", 270f, 503f, 200f, 32f, "", 26, U.Text, TextAnchor.MiddleCenter, RoSoftTheme.ExtraBold);
            U.Img(left, "RuleL", 228f, 517f, 40f, 4f, "rule-short").preserveAspect = false;
            U.Img(left, "RuleR", 472f, 517f, 40f, 4f, "rule-short").preserveAspect = false;
            hp = U.Txt(left, "Hp", 265f, 540f, 220f, 26f, "", 20, U.Text, TextAnchor.MiddleLeft, RoSoftTheme.ExtraBold);
            mp = U.Txt(left, "Mp", 265f, 570f, 220f, 26f, "", 20, U.Text, TextAnchor.MiddleLeft, RoSoftTheme.ExtraBold);

            heading = StarJournalDecor.Heading(right, "Sunshore Beach", 645f, 86f, 380f, 58f, 44);
            U.Img(right, "MapFrame", 642f, 158f, 392f, 306f, "card-compare", false, 0.5f);
            map = UiKit.Rect(right, "Map", 652f, 168f, 372f, 286f).gameObject.AddComponent<RawImage>();
            map.raycastTarget = false;
            area = U.Txt(right, "Area", 660f, 470f, 360f, 26f, "", 19, U.Text, TextAnchor.MiddleLeft, RoSoftTheme.ExtraBold);
            journal = U.Txt(right, "Journey", 660f, 500f, 360f, 100f, "", 17, U.Text, TextAnchor.UpperLeft, RoSoftTheme.Bold);
            journal.lineSpacing = 1.1f;
        }

        public override void Refresh()
        {
            PlayerState p = RpgSession.Player;
            HeroController h = GameSession.Hero;
            if (p == null || h == null) return;
            if (hero.texture == null) StarJournal.Instance.BindHero(hero);
            StarJournal.Instance.HeroView.Show(h.Class, p.GetEquipped(Slots.Weapon), p.GetEquipped(Slots.Offhand), p);
            className.text = h.Class.Name;
            level.text = "Lv. " + p.Level;
            hp.text = "<color=#C9403B>HP</color>      " + Mathf.CeilToInt(p.Hp) + " / " + p.MaxHp;
            mp.text = "<color=#2F7EC4>MP</color>      " + Mathf.CeilToInt(p.Mp) + " / " + p.MaxMp;
            IGameMap m = MapRegistry.Current;
            string full = m != null ? m.Name : "Asteria";
            int dash = full.IndexOf(" — ");
            heading.SetText(dash > 0 ? full.Substring(0, dash) : full);      // "Sunshore Beach — Shipwreck Coast": region as the heading,
            area.text = dash > 0 ? "•  " + full.Substring(dash + 3) : ""; // the area under the map (mockup 1)
            if (m != null && m.Id != mapShown) { mapShown = m.Id; ShowMap(m); }
            int done = 0;
            foreach (QuestDef q in QuestCatalog.All) if (p.Quests.StateOf(q) == QuestState.Done) done++;
            journal.text = "•  Gold  " + p.Gold.ToString("N0", CultureInfo.InvariantCulture) + "     •  Star Gems  " + (p.Account != null ? p.Account.crystals : 0).ToString("N0", CultureInfo.InvariantCulture)
                + "\n•  Companion  " + (p.Pet != null ? p.Pet.Name : "none yet") + "     •  Quests done  " + done;
        }

        /// <summary>The current map's own painting (the picture the minimap is baked from), cropped to cover the frame.</summary>
        void ShowMap(IGameMap m)
        {
            Texture2D tex = Minimap.MinimapSource(m);
            map.texture = tex;
            map.enabled = tex != null;
            if (tex == null) return;
            float boxW = 372f, boxH = 286f, s = Mathf.Max(boxW / tex.width, boxH / tex.height);
            float uw = boxW / (tex.width * s), uh = boxH / (tex.height * s);
            map.uvRect = new Rect((1f - uw) * 0.5f, (1f - uh) * 0.5f, uw, uh);
        }
    }

    /// <summary>Pet chapter (pages 07-08): the companion with its stars, and the way to its care screen (the Pet window).</summary>
    public sealed class StarJournalPetSpread : StarJournalSpread
    {
        Image icon;
        Text name, info;

        public override int FirstPage { get { return 7; } }

        protected override void Build(RectTransform left, RectTransform right)
        {
            StarJournalDecor.Heading(left, "Companion", 198f, 82f, 340f, 58f, 46);
            U.Img(left, "Zodiac", 234f, 160f, 250f, 250f, "zodiac-character").color = new Color(1f, 1f, 1f, 0.85f);
            icon = U.Img(left, "Pet", 279f, 205f, 160f, 160f, null);
            icon.preserveAspect = true;
            name = U.Txt(left, "Name", 200f, 425f, 320f, 36f, "", 28, U.HeadingInk, TextAnchor.MiddleCenter, U.HeadingFont, FontStyle.BoldAndItalic);
            info = U.Txt(left, "Info", 200f, 465f, 320f, 120f, "", 19, U.Text, TextAnchor.UpperCenter, RoSoftTheme.ExtraBold);
            info.horizontalOverflow = HorizontalWrapMode.Wrap;
            StarJournalDecor.Heading(right, "Care", 663f, 82f, 330f, 58f, 46);
            Text t = U.Txt(right, "Body", 660f, 170f, 350f, 200f, "Feed, level and summon your companion, and pick its skills, in the Pet Camp.", 20, U.Text, TextAnchor.UpperLeft, RoSoftTheme.Bold);
            t.horizontalOverflow = HorizontalWrapMode.Wrap;
            new U.ArtButton(right, "OpenPets", 700f, 400f, 270f, 50f, "btn-primary", null, "Open Pet Camp", 22, () => { StarJournal.Close(); UiScreens.Open(UiScreen.Pet); });
        }

        public override void Refresh()
        {
            PlayerState p = RpgSession.Player;
            if (p == null) return;
            PetDef pet = p.Pet;
            icon.sprite = pet != null ? PetArt.Icon(pet) : PetArt.Icon(PetConfig.All[0]);
            icon.color = pet != null ? PetArt.TintOf(pet) : new Color(0.6f, 0.6f, 0.65f, 0.5f);
            icon.enabled = icon.sprite != null;
            name.text = pet != null ? pet.Name : "No companion yet";
            info.text = pet != null ? PetArt.Stars(p.PetStars) + "\n" + pet.Rarity : "Lumi in the village hands out pets.";
        }
    }
}
