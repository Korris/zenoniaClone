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
    public sealed partial class StarJournalProfileSpread : StarJournalSpread
    {
        RawImage hero;
        Text className, level, hp, mp, area, journal;
        StarJournalDecor.HeadingBox heading;
        RawImage map;
        string mapShown;

        public override int FirstPage { get { return 1; } }
        static readonly string[] SubCaptions = { "Hero", "Stats" };
        public override string[] SubNames { get { return SubCaptions; } }

        protected override void Build(RectTransform left, RectTransform right)
        {
            if (AstralJournalArt.MusicBox) { BuildMusic(left, right); return; } // Celestial Music Box: own screen-coordinate layout (StarJournalProfileSpread.MusicBox.cs)
            if (AstralJournalArt.Active) StarJournalDecor.Heading(left, "Profile", 198f, 82f, 340f, 58f, 46); // kit: the chapter ribbon
            else
            {
                Text t = U.Heading(left, "Title", 180f, 72f, 375f, 110f, "Asteria\nStar Journal", 46);
                t.lineSpacing = 0.82f;
                U.Img(left, "LaurelL", 192f, 120f, 40f, 48f, "laurel-left");
                U.Img(left, "LaurelR", 520f, 120f, 40f, 48f, "laurel-right");
            }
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
            bool ex = AstralJournalArt.Explorer; // portrait notebook: the "Stats" page = a smaller map, the combat stats, then the journey
            mapH = ex ? 160f : 286f;
            U.Img(right, "MapFrame", 642f, ex ? 146f : 158f, 392f, mapH + 20f, "card-compare", false, 0.5f);
            map = UiKit.Rect(right, "Map", 652f, ex ? 156f : 168f, 372f, mapH).gameObject.AddComponent<RawImage>();
            map.raycastTarget = false;
            area = U.Txt(right, "Area", 660f, ex ? 332f : 470f, 360f, 26f, "", 19, U.Text, TextAnchor.MiddleLeft, RoSoftTheme.ExtraBold);
            if (ex)
                for (int i = 0; i < stats.Length; i++)
                    stats[i] = U.Txt(right, "Stat" + i, 660f + (i % 2) * 190f, 368f + (i / 2) * 36f, 184f, 32f, "", 18, U.Text, TextAnchor.MiddleLeft, RoSoftTheme.ExtraBold);
            journal = U.Txt(right, "Journey", 660f, ex ? 484f : 500f, 360f, 100f, "", 17, U.Text, TextAnchor.UpperLeft, RoSoftTheme.Bold);
            journal.lineSpacing = 1.1f;
        }

        float mapH = 286f;
        readonly Text[] stats = new Text[6];
        static readonly string[] StatNames = { "ATK", "DEF", "Magic ATK", "Magic DEF", "Crit Rate", "Speed" };
        static readonly int[] StatIndex = { 2, 3, 4, 5, 6, 7 }; // BagText.StatusValues: HP, MP, ATK, DEF, Magic ATK, Magic DEF, CRI Rate, Move Speed

        public override void Refresh()
        {
            PlayerState p = RpgSession.Player;
            HeroController h = GameSession.Hero;
            if (p == null || h == null) return;
            if (AstralJournalArt.MusicBox) { RefreshMusic(p, h); return; }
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
            if (stats[0] != null)
            {
                string[] v = BagText.StatusValues(p);
                for (int i = 0; i < stats.Length; i++) stats[i].text = StatNames[i] + "   " + v[StatIndex[i]];
            }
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
            float boxW = 372f, boxH = mapH, s = Mathf.Max(boxW / tex.width, boxH / tex.height);
            float uw = boxW / (tex.width * s), uh = boxH / (tex.height * s);
            map.uvRect = new Rect((1f - uw) * 0.5f, (1f - uh) * 0.5f, uw, uh);
        }
    }

}
