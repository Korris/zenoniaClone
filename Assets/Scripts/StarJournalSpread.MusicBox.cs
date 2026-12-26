using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;
using UnityEngine.UI;
using ZenoniaProto.Rpg;
using L = ZenoniaProto.StarJournalMusicLayout;
using U = ZenoniaProto.StarJournalUi;

namespace ZenoniaProto
{
    /// <summary>
    /// Shared helpers of the Celestial Music Box chapters (every *.MusicBox.cs of the seven spreads). The box host scales the old two-page content by L.Scale, so each chapter is
    /// laid out in SCREEN coordinates of the 1280 x 720 frame and converted to page-root content units here: screen = InnerOrigin + Scale * (root position + HomeOf(root)); sizes and
    /// font px divide by Scale. Loc / Pic / Slice / Tx take screen px. Each page was measured from ChatGPT's 1672 x 941 mockup (docs/reference/ui/hud-redesign-261223/musicbox/
    /// page-0N-*-mockup-chatgpt.png) scaled by 0.6 onto the real paper (565 px mockup tray = ~340 px of safe width: x 285..625 left, 660..1005 right, y 203..535).
    /// Painted pieces only (kit e01 / e02 / e03, paper bag stat icons); nothing is drawn in code.
    /// </summary>
    public abstract partial class StarJournalSpread
    {
        // ChatGPT Soft Brass palette: main ink #594237, secondary #806653, teal accents
        protected static readonly Color Ink = RoSoftTheme.Hex("#594237"), InkSoft = RoSoftTheme.Hex("#806653"), RuleTint = new Color(0.773f, 0.643f, 0.467f, 0.8f);
        protected static readonly Color Good = RoSoftTheme.Hex("#568B53");
        protected const string Dash = "—";
        protected static float S { get { return L.Scale; } }

        // ---- the real paper of the music box as measured on the in-game capture (docs/reference/ui/hud-redesign-261223/ingame/): left tray centre, right tray centre ----
        protected const float TrayLeftCx = 452f, TrayRightCx = 832f;

        // ---- coordinate helpers (screen px of the 1280 x 720 frame -> content units of a page root) ----
        protected Vector2 Loc(RectTransform root, float sx, float sy)
        {
            Vector2 o = L.InnerOrigin, home = HomeOf(root);
            return new Vector2((sx - o.x) / S - home.x, (sy - o.y) / S - home.y);
        }

        protected Image Pic(RectTransform r, string name, float sx, float sy, float sw, float sh, string piece, bool keepAspect = true)
        {
            Vector2 p = Loc(r, sx, sy);
            Image img = U.Img(r, name, p.x, p.y, sw / S, sh / S, piece);
            img.preserveAspect = keepAspect;
            return img;
        }

        /// <summary>A 9-slice kit piece; the corners keep their art proportions at height sh (frac = border as a fraction of the short side) or measure `corner` screen px when given.</summary>
        protected Image Slice(RectTransform r, string name, float sx, float sy, float sw, float sh, string id, float frac, float corner = 0f)
        {
            Vector2 p = Loc(r, sx, sy);
            return StarJournal.SlicedPiece(r, name, new Rect(p.x, p.y, sw / S, sh / S), id, frac, corner > 0f ? corner / S : frac * Mathf.Min(sw, sh) / S);
        }

        /// <summary>Swaps the kit piece of a sliced image (a chip turning teal), keeping its corner size.</summary>
        protected static void SetSlice(Image img, string id, float frac)
        {
            Sprite s = AstralCompassArt.Sliced(AstralJournalArt.Box(id), frac);
            img.sprite = s;
            img.type = Image.Type.Sliced;
            img.enabled = s != null;
            if (s != null) img.pixelsPerUnitMultiplier = Mathf.Max(0.01f, s.border.x / Mathf.Max(1f, frac * Mathf.Min(img.rectTransform.sizeDelta.x, img.rectTransform.sizeDelta.y)));
        }

        protected Text Tx(RectTransform r, string name, float sx, float sy, float sw, float sh, string text, float px, Color c, TextAnchor a)
        {
            Vector2 p = Loc(r, sx, sy);
            return U.Txt(r, name, p.x, p.y, sw / S, sh / S, text, Mathf.RoundToInt(px / S), c, a, RoSoftTheme.ExtraBold);
        }

        /// <summary>A label filling its host (a pill / button); cream with the teal rim on a teal host, brown ink on a cream one.</summary>
        protected Text Label(Image host, string text, float px, bool onTeal)
        {
            int size = Mathf.RoundToInt(px / S);
            if (onTeal) return U.OnButton(host.transform, text, size);
            Text t = U.Txt(host.transform, "Label", 0f, 0f, 1f, 1f, text, size, Ink, TextAnchor.MiddleCenter, RoSoftTheme.ExtraBold);
            RectTransform rt = t.rectTransform;
            rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one; rt.offsetMin = Vector2.zero; rt.offsetMax = Vector2.zero;
            return t;
        }

        /// <summary>A kit pill button with a caption; click optional. Teal pieces (e01-14 / e01-19) get the cream label.</summary>
        protected Image Btn(RectTransform r, string name, float sx, float sy, float sw, float sh, string id, string text, float px, Action click)
        {
            Image img = Slice(r, name, sx, sy, sw, sh, id, 0.45f);
            bool teal = id == "e01-14" || id == "e01-15" || id == "e01-19";
            Label(img, text, px, teal);
            if (click != null) U.Clickable(img, click);
            return img;
        }

        /// <summary>Teal ribbon with a cream title on it (kit e01-19 teal pill with brass star tips).</summary>
        protected void Ribbon(RectTransform r, string name, float sx, float sy, float sw, float sh, string text, float px)
        {
            Image pill = Slice(r, name, sx, sy, sw, sh, "e01-19", 0.45f);
            if (AstralJournalArt.Cozy6) // e06-00 paper label with leaf tips (612 x 140): ends = 17 % of the width each, kept unstretched at the label's height
            {
                float pad = 4f; // the leaves poke a little above / below the label box
                RectTransform rt = pill.rectTransform;
                rt.sizeDelta = new Vector2(rt.sizeDelta.x, rt.sizeDelta.y + 2f * pad / S);
                rt.anchoredPosition = new Vector2(rt.anchoredPosition.x, rt.anchoredPosition.y + pad / S);
                Sprite s = AstralCompassArt.SlicedXY("e06-00", 0.17f, 0.30f);
                if (s != null)
                {
                    pill.sprite = s;
                    pill.pixelsPerUnitMultiplier = s.border.y / Mathf.Max(0.01f, 0.30f * rt.sizeDelta.y);
                }
            }
            U.OnButton(pill.transform, text, Mathf.RoundToInt(px / S));
        }

        /// <summary>The chapter title ribbon centred on the tray (spec: 220 x 28 at y 201).</summary>
        protected void Heading(RectTransform r, string text, float w = 220f)
        {
            Ribbon(r, "Heading", (r == Right ? TrayRightCx : TrayLeftCx) - w * 0.5f, 201f, w, 29f, text, 20f);
        }

        /// <summary>Brown wooden plaque (kit e01-04) with a cream title: a sub-heading inside a tray. Returns the label.</summary>
        protected Text Plaque(RectTransform r, string name, float sx, float sy, float sw, float sh, string text, float px)
        {
            Image wood = Slice(r, name, sx, sy, sw, sh, "e01-04", 0.49f);
            return U.OnButton(wood.transform, text, Mathf.RoundToInt(px / S));
        }

        /// <summary>One thin row: label left (secondary brown), value right (bold brown), a rule under it.</summary>
        protected Text InfoRow(RectTransform r, string name, float x, float y, float w, float h, float labelW, string label, string value, float px, bool rule)
        {
            Tx(r, name + "L", x, y, labelW, h, label, px, InkSoft, TextAnchor.MiddleLeft);
            Text v = Tx(r, name + "V", x + labelW, y, w - labelW, h, value, px, Ink, TextAnchor.MiddleRight);
            if (rule) Pic(r, name + "Rule", x, y + h - 1f, w, 2f, "rule-short", false).color = RuleTint;
            return v;
        }

        /// <summary>The cream paper card (kit e01-05) used for the sub-panels of a tray.</summary>
        protected Image Panel(RectTransform r, string name, float sx, float sy, float sw, float sh)
        {
            return Slice(r, name, sx, sy, sw, sh, "e01-05", 0.22f, 12f);
        }

        /// <summary>A StarJournalCell (item / worn / skill slot) placed by screen px.</summary>
        protected StarJournalCell SlotCell(RectTransform r, string name, float sx, float sy, float ssize, string kind, Action click)
        {
            Vector2 p = Loc(r, sx, sy);
            return new StarJournalCell(r, name, p.x, p.y, ssize / S, ssize / S, kind, click);
        }

        /// <summary>The live hero (HeroPortraitView render) with his feet at screen (cx, feetY) standing `heroH` px tall: the render holds him at ~50 % of its height with the feet 22 % above the bottom.</summary>
        protected RawImage HeroBox(RectTransform r, string name, float cx, float feetY, float heroH)
        {
            float h = heroH / 0.497f, w = h * 672f / 528f;
            Vector2 p = Loc(r, cx - w * 0.5f, feetY + 0.22f * h - h);
            RawImage img = UiKit.Rect(r, name, p.x, p.y, w / S, h / S).gameObject.AddComponent<RawImage>();
            img.raycastTarget = false;
            return img;
        }

        // ---- painted icons that exist (paper bag set); null = none drawn ----
        static readonly Dictionary<string, Sprite> paperIcons = new Dictionary<string, Sprite>();

        /// <summary>A painted icon of Resources/Sprites/ui/paper/bag/ ("icon-stat-hp", "icon-filter-weapon"); null when there is none.</summary>
        protected static Sprite PaperIcon(string file)
        {
            if (file == null) return null;
            Sprite s;
            if (paperIcons.TryGetValue(file, out s)) return s;
            Texture2D tex = Resources.Load<Texture2D>("Sprites/ui/paper/bag/" + file);
            if (tex != null) { tex.wrapMode = TextureWrapMode.Clamp; s = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f), 100f); }
            paperIcons[file] = s;
            return s;
        }

        /// <summary>A paper-bag icon at screen px; skipped (and reported) when the game has no painted icon for it.</summary>
        protected Image Icon(RectTransform r, string name, float sx, float sy, float size, string file)
        {
            Sprite s = PaperIcon(file);
            if (s == null) return null;
            Image img = Pic(r, name, sx, sy, size, size, null);
            img.sprite = s; img.enabled = true; img.preserveAspect = true;
            return img;
        }

        // ---- shared numbers ----
        protected static string N(long v) { return v.ToString("N0", CultureInfo.InvariantCulture); }

        /// <summary>Combat Power: derived (the game has no such stat), the same formula as the Profile chapter.</summary>
        protected static string CpText(PlayerState p)
        {
            int atk = Mathf.RoundToInt(p.DamageAtk);
            return "CP  " + N(atk * 4L + p.Def * 3L + p.MaxHp / 5 + p.MaxMp / 10);
        }
    }
}
