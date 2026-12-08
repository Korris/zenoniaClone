using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace ZenoniaProto
{
    public sealed partial class CharacterCustomizeScreen
    {
        // ---- art (RO Soft Fantasy since 06/12/2026: Sprites/ui/char-create-fantasy, docs/reference/ui/character-create-fantasy/, FantasyBorders below; the
        // Adventure kit below stays as the backup and fills pieces Fantasy did not repaint): ChatGPT kit (docs/reference/ui/character-creation-appearance/mockup-chatgpt-2-appearance.png, -3-name-create.png), cut by
        // Tools/cut-ui-paper-sheet.py Tools/ui-ro-soft-sheets/char-create-a-kit.json into Sprites/ui/char-create; background, logo, title ribbon and
        // pedestal are the hero select's (Sprites/ui/hero-select-ro). Borders = Tools/ui-ro-soft-sheets/char-create-borders.json (art px: l, b, r, t).
        static readonly Dictionary<string, Vector4> Borders = new Dictionary<string, Vector4>
        {
            { "panel-tall", new Vector4(64, 64, 64, 64) }, { "panel-wide", new Vector4(90, 80, 90, 80) }, { "tray", new Vector4(30, 30, 30, 30) },
            { "card", new Vector4(26, 26, 26, 26) }, { "card-selected", new Vector4(30, 30, 30, 30) }, { "divider", new Vector4(40, 0, 40, 0) },
            { "step", new Vector4(46, 10, 46, 10) }, { "step-active", new Vector4(46, 10, 46, 10) },
            { "btn-blue", new Vector4(44, 30, 44, 30) }, { "btn-gold", new Vector4(44, 30, 44, 30) }, { "btn-teal", new Vector4(44, 30, 44, 30) },
            { "name-field", new Vector4(40, 0, 40, 0) }, { "error-strip", new Vector4(30, 0, 30, 0) },
        };

        // RO Soft Fantasy ink (docs/reference/ui/character-create-fantasy/spec-chatgpt.txt): titles navy, body ink blue, hints grey blue, white on teal, error rose.
        static readonly Color Ink = new Color32(0x17, 0x3F, 0x75, 0xFF), InkSoft = new Color32(0x32, 0x56, 0x6B, 0xFF), Cream = Color.white;
        static readonly Color NameInk = new Color32(0x32, 0x56, 0x6B, 0xFF), NameBad = new Color32(0xC9, 0x4C, 0x59, 0xFF), ButtonShadow = new Color32(0x0E, 0x5E, 0x55, 0x80);

        // Fantasy titles / buttons: Nunito ExtraBold (the Adventure look used Crimson Text serif).
        static Font Serif { get { return RoSoftTheme.ExtraBold; } }

        // 9-slice borders (art px: l, b, r, t) of the RO Soft Fantasy kit (06/12/2026, Sprites/ui/char-create-fantasy, Tools/ui-ro-soft-sheets/char-create-fantasy-*.json).
        static readonly Dictionary<string, Vector4> FantasyBorders = new Dictionary<string, Vector4>
        {
            { "btn-gold", new Vector4(61, 0, 61, 0) },
            { "btn-teal", new Vector4(68, 0, 68, 0) },
            { "btn-white", new Vector4(68, 0, 68, 0) },
            { "card", new Vector4(36, 36, 36, 36) },
            { "card-selected", new Vector4(36, 36, 36, 36) },
            { "error-strip", new Vector4(38, 0, 38, 0) },
            { "name-field", new Vector4(52, 0, 52, 0) },
            { "panel-tall", new Vector4(60, 60, 60, 60) },
            { "step", new Vector4(51, 0, 51, 0) },
            { "step-active", new Vector4(52, 0, 52, 0) },
            { "tray", new Vector4(36, 36, 36, 36) },
        };

        /// <summary>A piece of the RO Soft Fantasy kit, or of the old Adventure kit (char-create, kept as the backup) when Fantasy did not repaint it.</summary>
        static Sprite Kit(string name)
        {
            Vector4 b, fb;
            Borders.TryGetValue(name, out b);
            FantasyBorders.TryGetValue(name, out fb);
            return UiFantasyKit.Get(UiFantasyKit.CharCreate, UiFantasyKit.CharCreateOld, name, fb, b);
        }

        /// <summary>Plain art at stage coordinates (top-left origin, y down); pivot = which point of the image sits at (x, y).</summary>
        static Image Pic(Transform parent, string name, Sprite art, float x, float y, float w, float h, Vector2? pivot = null)
        {
            RectTransform rt = UiKit.Rect(parent, name, x, y, w, h);
            if (pivot.HasValue) rt.pivot = pivot.Value;
            Image img = rt.gameObject.AddComponent<Image>();
            img.sprite = art;
            img.enabled = art != null; // missing art: nothing, not a white box
            img.preserveAspect = true;
            img.raycastTarget = false;
            return img;
        }

        /// <summary>A 9-slice kit piece; density = art px per UI unit, so the painted corners keep the mockup's size at any box size.</summary>
        static Image Sliced(Transform parent, string name, string art, float x, float y, float w, float h, float density)
        {
            Image img = Pic(parent, name, Kit(art), x, y, w, h);
            img.type = Image.Type.Sliced;
            img.preserveAspect = false;
            img.pixelsPerUnitMultiplier = density;
            return img;
        }

        static Text Txt(Transform parent, string name, float x, float y, float w, float h, string text, int size, Color color, TextAnchor align, Font font = null, bool bold = false)
        {
            RectTransform rt = UiKit.Rect(parent, name, x, y, w, h);
            Text t = rt.gameObject.AddComponent<Text>();
            t.font = font ?? (bold ? RoSoftTheme.Bold : RoSoftTheme.Body);
            t.text = text;
            t.fontSize = size;
            t.color = color;
            t.alignment = align;
            t.alignByGeometry = true; // centred on the glyphs, not the line box (ui-layout-rules: card duel labels)
            t.horizontalOverflow = HorizontalWrapMode.Wrap;
            t.verticalOverflow = VerticalWrapMode.Overflow;
            t.raycastTarget = false;
            t.supportRichText = false;
            return t;
        }

        /// <summary>
        /// A kit button like a CSS box: sliced skin (btn-white / btn-gold / btn-teal), content row = icon + label centred both ways
        /// (HorizontalLayoutGroup, padding 0 / 18, gap 10). White label on teal with a thin dark teal shadow, navy label on white and gold.
        /// </summary>
        static Button KitButton(Transform parent, string name, string skin, string icon, float x, float y, float w, float h, string text, int size, System.Action onClick, out Text label)
        {
            Image bg = Sliced(parent, name, skin, x, y, w, h, 1f);
            if (bg.sprite != null) bg.pixelsPerUnitMultiplier = bg.sprite.rect.height / h; // the whole art height fits the button: round ends stay round
            bg.raycastTarget = true;
            RectTransform row = UiKit.Fill(bg.rectTransform, "Row");
            var lay = row.gameObject.AddComponent<HorizontalLayoutGroup>();
            lay.padding = new RectOffset(18, 18, 0, 3); // the painted bevel is a little thicker at the bottom
            lay.spacing = 10f;
            lay.childAlignment = TextAnchor.MiddleCenter;
            lay.childControlWidth = lay.childControlHeight = true;
            lay.childForceExpandWidth = lay.childForceExpandHeight = false;
            bool gold = skin != "btn-teal"; // navy text on the white and gold skins
            if (icon != null)
            {
                Image ic = Pic(row, "Icon", Kit(icon), 0f, 0f, 1f, 1f);
                var le = ic.gameObject.AddComponent<LayoutElement>();
                le.preferredWidth = le.preferredHeight = h * 0.5f;
            }
            label = Txt(row, "Label", 0f, 0f, 1f, 1f, text, size, gold ? Ink : Cream, TextAnchor.MiddleCenter, Serif);
            label.horizontalOverflow = HorizontalWrapMode.Overflow;
            if (!gold) { Shadow sh = label.gameObject.AddComponent<Shadow>(); sh.effectColor = ButtonShadow; sh.effectDistance = new Vector2(1.5f, -1.5f); }
            Button b = bg.gameObject.AddComponent<Button>();
            b.targetGraphic = bg;
            b.navigation = new Navigation { mode = Navigation.Mode.None };
            b.onClick.AddListener(() => onClick());
            return b;
        }

        /// <summary>A plain art button (turn arrows, dice, clear).</summary>
        static Button ArtButton(Transform parent, string name, string art, float x, float y, float w, float h, System.Action onClick, bool mirror = false)
        {
            Image img = Pic(parent, name, Kit(art), x, y, w, h);
            img.raycastTarget = true;
            if (mirror) { img.rectTransform.pivot = new Vector2(0.5f, 0.5f); img.rectTransform.anchoredPosition += new Vector2(w * 0.5f, -h * 0.5f); img.rectTransform.localScale = new Vector3(-1f, 1f, 1f); }
            Button b = img.gameObject.AddComponent<Button>();
            b.targetGraphic = img;
            b.navigation = new Navigation { mode = Navigation.Mode.None };
            b.onClick.AddListener(() => onClick());
            return b;
        }

        /// <summary>Section title "✦ Hair Style ✦" (Fantasy mockup): the navy ExtraBold title centred, a small blue four-point star each side. lineW is unused since the divider lines went (kept for the callers).</summary>
        static Text Header(Transform panel, string name, float panelW, float y, string text, float lineW)
        {
            Text t = Txt(panel, name, 0f, y, panelW, 34f, text, 24, Ink, TextAnchor.MiddleCenter, Serif);
            const float S = 18f, Gap = 12f;
            float half = t.preferredWidth * 0.5f + Gap, cx = panelW * 0.5f;
            for (int side = 0; side < 2; side++)
                Pic(panel, name + (side == 0 ? "StarL" : "StarR"), Kit("header-star"), side == 0 ? cx - half - S : cx + half, y + 17f - S * 0.5f, S, S);
            return t;
        }
    }
}
