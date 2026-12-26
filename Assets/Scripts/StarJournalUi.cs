using System;
using UnityEngine;
using UnityEngine.UI;

namespace ZenoniaProto
{
    /// <summary>
    /// Building blocks of the Asteria Star Journal pages: images of the painted pieces (StarJournalArt), texts in the game fonts with the
    /// colour tokens of ChatGPT's spec (docs/reference/ui/star-journal/star-journal-impl-spec-chatgpt.txt, 3.6), buttons, item cells.
    /// Coordinates are UiKit's (top-left of the parent, y down), in the 1280 x 720 design units of the spec.
    /// </summary>
    public static class StarJournalUi
    {
        // 3.6 colour tokens
        // Explorer's Flipbook: dark-brown ink (#563522) on cream, teal accent; the navy of the compass / old books stays behind their flags
        static readonly bool Brown = AstralJournalArt.UsesE;
        static readonly bool Box = AstralJournalArt.MusicBox; // Celestial Music Box: ChatGPT's Soft Brass ink (main #594237, secondary #806653)
        public static readonly Color HeadingInk = RoSoftTheme.Hex(Box ? "#594237" : Brown ? "#563522" : "#20234E"), Text = RoSoftTheme.Hex(Box ? "#594237" : Brown ? "#563522" : "#39272E"), TextSoft = RoSoftTheme.Hex(Box ? "#806653" : Brown ? "#7A5A43" : "#674739");
        public static readonly Color Positive = RoSoftTheme.Hex("#197638"), Negative = RoSoftTheme.Hex("#CB352B"), Extra = RoSoftTheme.Hex(Brown ? "#1E7F7C" : "#087D79");
        public static readonly Color Disabled = RoSoftTheme.Hex("#8B7C75"), ButtonText = RoSoftTheme.Hex(Box ? "#594237" : "#FFF9EC"), ButtonRim = RoSoftTheme.Hex(Box ? "#F7E6CB" : Brown ? "#1B5553" : "#19365A"); // Cozy Pastel (music box): brown ink on pastel buttons, light rim (white on pastel was unreadable)
        public static readonly Color Zodiac = new Color(0.39f, 0.79f, 0.91f, 0.9f); // #64CAE9 (R1 review B03)
        public static readonly Color RareInk = RoSoftTheme.Hex("#185C91"), Warning = RoSoftTheme.Hex("#B84938"), SkillName = RoSoftTheme.Hex("#7A1F3D");

        static Font heading;

        /// <summary>
        /// Page headings ("Equipment", "Bag"): round, bold, slanted, hand-lettered in the mockups (ChatGPT asks for Lobster / Berkshire Swash,
        /// which the game does not ship): Baloo 2 ExtraBold drawn italic is the closest face in Resources/Fonts.
        /// </summary>
        public static Font HeadingFont
        {
            get
            {
                if (heading == null) heading = Resources.Load<Font>("Fonts/Baloo2/Baloo2-ExtraBold");
                return heading != null ? heading : RoSoftTheme.Bold;
            }
        }

        public static Image Img(Transform parent, string name, float x, float y, float w, float h, string piece, bool raycast = false, float sliceScale = 0f)
        {
            Image img = UiKit.Rect(parent, name, x, y, w, h).gameObject.AddComponent<Image>();
            img.raycastTarget = raycast;
            StarJournalArt.Set(img, piece, sliceScale);
            if (img.sprite == null && raycast) { img.enabled = true; img.color = new Color(1f, 1f, 1f, 0f); } // still takes taps
            return img;
        }

        public static Text Txt(Transform parent, string name, float x, float y, float w, float h, string text, int size, Color color,
            TextAnchor align = TextAnchor.MiddleLeft, Font font = null, FontStyle style = FontStyle.Normal)
        {
            Text t = UiKit.Rect(parent, name, x, y, w, h).gameObject.AddComponent<Text>();
            t.font = font ?? RoSoftTheme.Bold;
            t.fontStyle = style;
            t.fontSize = size;
            t.color = color;
            t.alignment = align;
            t.text = text;
            t.raycastTarget = false;
            t.horizontalOverflow = HorizontalWrapMode.Overflow;
            t.verticalOverflow = VerticalWrapMode.Overflow;
            t.supportRichText = true;
            t.alignByGeometry = true;
            return t;
        }

        /// <summary>Wrapping text that shrinks (min..max) to stay inside its box (best fit only works with wrap + truncate).</summary>
        public static Text Fit(Text t, int min, int max)
        {
            t.horizontalOverflow = HorizontalWrapMode.Wrap;
            t.verticalOverflow = VerticalWrapMode.Truncate;
            t.resizeTextForBestFit = true; t.resizeTextMinSize = min; t.resizeTextMaxSize = max;
            return t;
        }

        /// <summary>A page heading in the swash serif, navy ink (Equipment 43-48 px).</summary>
        public static Text Heading(Transform parent, string name, float x, float y, float w, float h, string text, int size)
        {
            return Txt(parent, name, x, y, w, h, text, size, HeadingInk, TextAnchor.MiddleCenter, HeadingFont, FontStyle.BoldAndItalic);
        }

        /// <summary>White label with the navy rim of the blue buttons (TMP outline 1-1.5 px in the spec).</summary>
        public static Text OnButton(Transform parent, string text, int size)
        {
            Text t = Txt(parent, "Label", 0f, 0f, 1f, 1f, text, size, ButtonText, TextAnchor.MiddleCenter, RoSoftTheme.ExtraBold);
            RectTransform rt = t.rectTransform;
            rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one; rt.offsetMin = Vector2.zero; rt.offsetMax = Vector2.zero;
            Outline o = t.gameObject.AddComponent<Outline>();
            o.effectColor = ButtonRim;
            o.effectDistance = new Vector2(1.2f, -1.2f);
            return t;
        }

        public static Button Clickable(Graphic g, Action onClick, bool duringTurn = false)
        {
            g.raycastTarget = true;
            Button b = g.gameObject.AddComponent<Button>();
            b.targetGraphic = g;
            b.transition = Selectable.Transition.ColorTint;
            ColorBlock cb = b.colors;
            cb.highlightedColor = new Color(1.06f, 1.06f, 1.06f, 1f);
            cb.pressedColor = new Color(0.86f, 0.86f, 0.86f, 1f);
            cb.disabledColor = Color.white; // disabled looks come from their own pieces
            b.colors = cb;
            b.navigation = new Navigation { mode = Navigation.Mode.None };
            b.onClick.AddListener(() =>
            {
                if (UnityEngine.EventSystems.EventSystem.current != null) UnityEngine.EventSystems.EventSystem.current.SetSelectedGameObject(null);
                if (duringTurn || !StarJournal.Flipping) onClick(); // page content waits for the sheet to land
            });
            return b;
        }

        /// <summary>A painted button (9-slice piece) with a caption; `disabledPiece` replaces the art when it cannot be pressed.</summary>
        public sealed class ArtButton
        {
            public readonly Image Back;
            public readonly Text Label;
            public readonly Button Button;
            readonly string normal, disabled;

            public ArtButton(Transform parent, string name, float x, float y, float w, float h, string piece, string disabledPiece, string text, int size, Action onClick, float sliceScale = 0f)
            {
                normal = piece; disabled = disabledPiece;
                Back = Img(parent, name, x, y, w, h, piece, true, sliceScale);
                Label = OnButton(Back.transform, text, size);
                Button = Clickable(Back, onClick);
            }

            public void Set(bool shown, string text = null, bool off = false)
            {
                Back.gameObject.SetActive(shown);
                if (!shown) return;
                if (text != null) Label.text = text;
                Button.interactable = !off;
                Sprite s = StarJournalArt.Get(off && disabled != null ? disabled : normal);
                if (s != null) Back.sprite = s;
                Label.color = off ? new Color(0.92f, 0.92f, 0.95f) : ButtonText;
            }
        }
    }
}
