using System.Globalization;
using UnityEngine;
using UnityEngine.UI;
using ZenoniaProto.Rpg;
using U = ZenoniaProto.StarJournalUi;

namespace ZenoniaProto
{
    /// <summary>
    /// Profile chapter in the Celestial Music Box (ChatGPT mockup docs/reference/ui/hud-redesign-261223/musicbox/page-01-profile-mockup-chatgpt.png + spec page-01-profile-spec-chatgpt.txt).
    /// Laid out in screen coordinates of the 1280 x 720 frame (helpers in StarJournalSpread.MusicBox.cs). Left tray: identity (portrait on the zodiac ring, name, Lv + EXP, class rows, CP)
    /// + Core Stats 2 x 6 (kept above y 528 and right of x 292 so the tray's curled corner does not cut a row). Right tray: Attribute radar (derived from real stats) + Additional Info.
    /// Painted pieces only (e01 / e02 kit, paper bag stat icons); the radar polygon + grid is a UI mesh (data visualisation). Values the game has no data for show "—".
    /// </summary>
    public sealed partial class StarJournalProfileSpread
    {
        // ---- widgets kept for Refresh ----
        Text nameText, lvText, expText, cpText, classRow;
        Image expFill;
        float expMaxW, expH;
        readonly Text[] core = new Text[12];
        readonly Text[] attrValue = new Text[6];
        readonly Text[] extra = new Text[5];
        StarJournalRadarGraphic radar;
        GameObject help;

        static readonly string[] CoreNames = { "HP", "MP", "ATK", "MATK", "DEF", "MDEF", "CRIT Rate", "CRIT DMG", "HIT", "EVA", "ASPD", "MSPD" };
        static readonly string[] CoreIcons = { "hp", "mp", "atk", "matk", "def", "mdef", "crit", null, null, null, null, "spd" };
        static readonly string[] AttrNames = { "STR", "AGI", "DEX", "VIT", "INT", "LUK" };
        static readonly string[] AttrIcons = { "atk", "spd", null, "hp", "matk", null }; // DEX / LUK: no painted icon yet
        static readonly string[] ExtraNames = { "Account Created", "Total Play Time", "Monsters Defeated", "Quests Completed", "Maps Explored" };

        void StatIconAt(RectTransform r, string name, float sx, float sy, float size, string key)
        {
            if (key != null) Icon(r, name, sx, sy, size, "icon-stat-" + key); // no painted icon for a null key: left out (reported)
        }

        void BuildMusic(RectTransform left, RectTransform right)
        {
            if (AstralJournalArt.ProfileV43) { BuildV43(left, right); return; } // Cozy Stationery V4.3 layout (StarJournalProfileSpread.MusicBoxV43.cs)
            // ---- left tray 270..630 x 195..545; the hero is drawn big (170 px) and stands on the ring, his feet just above the CP plate ----
            Pic(left, "Zodiac", 280f, 226f, 172f, 172f, "zodiac-character").color = new Color(1f, 1f, 1f, 0.85f);
            hero = HeroBox(left, "Hero", 366f, 390f, 164f);
            Ribbon(left, "Heading", 340f, 201f, 220f, 29f, "Profile", 20f);
            Pic(left, "Banner", 277f, 236f, 34f, 88f, "e01-09");
            Slice(left, "NamePlate", 438f, 236f, 184f, 26f, "e01-12", 0.45f);
            nameText = Tx(left, "Name", 450f, 236f, 168f, 26f, "", 18f, Ink, TextAnchor.MiddleLeft);
            lvText = Tx(left, "Lv", 438f, 265f, 48f, 18f, "", 14f, Ink, TextAnchor.MiddleLeft);
            Slice(left, "ExpTrack", 488f, 267f, 134f, 15f, "e02-03", 0.5f);
            expFill = Slice(left, "ExpFill", 489.5f, 268.5f, 131f, 12f, "e02-06", 0.5f);
            expMaxW = 131f / S; expH = 12f / S;
            expText = Tx(left, "ExpText", 488f, 267f, 134f, 15f, "", 10f, U.ButtonText, TextAnchor.MiddleCenter);
            Outline o = expText.gameObject.AddComponent<Outline>();
            o.effectColor = Ink; o.effectDistance = new Vector2(1f, -1f);
            string[] rowNames = { "Class", "Race", "Zodiac", "Guild", "Title" };
            classRow = null;
            for (int i = 0; i < rowNames.Length; i++)
            {
                Text v = InfoRow(left, "Info" + i, 438f, 288f + i * 18f, 184f, 18f, 62f, rowNames[i], i == 0 ? "" : Dash, 12.5f, i < rowNames.Length - 1);
                if (i == 0) classRow = v;
            }
            Image cp = Slice(left, "CpPlate", 295f, 388f, 140f, 24f, "e01-14", 0.45f);
            cpText = U.OnButton(cp.transform, "", Mathf.RoundToInt(16f / S));
            Ribbon(left, "CoreHeading", 350f, 415f, 200f, 20f, "Core Stats", 14f);
            for (int i = 0; i < 12; i++)
            {
                float x = i < 6 ? 298f : 466f, y = 438f + (i % 6) * 14.6f;
                StatIconAt(left, "CoreIcon" + i, x, y + 0.6f, 13f, CoreIcons[i]);
                Tx(left, "CoreName" + i, x + 17f, y, 74f, 14.6f, CoreNames[i], 12f, InkSoft, TextAnchor.MiddleLeft);
                core[i] = Tx(left, "CoreVal" + i, x + 86f, y, 66f, 14.6f, Dash, 12f, Ink, TextAnchor.MiddleRight);
            }

            // ---- right tray 650..1010 x 195..545 ----
            Ribbon(right, "Heading", 725f, 201f, 200f, 29f, "Attribute", 20f);
            const float cx = 830f, cy = 318f, R = 50f;
            Vector2 rp = Loc(right, cx - 60f, cy - 60f);
            radar = UiKit.Rect(right, "Radar", rp.x, rp.y, 120f / S, 120f / S).gameObject.AddComponent<StarJournalRadarGraphic>();
            radar.raycastTarget = false;
            radar.Radius = R / S; radar.LineWidth = 1.1f / S;
            // label blocks (56 x 28): top, upper right, lower right, bottom, lower left, upper left; side blocks sit 7 px outside the vertex (x +- 43.3)
            float[] bx = { cx - 28f, cx + 50.3f, cx + 50.3f, cx - 28f, cx - 99.3f, cx - 99.3f };
            float[] by = { 236f, 279f, 329f, 372f, 329f, 279f };
            for (int i = 0; i < 6; i++)
            {
                StatIconAt(right, "AttrIcon" + i, bx[i], by[i] + 6f, 16f, AttrIcons[i]);
                Tx(right, "AttrName" + i, bx[i] + 19f, by[i], 38f, 14f, AttrNames[i], 12f, Ink, TextAnchor.MiddleLeft);
                attrValue[i] = Tx(right, "AttrVal" + i, bx[i] + 19f, by[i] + 13f, 38f, 14f, Dash, 13f, Ink, TextAnchor.MiddleLeft);
            }
            Ribbon(right, "ExtraHeading", 725f, 405f, 200f, 22f, "Additional Info", 15f);
            for (int i = 0; i < 5; i++) extra[i] = InfoRow(right, "Extra" + i, 668f, 432f + i * 18f, 324f, 18f, 150f, ExtraNames[i], Dash, 13f, i < 4);

            // "?" explains where the six attributes come from (they are derived: the game has no STR / AGI ... stats)
            Image q = Pic(right, "Help", 936f, 201f, 26f, 26f, "e03-19");
            Text qt = Tx(right, "HelpMark", 936f, 201f, 26f, 26f, "?", 17f, Ink, TextAnchor.MiddleCenter);
            q.raycastTarget = true;
            U.Clickable(q, () => { if (help != null) help.SetActive(!help.activeSelf); }, true);
            qt.transform.SetParent(q.transform, true);
            Image card = Slice(right, "HelpCard", 680f, 236f, 300f, 150f, "e01-05", 0.25f);
            card.raycastTarget = true;
            Tx(right, "HelpText", 696f, 246f, 268f, 130f,
                "Attributes are worked out from your real stats:\nSTR = ATK\nAGI = move speed %\nDEX = crit rate %\nVIT = max HP / 10\nINT = max MP / 10\nLUK = not tracked yet", 12f, Ink, TextAnchor.UpperLeft)
                .transform.SetParent(card.transform, true);
            help = card.gameObject;
            help.SetActive(false);
            help.transform.SetAsLastSibling();
        }

        public override void OnHidden() { if (help != null) help.SetActive(false); }

        void RefreshMusic(PlayerState p, HeroController h)
        {
            if (hero.texture == null) StarJournal.Instance.BindHero(hero);
            StarJournal.Instance.HeroView.Show(h.Class, p.GetEquipped(Slots.Weapon), p.GetEquipped(Slots.Offhand), p);
            nameText.text = string.IsNullOrEmpty(h.PlayerName) ? h.Class.Title : h.PlayerName;
            lvText.text = "Lv." + p.Level;
            float ratio = Leveling.ProgressRatio(p.Level, p.Exp);
            expText.text = "EXP " + (ratio * 100f).ToString("0.00", CultureInfo.InvariantCulture) + "%";
            expFill.enabled = ratio > 0.001f;
            expFill.rectTransform.sizeDelta = new Vector2(Mathf.Max(expH, expMaxW * ratio), expH);
            classRow.text = h.Class.Title;

            string[] v = BagText.StatusValues(p); // HP, MP, ATK, DEF, MATK, MDEF, CRIT Rate, MSPD
            int atk = Mathf.RoundToInt(p.DamageAtk);
            if (cpText != null) cpText.text = CpText(p); // derived: the game has no Combat Power (V4.3: no CP plate)
            string[] vals = { v[0], v[1], v[2], v[4], v[3], v[5], v[6], Dash, Dash, Dash, Dash, v[7] };
            for (int i = 0; i < core.Length; i++) core[i].text = vals[i];

            float baseSpeed = RpgClasses.Get(p.ClassId).Speed;
            int agi = Mathf.RoundToInt(baseSpeed > 0f ? p.Speed / baseSpeed * 100f : 100f), dex = Mathf.RoundToInt((0.08f + p.CritBonus) * 100f);
            float[] raw = { atk, agi, dex, p.MaxHp / 10f, p.MaxMp / 10f, 0f };
            string[] attr = { atk.ToString(), agi.ToString(), dex.ToString(), Mathf.RoundToInt(raw[3]).ToString(), Mathf.RoundToInt(raw[4]).ToString(), Dash };
            // radar order: STR AGI DEX VIT INT LUK; shape = each value against the biggest one, kept above 25 % so the polygon stays readable
            float max = 1f;
            for (int i = 0; i < 5; i++) max = Mathf.Max(max, raw[i]);
            float[] frac = new float[6];
            for (int i = 0; i < 6; i++) { attrValue[i].text = attr[i]; frac[i] = i == 5 ? 0.15f : 0.25f + 0.75f * raw[i] / max; }
            radar.SetValues(frac);

            int done = 0;
            foreach (QuestDef q in QuestCatalog.All) if (p.Quests.StateOf(q) == QuestState.Done) done++;
            string[] ex = { Dash, Dash, Dash, N(done), Dash }; // created / play time / kills / maps explored: not recorded by the game
            for (int i = 0; i < extra.Length; i++) if (extra[i] != null) extra[i].text = ex[i]; // V4.3: no Additional Info
        }
    }
}
