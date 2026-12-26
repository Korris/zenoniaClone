using UnityEngine;
using UnityEngine.UI;
using U = ZenoniaProto.StarJournalUi;

namespace ZenoniaProto
{
    /// <summary>
    /// Profile chapter, Cozy Stationery V4.3 "Profile Polish" (ChatGPT review musicbox/profile-review-v42-chatgpt.txt + mockup musicbox/page-01-profile-v43-mockup-chatgpt.png,
    /// 23/12/2026; user: the V4.2 page looked "xấu"). Four light paper panels (Profile / Core Stats / Attribute / Additional Info), bigger type with a clear hierarchy,
    /// nameplate, CP plate with laurels, sage EXP bar, fabric bookmark, caramel constellation ring, painted radar background (the data polygon stays a mesh), one icon set.
    /// Positions are read off the mockup (1672 x 941 px) and mapped onto the box window of the full-size frame by M / MY (the mockup window = x 305..1365, y 228..760;
    /// the game window = StarJournalMusicLayout.Hollow). Same widgets / fields as the V4.2 layout, so RefreshMusic fills both. Pieces: e07-00..09 (sheet-08), icons e08-00..27.
    /// </summary>
    public sealed partial class StarJournalProfileSpread
    {
        // mockup px -> screen px of the full-size frame
        static float MX(float mx) { Rect h = StarJournalMusicLayout.Hollow; return h.x + (mx - 305f) * h.width / 1060f; }
        static float MY(float my) { Rect h = StarJournalMusicLayout.Hollow; return h.y + (my - 228f) * h.height / 532f; }
        static float MS(float m) { Rect h = StarJournalMusicLayout.Hollow; return m * 0.5f * (h.width / 1060f + h.height / 532f); }

        // V4.3 palette (review section 4)
        static readonly Color Ink43 = RoSoftTheme.Hex("#594035"), Soft43 = RoSoftTheme.Hex("#826B56"),
            RadarFill = new Color(0.557f, 0.733f, 0.827f, 0.62f), RadarEdge = RoSoftTheme.Hex("#648FA9");
        // type sizes: the review's 1280 x 720 sizes over the shell scale (the whole box is drawn at 0.87)
        const float Title = 23f, NameSize = 21f, Sub = 18f, Value = 16f, Caption = 15f;

        // e08 icon index of each row (sheet-09: attribute 0-5, core 6-17, Class..Title 18-22; 23-27 were Additional Info, dropped)
        static readonly int[] InfoIcon = { 18, 19, 20, 21, 22 };

        Image Panel(RectTransform r, string name, float x0, float y0, float x1, float y1)
        {
            return Slice(r, name, MX(x0), MY(y0), MX(x1) - MX(x0), MY(y1) - MY(y0), "e07-00", 0.3f, MS(26f));
        }

        Image PieceAt(RectTransform r, string name, float x0, float y0, float x1, float y1, string id)
        {
            return Pic(r, name, MX(x0), MY(y0), MX(x1) - MX(x0), MY(y1) - MY(y0), id);
        }

        void IconAt(RectTransform r, string name, float cx, float cy, float size, int index)
        {
            if (!AstralJournalArt.ProfileIcons) return;
            float s = MS(size);
            Pic(r, name, MX(cx) - s * 0.5f, MY(cy) - s * 0.5f, s, s, "e08-" + index.ToString("00"));
        }

        Text T(RectTransform r, string name, float x0, float y0, float x1, float y1, string text, float px, Color c, TextAnchor a)
        {
            return Tx(r, name, MX(x0), MY(y0), MX(x1) - MX(x0), MY(y1) - MY(y0), text, px, c, a);
        }

        /// <summary>A leaf title label (Ribbon = e06-00 while Cozy6) over mockup box x0..x1, y0..y1.</summary>
        void Title43(RectTransform r, string name, float x0, float y0, float x1, float y1, string text, float px)
        {
            Ribbon(r, name, MX(x0), MY(y0), MX(x1) - MX(x0), MY(y1) - MY(y0), text, px);
        }

        /// <summary>A label / value row with a thin rule under it (mockup coords; value right-aligned at x1).</summary>
        Text Row(RectTransform r, string name, float x0, float y, float x1, float h, string label, string value, bool rule)
        {
            T(r, name + "L", x0, y, x1, y + h, label, Caption, Soft43, TextAnchor.MiddleLeft);
            Text v = T(r, name + "V", x0, y, x1, y + h, value, Value, Ink43, TextAnchor.MiddleRight);
            if (rule)
            {
                Image line = Pic(r, name + "Rule", MX(x0), MY(y + h) - 0.5f, MX(x1) - MX(x0), 1.2f, null, false);
                line.enabled = true; line.color = RoSoftTheme.Hex("#DCC3A5");
            }
            return v;
        }

        void BuildV43(RectTransform left, RectTransform right)
        {
            // ---- the four paper panels ----
            Panel(left, "PanelProfile", 318f, 236f, 842f, 556f);
            Panel(left, "PanelCore", 325f, 578f, 842f, 750f);
            // no Additional Info (user 23/12/2026: data the game does not track, no help): the Attribute panel takes the whole right tray
            Panel(right, "PanelAttribute", 858f, 236f, 1352f, 752f);

            // ---- identity: ring + hero, bookmark, nameplate, Lv + EXP, five info rows, CP plate ----
            PieceAt(left, "Ring", 362f, 296f, 568f, 502f, "e07-07").color = new Color(1f, 1f, 1f, 0.75f);
            hero = HeroBox(left, "Hero", MX(467f), MY(508f), MS(230f));
            // no bookmark (user 23/12/2026: "bỏ cái lá cờ đi")
            Title43(left, "Heading", 455f, 238f, 740f, 280f, "Profile", Title);

            Slice(left, "NamePlate", MX(595f), MY(295f), MX(818f) - MX(595f), MY(333f) - MY(295f), "e07-02", 0.45f);
            nameText = T(left, "Name", 608f, 295f, 810f, 333f, "", NameSize, Ink43, TextAnchor.MiddleLeft);
            lvText = T(left, "Lv", 595f, 340f, 648f, 367f, "", Value, Ink43, TextAnchor.MiddleLeft);
            Slice(left, "ExpTrack", MX(650f), MY(343f), MX(820f) - MX(650f), MY(365f) - MY(343f), "e07-04", 0.49f);
            float fx = MX(652f), fy = MY(345f), fw = MX(818f) - fx, fh = MY(363f) - fy;
            expFill = Slice(left, "ExpFill", fx, fy, fw, fh, "e07-05", 0.49f);
            expMaxW = fw / S; expH = fh / S;
            expText = T(left, "ExpText", 650f, 343f, 820f, 365f, "", 12.5f, Ink43, TextAnchor.MiddleCenter);

            string[] rowNames = { "Class", "Race", "Zodiac", "Guild", "Title" };
            for (int i = 0; i < rowNames.Length; i++)
            {
                float y = 376f + i * 28f;
                IconAt(left, "InfoIcon" + i, 615f, y + 13f, 24f, InfoIcon[i]);
                Text v = Row(left, "Info" + i, 636f, y, 818f, 26f, rowNames[i], i == 0 ? "" : Dash, i < rowNames.Length - 1);
                if (i == 0) classRow = v;
            }

            // no CP plate (user 23/12/2026: "dẹp cái CP ở dưới chân character"): cpText stays null, RefreshMusic skips it

            // ---- Core Stats: two columns of six, a thin divider ----
            Title43(left, "CoreHeading", 468f, 559f, 702f, 592f, "Core Stats", Sub);
            for (int i = 0; i < 12; i++)
            {
                bool second = i >= 6;
                float y = 596f + (i % 6) * 23.2f;
                float ix = second ? 610f : 372f, x0 = second ? 632f : 394f, x1 = second ? 812f : 540f;
                IconAt(left, "CoreIcon" + i, ix, y + 11f, 22f, 6 + i);
                T(left, "CoreName" + i, x0, y, x1, y + 22f, CoreNames[i], Caption, Soft43, TextAnchor.MiddleLeft);
                core[i] = T(left, "CoreVal" + i, x0, y, x1, y + 22f, Dash, Value, Ink43, TextAnchor.MiddleRight);
            }
            Image div = Pic(left, "CoreDivider", MX(566f), MY(600f), 1.2f, MY(734f) - MY(600f), null, false);
            div.enabled = true; div.color = RoSoftTheme.Hex("#DCC3A5");

            // ---- Attribute: painted chart background, the data polygon on it, six icon + name + value blocks ----
            Title43(right, "Heading", 965f, 238f, 1235f, 280f, "Attribute", Title);
            // the mockup's chart (centre 1100, 398) grown 1.45x round the middle of the now full-height panel
            const float k = 1.45f, ocx = 1100f, ocy = 398f, cx = 1105f, cy = 505f;
            float bgH = MS(150f * k), bgW = bgH * 242f / 267f;
            Pic(right, "RadarBack", MX(cx) - bgW * 0.5f, MY(cy) - bgH * 0.5f, bgW, bgH, "e07-08");
            float rad = bgH * 0.5f * 0.90f; // the polygon reaches the painted corner dots
            Vector2 rp = Loc(right, MX(cx) - rad, MY(cy) - rad);
            radar = UiKit.Rect(right, "Radar", rp.x, rp.y, 2f * rad / S, 2f * rad / S).gameObject.AddComponent<StarJournalRadarGraphic>();
            radar.raycastTarget = false;
            radar.DrawGrid = false; radar.Fill = RadarFill; radar.Edge = RadarEdge;
            radar.Radius = rad / S; radar.LineWidth = 1.4f / S;
            // label blocks: STR top, AGI upper right, DEX lower right, VIT bottom, INT lower left, LUK upper left (icon left of the name, value under the name)
            float[] ix2 = { 1066f, 1213f, 1213f, 1068f, 942f, 942f }, iy2 = { 304f, 346f, 444f, 492f, 444f, 349f };
            for (int i = 0; i < 6; i++)
            {
                float lx = cx + (ix2[i] - ocx) * k, ly = cy + (iy2[i] - ocy) * k;
                IconAt(right, "AttrIcon" + i, lx, ly, 42f, i);
                float tx = lx + 28f;
                T(right, "AttrName" + i, tx, ly - 26f, tx + 80f, ly, AttrNames[i], Sub, Ink43, TextAnchor.MiddleLeft);
                attrValue[i] = T(right, "AttrVal" + i, tx, ly - 1f, tx + 80f, ly + 26f, Dash, Sub + 1f, Ink43, TextAnchor.MiddleLeft);
            }

            // "?" explains where the six attributes come from (they are derived: the game has no STR / AGI ... stats)
            Image q = PieceAt(right, "Help", 1273f, 243f, 1311f, 281f, "e03-19");
            Text qt = T(right, "HelpMark", 1273f, 243f, 1311f, 281f, "?", Sub, Ink43, TextAnchor.MiddleCenter);
            q.raycastTarget = true;
            U.Clickable(q, () => { if (help != null) help.SetActive(!help.activeSelf); }, true);
            qt.transform.SetParent(q.transform, true);
            Image card = Slice(right, "HelpCard", MX(905f), MY(290f), MX(1310f) - MX(905f), MY(520f) - MY(290f), "e07-00", 0.3f, MS(26f));
            card.raycastTarget = true;
            T(right, "HelpText", 925f, 300f, 1295f, 510f,
                "Attributes are worked out from your real stats:\nSTR = ATK\nAGI = move speed %\nDEX = crit rate %\nVIT = max HP / 10\nINT = max MP / 10\nLUK = not tracked yet", Caption, Ink43, TextAnchor.UpperLeft)
                .transform.SetParent(card.transform, true);
            help = card.gameObject;
            help.SetActive(false);
            help.transform.SetAsLastSibling();
        }
    }
}
