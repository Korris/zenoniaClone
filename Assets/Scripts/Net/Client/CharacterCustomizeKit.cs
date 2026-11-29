using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace ZenoniaProto
{
    public sealed partial class CharacterCustomizeScreen
    {
        // ---- art: ChatGPT kit (docs/reference/ui/character-creation-appearance/mockup-chatgpt-2-appearance.png, -3-name-create.png), cut by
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

        static readonly Color Ink = new Color32(0x34, 0x2F, 0x2B, 0xFF), InkSoft = new Color32(0x5E, 0x4A, 0x3A, 0xFF), Cream = new Color32(0xFF, 0xF8, 0xED, 0xFF);
        static readonly Color NameInk = new Color32(0x5E, 0x4A, 0x3A, 0xFF), NameBad = new Color32(0xC0, 0x3A, 0x30, 0xFF), ButtonShadow = new Color32(0x3A, 0x22, 0x10, 0x90);

        static Font serif;
        static Font Serif { get { return serif != null ? serif : serif = Resources.Load<Font>("Fonts/CrimsonText/CrimsonText-Bold"); } }

        static Sprite Kit(string name)
        {
            Vector4 b;
            Borders.TryGetValue(name, out b);
            return UiArt.Get("char-create/" + name, b);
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
        /// A kit button like a CSS box: sliced skin (btn-blue / btn-gold / btn-teal), content row = icon + label centred both ways
        /// (HorizontalLayoutGroup, padding 0 / 18, gap 10). Light label on blue / teal with a thin brown shadow, ink label on gold.
        /// </summary>
        static Button KitButton(Transform parent, string name, string skin, string icon, float x, float y, float w, float h, string text, int size, System.Action onClick, out Text label)
        {
            Image bg = Sliced(parent, name, skin, x, y, w, h, 108f / h);
            bg.raycastTarget = true;
            RectTransform row = UiKit.Fill(bg.rectTransform, "Row");
            var lay = row.gameObject.AddComponent<HorizontalLayoutGroup>();
            lay.padding = new RectOffset(18, 18, 0, 4); // the painted bevel is thicker at the bottom
            lay.spacing = 10f;
            lay.childAlignment = TextAnchor.MiddleCenter;
            lay.childControlWidth = lay.childControlHeight = true;
            lay.childForceExpandWidth = lay.childForceExpandHeight = false;
            bool gold = skin == "btn-gold";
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

        /// <summary>Section title "◆—— Hair Style ——◆": the serif title centred, the kit divider split in two halves (Filled) leaving a gap of `gap` around the words.</summary>
        static Text Header(Transform panel, string name, float panelW, float y, string text, float lineW)
        {
            Text t = Txt(panel, name, 0f, y, panelW, 34f, text, 24, Ink, TextAnchor.MiddleCenter, Serif);
            float half = t.preferredWidth * 0.5f + 12f, cx = panelW * 0.5f, w = lineW;
            for (int side = 0; side < 2; side++)
            {
                Image d = Pic(panel, name + (side == 0 ? "LineL" : "LineR"), Kit("divider"), side == 0 ? cx - half - w * 0.5f : cx + half - w * 0.5f, y + 10f, w, 14f);
                d.preserveAspect = false;
                d.type = Image.Type.Filled;
                d.fillMethod = Image.FillMethod.Horizontal;
                d.fillOrigin = side == 0 ? (int)Image.OriginHorizontal.Left : (int)Image.OriginHorizontal.Right;
                d.fillAmount = 0.5f;
                d.rectTransform.SetAsFirstSibling();
            }
            return t;
        }
    }
}
