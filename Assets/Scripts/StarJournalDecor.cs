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

            public void SetText(string text) { Title.text = text; Place(); }

            /// <summary>Laurels hug the title's real width (mockup: ~10 units from the first and last letter).</summary>
            void Place()
            {
                float half = Mathf.Max(40f, Title.preferredWidth * 0.5f);
                float lw = LaurelL.sizeDelta.x;
                LaurelL.anchoredPosition = new Vector2(cx - half - 2f - lw, -(y + h * 0.12f));
                LaurelR.anchoredPosition = new Vector2(cx + half + 2f, -(y + h * 0.12f));
                Star.anchoredPosition = new Vector2(cx + half - 4f, -(y - 6f));
            }
        }

        public static HeadingBox Heading(RectTransform page, string text, float x, float y, float w, float h, int size)
        {
            Text t = U.Heading(page, "Heading", x, y, w, h, text, size);
            RectTransform l = U.Img(page, "LaurelL", 0f, 0f, 46f, 55f, "laurel-left").rectTransform;
            RectTransform r = U.Img(page, "LaurelR", 0f, 0f, 46f, 55f, "laurel-right").rectTransform;
            RectTransform star = U.Img(page, "HeadingStar", 0f, 0f, 18f, 18f, "heading-star").rectTransform;
            U.Img(page, "Flourish", x + w * 0.5f - 95f, y + h - 4f, 190f, 20f, "heading-underline").color = new Color(1f, 1f, 1f, 0.85f); // 470 x 49 art, aspect kept, 15 % softer (R1)
            return new HeadingBox(t, l, r, star, x + w * 0.5f, y, h);
        }
    }
}
