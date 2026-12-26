using UnityEngine;
using UnityEngine.UI;
using ZenoniaProto.Rpg;

namespace ZenoniaProto
{
    /// <summary>
    /// Top-left status of the RO Soft HUD (02-hud.png): the hero's round portrait (the live layered hero, RoHudPortraits) in the ivory ring with the star, the navy "Lv. N" pill,
    /// and on the ivory plate HP / MP bars with "cur / max" and the EXP bar with its percentage. Under the plate: StatusIcons, the row of
    /// buff / status icons (HudBuffRow; other status kinds such as poison add their icons to this anchor). Texts change only when their
    /// numbers change. Built and ticked by RpgHud while RoHud.Active.
    /// </summary>
    public sealed partial class RoHudStatus
    {
        // Layout measured on 02-hud.png (05/12, 1 mockup px = 0.68 units, origin = the portrait's top-left; Root sits at Margin, 4):
        // portrait 94.5 (mockup 90 + 5 %, ChatGPT review; ring art sheet L, docs/reference/ui-hud-fix-261205/), plate 20..93, Lv pill 83,8 69x22 overlapping the
        // plate's top edge, labels right-aligned at 121, bars 128..293 x 18.5 at pitch 21 (the art's soft rim eats ~2 units; ChatGPT
        // reviews 05/12: "bars 40 % thicker", then "+15-20 %" and Lv pill 20-25 % wider; plate 77 high to hold them), Nunito Bold made heavy (RoHud.Heavy):
        // Lv 16, labels 14, values 13 white with a thin outline in the bar's dark shade.
        const float PortraitY = 0f, LabelX = 90f, LabelW = 31f, BarX = 127.8f, BarW = 164.6f, BarH = 18.5f, RowTop = 31f, RowPitch = 21f;
        const float PlateTop = 20f, LvX = 83f, LvY = 7.5f, LvW = 84f, LvH = 24f;
        // hud-status-ring (ChatGPT sheet L, band ~4.5 % after the review asked for a thinner, less blue ring) is 202x208 px with its circle
        // centred at (100.5, 105.5) and 199 px across (the star pokes out top-right); hud-portrait-mask's disc is 77.7 % of its 180 px box,
        // so the mask box is sized to put that disc under the ring's inner edge (181 px).
        const float RingArtW = 202f, RingArtH = 208f, RingCx = 100.5f, RingCy = 105.5f, RingOuter = 199f, RingHole = 181f, MaskDisc = 140f / 180f;
        static readonly Color LabelInk = RoSoftTheme.Hex("#1E3562");
        /// <summary>Top of the status icon row, units below the top of the safe area (RoHudParty starts under it).</summary>
        public const float IconsTop = PlateTop + RoHud.StatusPlateH + 4f, IconSize = 20f;
        const float ClassicBottom = IconsTop + IconSize + 4f; // the seconds badges hang 4 under the cells
        /// <summary>Height of the block incl. the buff icon row (the party list starts under it); the Astral Compass block is a little taller.</summary>
        public static float Bottom { get { return AstralHudFlat.On ? AstralHudFlat.StatusHeight : AstralHud.On ? AstralHud.StatusHeight : ClassicBottom; } }

        public RectTransform Root;
        /// <summary>Anchor of the status icons under the HP bar (buffs now; poison and other states append here).</summary>
        public RectTransform StatusIcons;
        Image face;
        HeroAnimalPortrait portrait; // painted fallback (a class without layered art)
        RawImage live;               // the real layered hero (RoHudPortraits slot 0)
        Text level, hpText, mpText, expText;
        Text heroName;      // flat PC kit only (RoHudStatus.Flat.cs): the hero's name on the plate's top row
        string shownName;
        System.Action<float> setHp, setMp, setExp; // the bar of either look (RoHud.Bar / AstralHudBar)
        System.Action relayout;
        HudBuffRow buffs;
        int lastLevel = -1, lastHp = -1, lastMaxHp = -1, lastMp = -1, lastMaxMp = -1, lastExp = -1, lastTenths = -1;
        HeroController lastHero;
        string lastLook;
        bool laidOut;

        public RoHudStatus(RectTransform safe)
        {
            if (AstralHud.On) { BuildAstral(safe); return; } // Astral Compass look: RoHudStatus.Astral.cs
            Root = UiKit.Rect(safe, "RoHudStatus", RoHud.Margin, 4f, RoHud.StatusPlateX + RoHud.StatusPlateW, Bottom);
            Root.localScale = new Vector3(RoHud.PcScale, RoHud.PcScale, 1f); // PC profile: 7 % smaller from the top-left pivot (RO3 review)
            RectTransform plate = RoHud.TopLeftBox(Root, "Plate", RoHud.StatusPlateX, PlateTop, RoHud.StatusPlateW, RoHud.StatusPlateH);
            RoHud.Art(plate, "hud-status-panel");

            // The Lv pill goes under the ring (02-hud.png: the ring overlaps its left end).
            RectTransform lv;
            level = RoHud.Pill(Root, "Level", RoHud.TopLeft, RoHud.TopLeft, LvX, -LvY, LvH, "hud-status-lv", null, 0f, "Lv. 1", 16, RoHud.TextOnNavy, out lv, LvW);
            lv.GetComponent<Image>().pixelsPerUnitMultiplier = 48f / LvH; // hud-status-lv is 48 px high: round ends at this height
            RoHud.Heavy(level, 0.45f);

            // Portrait: the round mask with its opaque sky gradient, the hero's face layers, the thin ring with its star on top.
            float d = RoHud.PortraitSize, k = d / RingOuter, c = d * 0.5f;
            RectTransform ring = RoHud.TopLeftBox(Root, "Portrait", 0f, PortraitY, d, d);
            float mw = RingHole * k / MaskDisc, mh = mw * 184f / 180f; // hud-portrait-mask art is 180x184
            RectTransform maskBox = RoHud.TopLeftBox(ring, "MaskBox", c - mw * 0.5f, c - mh * 0.5f, mw, mh);
            RectTransform m = RoHudPortraits.Frame(maskBox); // the disc fills the ring's hole: no map shows through (user 20/11)
            face = UiKit.Fill(m, "Face").gameObject.AddComponent<Image>();
            face.raycastTarget = false;
            face.rectTransform.localScale = new Vector3(0.88f, 0.88f, 1f); // a bust like 02-hud.png, not a face crop
            face.rectTransform.anchoredPosition = new Vector2(0f, -5f);
            portrait = new HeroAnimalPortrait(face);
            live = RoHudPortraits.Make(m, 0);
            RoHud.Art(RoHud.TopLeftBox(ring, "Ring", c - RingCx * k, c - RingCy * k, RingArtW * k, RingArtH * k), "hud-status-ring");
            NameTags.Occlude(ring); NameTags.Occlude(plate); // a hero walking under the HUD: its IMGUI name tag / role shield stays off the portrait

            RoHud.Bar hp = Row("Hp", 0, "HP", "hud-status-hp", new Color32(112, 18, 30, 235), out hpText);
            RoHud.Bar mp = Row("Mp", 1, "MP", "hud-status-mp", new Color32(18, 52, 122, 235), out mpText);
            RoHud.Bar exp = Row("Exp", 2, "EXP", "hud-status-exp", new Color32(14, 92, 90, 235), out expText);
            setHp = hp.Set; setMp = mp.Set; setExp = exp.Set;
            relayout = () => { hp.Relayout(); mp.Relayout(); exp.Relayout(); };

            StatusIcons = RoHud.TopLeftBox(Root, "StatusIcons", LabelX, IconsTop, BarX + BarW - LabelX, IconSize);
            buffs = new HudBuffRow(StatusIcons, 0f, 0f, IconSize, true); // RO cells, seconds in a corner badge (poison first)
        }

        RoHud.Bar Row(string name, int i, string caption, string fill, Color shade, out Text value)
        {
            float y = RowTop + i * RowPitch;
            Text label = RoHud.Label(RoHud.TopLeftBox(Root, name + "Label", LabelX, y - 2f, LabelW, BarH + 4f), caption, 14, LabelInk, TextAnchor.MiddleRight);
            RoHud.Heavy(label, 0.5f);
            var bar = new RoHud.Bar(Root, name, BarX, y, BarW, BarH, "hud-status-track", fill, true);
            value = RoHud.Label(UiKit.Fill(bar.Root, "Value"), "", 13, Color.white, TextAnchor.MiddleCenter);
            RoHud.Heavy(value, 0.35f);
            Outline rim = value.gameObject.AddComponent<Outline>(); // 02-hud.png: white numbers rimmed thinly in the bar's own dark shade
            rim.effectColor = shade;
            rim.effectDistance = new Vector2(0.65f, -0.65f);
            return bar;
        }

        public void SetActive(bool on)
        {
            if (Root.gameObject.activeSelf != on) Root.gameObject.SetActive(on);
            if (!on) RoHudPortraits.Idle();
        }

        public void Refresh(HeroController hero, PlayerState p)
        {
            if (!laidOut) { laidOut = true; relayout(); }
            bool real = RoHudPortraits.Show(live, 0, hero); // follows hairstyle / colours / hat changes by itself
            if (face.gameObject.activeSelf == real) face.gameObject.SetActive(!real);
            string look = hero.Class.Name + hero.PlayerName; // a class switch or a new look
            if (!real && (hero != lastHero || look != lastLook)) { lastHero = hero; lastLook = look; portrait.Show(hero); }
            if (p.Level != lastLevel) { lastLevel = p.Level; level.text = "Lv. " + p.Level; lastExp = -1; }
            int h = Mathf.CeilToInt(p.Hp), m = Mathf.FloorToInt(p.Mp);
            bool grouped = AstralHud.On; // the Astral mockup writes 12,860 / 12,860
            string sep = heroName != null ? "/" : " / "; // flat PC mockup: "95/95"
            if (heroName != null)
            {
                string n = string.IsNullOrEmpty(hero.PlayerName) ? hero.Class.Name : hero.PlayerName;
                if (n != shownName) { shownName = n; heroName.text = n; }
            }
            if (h != lastHp || p.MaxHp != lastMaxHp) { lastHp = h; lastMaxHp = p.MaxHp; hpText.text = grouped ? Num(h) + sep + Num(p.MaxHp) : h + " / " + p.MaxHp; }
            if (m != lastMp || p.MaxMp != lastMaxMp) { lastMp = m; lastMaxMp = p.MaxMp; mpText.text = grouped ? Num(m) + sep + Num(p.MaxMp) : m + " / " + p.MaxMp; }
            setHp(p.MaxHp > 0 ? p.Hp / p.MaxHp : 0f);
            setMp(p.MaxMp > 0 ? p.Mp / p.MaxMp : 0f);
            if (p.Exp != lastExp)
            {
                lastExp = p.Exp;
                float r = p.Level >= Leveling.MaxLevel ? 1f : Leveling.ProgressRatio(p.Level, p.Exp);
                setExp(r);
                int tenths = Mathf.FloorToInt(r * 1000f);
                if (tenths != lastTenths) { lastTenths = tenths; expText.text = p.Level >= Leveling.MaxLevel ? "MAX" : (tenths / 10) + "." + (tenths % 10) + "%"; }
            }
            buffs.Refresh(hero);
        }
    }
}
