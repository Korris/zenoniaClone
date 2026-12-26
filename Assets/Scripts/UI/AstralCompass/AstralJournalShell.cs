using UnityEngine;
using UnityEngine.UI;
using U = ZenoniaProto.StarJournalUi;

namespace ZenoniaProto
{
    /// <summary>
    /// The book shell of the Astral Compass Edition (mockups docs/reference/ui/hud-redesign-261223/journal/journal-ch01..07-chatgpt.png): two navy covers with gold corners, a cream
    /// page on each (static; the turning sheet bends its own copy, StarJournalFlip), binding rings on the spine, the compass medallion on top, the bookmark below. All pieces are
    /// kit sprites named in AstralJournalArt. The pages keep the old page rects (StarJournalLayout) so every spread's content coordinates stay valid.
    /// </summary>
    public sealed partial class StarJournal
    {
        const float CoverTop = 30f, CoverH = 664f, CoverW = 530f, SpineXr = 605f;
        static readonly float[] RingY = { 150f, 330f, 510f };
        const float RingW = 36f, RingH = 110f;

        /// <summary>Layers under the pages: both covers (9-slice, corners keep their size) and the flat pages.</summary>
        void BuildAstralBack()
        {
            Cover("CoverLeft", SpineXr + 21f - CoverW, AstralJournalArt.CoverLeft);
            Cover("CoverRight", SpineXr - 21f, AstralJournalArt.CoverRight);
            Rect l = StarJournalLayout.PaperLeft, r = StarJournalLayout.PaperRight;
            Piece("PaperLeft", l, AstralJournalArt.Paper);
            Piece("PaperRight", r, AstralJournalArt.Paper);
        }

        void Cover(string name, float x, string id)
        {
            Image img = U.Img(frame, name, x, CoverTop, CoverW, CoverH, null);
            img.sprite = AstralCompassArt.Sliced(id, 0.27f);
            img.type = Image.Type.Sliced;
            img.pixelsPerUnitMultiplier = 1f / 0.5f; // a border pixel = 0.5 unit: the corner ornaments stay about 60 units wide
            img.enabled = img.sprite != null;
        }

        /// <summary>Layers over the pages: spine rings, compass medallion (it wobbles when a sheet lands, SetNeedle) and the bookmark.</summary>
        void BuildAstralFront()
        {
            foreach (float y in RingY) Piece("SpineRing", new Rect(SpineXr - RingW * 0.5f, y, RingW, RingH), AstralJournalArt.SpineRing).preserveAspect = true;
            Image compass = Piece("Compass", new Rect(SpineXr - 64f, 0f, 128f, 124f), AstralJournalArt.Compass);
            compass.preserveAspect = true;
            compassNeedle = compass.rectTransform;
            compassNeedle.pivot = new Vector2(0.5f, 0.5f);
            compassNeedle.anchoredPosition += new Vector2(64f, -62f);
            Piece("Bookmark", new Rect(SpineXr - 23f, 628f, 46f, 88f), AstralJournalArt.Bookmark).preserveAspect = true;
        }
    }
}
