using UnityEngine;
using UnityEngine.UI;
using U = ZenoniaProto.StarJournalUi;

namespace ZenoniaProto
{
    /// <summary>
    /// Shared ornaments of the journal pages, all painted pieces: the page heading (swash serif title between two gold laurel sprigs,
    /// a small four-point star above its right end, a gold flourish under it) as on every mockup page.
    /// </summary>
    public static class StarJournalDecor
    {
        public sealed class HeadingBox
        {
            public Text Title;
            public RectTransform LaurelL, LaurelR, Star;
            float cx, y, h;

            internal HeadingBox(Text title, RectTransform l, RectTransform r, RectTransform star, float centreX, float top, float height)
            {
                Title = title; LaurelL = l; LaurelR = r; Star = star; cx = centreX; y = top; h = height;
                Place();
            }

            /// <summary>Kit heading: the title shrinks (one line) until it is no wider than FitWidth.</summary>
            public float FitWidth;
            public int MaxSize;

            public void SetText(string text) { Title.text = text; Place(); }

            void FitOneLine()
            {
                Title.fontSize = MaxSize;
                while (Title.fontSize > 13 && Title.preferredWidth > FitWidth) Title.fontSize--;
            }

            /// <summary>Laurels hug the title's real width (mockup: ~10 units from the first and last letter).</summary>
            void Place()
            {
                if (LaurelL == null) { if (FitWidth > 0f) FitOneLine(); return; } // kit heading: the ribbon carries the laurels
                float half = Mathf.Max(40f, Title.preferredWidth * 0.5f);
                float lw = LaurelL.sizeDelta.x;
                LaurelL.anchoredPosition = new Vector2(cx - half - 2f - lw, -(y + h * 0.12f));
                LaurelR.anchoredPosition = new Vector2(cx + half + 2f, -(y + h * 0.12f));
                Star.anchoredPosition = new Vector2(cx + half - 4f, -(y - 6f));
            }
        }

        const float RibbonH = 76f, RibbonAspect = 3.9f, RibbonInner = 0.62f; // s01-03: ~700 x 180 art, the title sits on its middle band

        /// <summary>Kit chapter title: the navy ribbon (s01-03) centred on the heading box, the title in cream on it (shrinks to fit the band).</summary>
        static HeadingBox RibbonHeading(RectTransform page, string text, float x, float y, float w, float h, int size)
        {
            float cx = x + w * 0.5f, cy = y + h * 0.5f, rw = RibbonH * RibbonAspect;
            U.Img(page, "Ribbon", cx - rw * 0.5f, cy - RibbonH * 0.5f, rw, RibbonH, AstralJournalArt.HeadingRibbon);
            float tw = rw * RibbonInner, th = RibbonH * 0.52f;
            Text t = U.Txt(page, "Heading", cx - tw * 0.5f, cy - RibbonH * 0.5f + RibbonH * 0.12f, tw, th, text, Mathf.Min(size, 30), U.ButtonText, TextAnchor.MiddleCenter, U.HeadingFont, FontStyle.BoldAndItalic);
            var box = new HeadingBox(t, null, null, null, cx, y, h) { FitWidth = tw, MaxSize = Mathf.Min(size, 30) };
            box.SetText(text);
            return box;
        }

        public static HeadingBox Heading(RectTransform page, string text, float x, float y, float w, float h, int size)
        {
            if (AstralJournalArt.Active) return RibbonHeading(page, text, x, y, w, h, size);
            Text t = U.Heading(page, "Heading", x, y, w, h, text, size);
            RectTransform l = U.Img(page, "LaurelL", 0f, 0f, 46f, 55f, "laurel-left").rectTransform;
            RectTransform r = U.Img(page, "LaurelR", 0f, 0f, 46f, 55f, "laurel-right").rectTransform;
            RectTransform star = U.Img(page, "HeadingStar", 0f, 0f, 18f, 18f, "heading-star").rectTransform;
            U.Img(page, "Flourish", x + w * 0.5f - 95f, y + h - 4f, 190f, 20f, "heading-underline").color = new Color(1f, 1f, 1f, 0.85f); // 470 x 49 art, aspect kept, 15 % softer (R1)
            return new HeadingBox(t, l, r, star, x + w * 0.5f, y, h);
        }
    }
}
