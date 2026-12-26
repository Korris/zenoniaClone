using UnityEngine;

namespace ZenoniaProto
{
    /// <summary>
    /// Numbers of the Celestial Music Box shell (ChatGPT "Celestial Music Box V2", 23/12/2026; mockup docs/reference/ui/hud-redesign-261223/musicbox-v2-mockup-chatgpt.png,
    /// pieces e04-00..20, index docs/reference/ui/hud-redesign-261223/musicbox/_index-e04.jpg) in the 1280 x 720 design frame (top-left origin, y down).
    /// The body piece (wooden case + brass frame, 855 x 530 px) has a hollow window: the two page trays sit inside it. The chapter pages keep their old two-page coordinates
    /// (StarJournalLayout.PaperLeft / PaperRight): the pages host is scaled by `Scale` so the 910 x 572 spread fits the hollow, and each page root is shifted sideways by
    /// `PageShift` so it sits centred on its own tray (the hollow is much wider than the spread). Sprite proportions are read from the art at run time.
    /// </summary>
    public static class StarJournalMusicLayout
    {
        /// <summary>23/12/2026 user: the box must not fill the screen (mockup musicbox/cozy-stationery-bag-v3.png leaves the beach around it). StarJournal.MusicBox
        /// draws the whole box (shell + pages) at this scale round the frame centre; every number here stays the full-size one.</summary>
        public const float ShellScale = 0.87f;
        public const float FrameCx = 640f, BodyW = 1060f, K = 1f;
        // The hollow of e04-00 as fractions of the body sprite. V4.1 shell (sheet-06, 798 x 529): flood fill of the transparent window x 114..703, y 129..413.
        // (The old 0.159 / 0.850 of sheet-03 left a strip of beach between the trays and the new frame.) Used for the paper trays only.
        const float HollowX0 = 0.143f, HollowX1 = 0.882f, HollowY0 = 0.244f, HollowY1 = 0.783f;
        /// <summary>The hollow every chapter page was laid out for (sheet-03 body: 1060 wide at x 110, y 34; fractions 0.159..0.850 x 0.247..0.793). The page code works in
        /// screen px of THAT window (StarJournalSpread.MusicBox: TrayLeftCx, headings at y 201...), so the content mapping keeps it whatever the body art.</summary>
        static readonly Rect ContentHollow = new Rect(278.54f, 201.41f, 732.46f, 370.07f);
        // The chapter content the pages are laid out in (both pages of a spread) and the midpoint of the two page centres.
        const float ContentW = 910.2f, ContentH = 572f, ContentCx = 601.97f, ContentCy = 346f, PageHalfSep = 227.375f;

        static float Aspect(string id, float fallback) // height / width of a piece
        {
            Sprite s = AstralCompassArt.Get(id);
            return s != null && s.rect.width > 1f ? s.rect.height / s.rect.width : fallback;
        }

        public static readonly float BodyH = BodyW * Aspect("e04-00", 530f / 855f);
        // The body is placed so its window is centred on the content hollow (the art is not symmetric: the gears stick out on the left).
        public static readonly float BodyX = ContentHollow.center.x - (HollowX0 + HollowX1) * 0.5f * BodyW;
        public static readonly float BodyY = ContentHollow.center.y - (HollowY0 + HollowY1) * 0.5f * BodyH;
        public static readonly Rect Body = new Rect(BodyX, BodyY, BodyW, BodyH);
        /// <summary>The real window of the body art (the trays fill it).</summary>
        /// <summary>Centre x of the body (the lid, cylinder, gears, keys and close button follow it).</summary>
        public static readonly float BodyCx = ContentHollow.center.x; // = the window centre (the body sprite's own centre is off it: gears stick out on the left)
        public static readonly Rect Hollow = new Rect(Body.x + HollowX0 * BodyW, Body.y + HollowY0 * BodyH, (HollowX1 - HollowX0) * BodyW, (HollowY1 - HollowY0) * BodyH);
        /// <summary>Uniform scale of the chapter content so a whole spread fits the hollow it was laid out for.</summary>
        public static readonly float Scale = Mathf.Min(ContentHollow.width / ContentW, ContentHollow.height / ContentH);
        /// <summary>Content units each page root moves away from the middle (left page left, right page right).</summary>
        public static readonly float PageShift = Mathf.Max(0f, ContentHollow.width / (4f * Scale) - PageHalfSep);
        /// <summary>Where the content origin (0, 0) of the Inner host lands on the frame.</summary>
        public static readonly Vector2 InnerOrigin = new Vector2(ContentHollow.center.x - Scale * ContentCx, ContentHollow.center.y - Scale * ContentCy);

        /// <summary>The two paper trays in CONTENT units (they bleed 8 screen units under the body's frame; they overlap by 1 in the middle).</summary>
        public static Rect TrayLeft { get { return Tray(true); } }
        public static Rect TrayRight { get { return Tray(false); } }
        public const float TrayCornerUnits = 22f; // content units

        static Rect Tray(bool left)
        {
            // the art window in content units (the trays fill it, bleeding under the frame), split in the middle of the CONTENT (where the two pages meet)
            float bleed = 8f / Scale;
            float x0 = (Hollow.x - InnerOrigin.x) / Scale - bleed, x1 = (Hollow.xMax - InnerOrigin.x) / Scale + bleed;
            float y0 = (Hollow.y - InnerOrigin.y) / Scale - bleed, y1 = (Hollow.yMax - InnerOrigin.y) / Scale + bleed;
            return left ? new Rect(x0, y0, ContentCx - x0 + 1f, y1 - y0) : new Rect(ContentCx - 1f, y0, x1 - ContentCx + 1f, y1 - y0);
        }

        // ---- the top: lid over the body's wood strip, cylinder on the lid's wood band, a gear at each end of the cylinder ----
        public static readonly float LidW = BodyW * 0.56f, LidH = LidW * Aspect("e04-01", 165f / 670f);
        public static readonly Rect Lid = new Rect(BodyCx - LidW * 0.5f, BodyY - 14f * K, LidW, LidH);
        public static readonly float CylW = BodyW * 0.40f, CylH = CylW * Aspect("e04-02", 100f / 590f);
        public static readonly Vector2 CylCenter = new Vector2(BodyCx, Lid.y + LidH * 0.70f);
        public static readonly float GearSize = BodyW * 0.095f, GearDx = CylW * 0.5f + 38f * K;

        // ---- white flower clusters on the two top corners of the frame (e06-05 / e06-06), as in the mockup: outside the gears, over the frame's top corners ----
        public static readonly float FlowerSize = BodyW * 0.13f;
        public static readonly Rect FlowerLeft = new Rect(Body.x + BodyW * 0.155f - FlowerSize * 0.5f, Body.y + BodyH * 0.13f - FlowerSize * 0.5f, FlowerSize, FlowerSize);
        public static readonly Rect FlowerRight = new Rect(Body.xMax - BodyW * 0.155f - FlowerSize * 0.5f, FlowerLeft.y, FlowerSize, FlowerSize);

        // ---- the bottom: key bed over the body's base, seven keys on it ----
        public static readonly float KeyW = 104f * K, KeyPitch = 108f * K, KeyBedH = 98f * K, KeySink = 7f * K;
        public static readonly float KeyH = KeyW * Aspect("e04-06", 135f / 160f);
        public static readonly Rect KeyBed = new Rect(BodyCx - BodyW * 0.445f, Body.yMax - KeyBedH - 2f, BodyW * 0.89f, KeyBedH);
        public static float KeyX(int i) { return BodyCx - (6f * KeyPitch + KeyW) * 0.5f + i * KeyPitch; }
        public static readonly float KeyY = KeyBed.y + 6f * K;

        public static readonly Rect Close = new Rect(BodyCx + (1036f - FrameCx) * K, BodyY + 42f * K, 54f * K, 54f * K);
    }
}
