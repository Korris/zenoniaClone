using UnityEngine;
using UnityEngine.UI;
using U = ZenoniaProto.StarJournalUi;

namespace ZenoniaProto
{
    /// <summary>
    /// Layers of the book (spec 1.1 / 3.2), bottom to top: shadow, cover + page stack, the spreads (each page = its paper + content),
    /// page-turn shadows, spine, compass (+ needle), bookmark, the six tabs, close; then `topHost` for drag ghosts and popups.
    /// Rects are the spec's 1280 x 720 numbers (StarJournalLayout); the art pieces come from StarJournalArt.
    /// </summary>
    public sealed partial class StarJournal
    {
        RectTransform compassNeedle;

        void Build(Transform canvas)
        {
            overlay = UiKit.Fill(canvas, "StarJournalOverlay");
            Canvas own = overlay.gameObject.AddComponent<Canvas>(); // above every HUD canvas (the status portrait drew over the cover)
            own.overrideSorting = true;
            own.sortingOrder = 500;
            overlay.gameObject.AddComponent<GraphicRaycaster>();
            Image blocker = overlay.gameObject.AddComponent<Image>();
            blocker.color = new Color(0f, 0f, 0f, 0f); // invisible: the map stays in view (mockup); swallows taps meant for the game
            frame = UiWinKit.Anchored(overlay, "Frame", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), 0f, 0f, FrameW, FrameH);

            bool astral = AstralJournalArt.Active; // a kit book (explorer / compass) or the old Asteria art (--journal-style old)
            if (AstralJournalArt.Explorer) BuildExplorerShell(); // Explorer's Flipbook: StarJournal.Explorer.cs (sets pagesHost, fxHost, tabs, topHost, cover)
            else if (AstralJournalArt.MusicBox) BuildMusicBoxShell(); // Celestial Music Box: StarJournal.MusicBox.cs (sets pagesHost, topHost, music; no tabs object)
            else
            {
                if (astral) BuildAstralBack();
                else
                {
                    Piece("BookShadow", StarJournalLayout.Shadow, "book-shadow").color = new Color(1f, 1f, 1f, 0.4f);
                    Piece("Cover", StarJournalLayout.Cover, "book-cover");
                }
                pagesHost = UiKit.Rect(frame, "Pages", 0f, 0f, FrameW, FrameH);
                pagesGroup = pagesHost.gameObject.AddComponent<CanvasGroup>();
                fxHost = UiKit.Rect(frame, "TurnFx", 0f, 0f, FrameW, FrameH);
                if (astral) BuildAstralFront();
                else
                {
                    Piece("Spine", StarJournalLayout.Spine, "book-spine");
                    Piece("Compass", StarJournalLayout.Compass, "book-compass");
                    Image needle = Piece("CompassNeedle", StarJournalLayout.Needle, "book-compass-needle");
                    compassNeedle = needle.rectTransform;
                    compassNeedle.pivot = new Vector2(0.5f, 0.5f);
                    compassNeedle.anchoredPosition += new Vector2(StarJournalLayout.Needle.width * 0.5f, -StarJournalLayout.Needle.height * 0.5f);
                    Piece("Bookmark", StarJournalLayout.Bookmark, "book-bookmark");
                }
                tabs = new StarJournalTabs(frame, OnTab);
                Rect c = StarJournalLayout.Close;
                U.Clickable(U.Img(frame, "Close", c.x, c.y, c.width, c.height, astral ? AstralJournalArt.CloseButton : "book-close", true), () => Close(), true); // live during a turn (spec 4.8)
                topHost = UiKit.Rect(frame, "Top", 0f, 0f, FrameW, FrameH);
            }

            heroView = gameObject.AddComponent<HeroPortraitView>();
            if (AstralJournalArt.Explorer)
            {
                var sheetFlip = new StarJournalSheetFlip(this, pagesHost);
                flip = sheetFlip;
                pageDrag.Bind(sheetFlip, frame);
            }
            else if (AstralJournalArt.MusicBox) flip = new StarJournalMusicTurn(this, music);
            else flip = new StarJournalFlip(this, fxHost);
            overlay.gameObject.SetActive(false);
        }

        /// <summary>A book layer stretched to its rect (the master is squeezed 2.3 % horizontally, so no aspect lock).</summary>
        Image Piece(string name, Rect r, string piece)
        {
            Image img = U.Img(frame, name, r.x, r.y, r.width, r.height, piece);
            img.preserveAspect = false;
            return img;
        }

        void OnTab(JournalTab t) { TurnTo(t); }

        /// <summary>Compass needle wobble at the landing of a turn (degrees).</summary>
        internal void SetNeedle(float degrees) { if (compassNeedle != null) compassNeedle.localRotation = Quaternion.Euler(0f, 0f, degrees); }

        internal RectTransform PagesHost { get { return pagesHost; } }
        internal StarJournalTabs Tabs { get { return tabs; } }
    }

    /// <summary>
    /// Rects in 1280 x 720 design units (top-left origin, y down). The book art (ChatGPT Sheet 01, cut by Tools/build-star-journal-art.py
    /// master) is placed so its cover matches the approved mockups: master px * (0.7479, 0.7655) - (18.8, 0), i.e. the mockup scale
    /// (1280 / 1672) with the master squeezed 2.3 % horizontally to the mockup's cover width. Page content is measured on the mockups
    /// (mockup px * 0.7655). Tabs / close follow spec 3.3.
    /// </summary>
    public static class StarJournalLayout
    {
        public const float Mock = 1280f / 1672f; // mockup px -> design units
        public static readonly Rect Shadow = new Rect(-10f, 12f, 1250f, 720f);
        public static readonly Rect Cover = new Rect(-18.8f, 0f, 1249.8f, 720.4f);
        // The kit's pages are two equal sheets (same top and height); the old art had a taller left page. Page contents keep the old x / y numbers.
        public static readonly Rect PaperLeft = AstralJournalArt.Active ? new Rect(143.5f, 60f, 462.2f, 572f) : new Rect(143.5f, 58.9f, 462.2f, 571.9f);
        public static readonly Rect PaperRight = AstralJournalArt.Active ? new Rect(605.0f, 60f, 448.7f, 572f) : new Rect(605.0f, 75.8f, 448.7f, 541.2f);
        public static readonly Rect Spine = new Rect(588.5f, 106.4f, 33.7f, 519.0f);
        public static readonly Rect Compass = new Rect(540.6f, 0.8f, 132.4f, 113.3f);
        public static readonly Rect Needle = new Rect(578f, 27f, 56f, 56f);
        public static readonly Rect Bookmark = new Rect(570.5f, 632.4f, 69.6f, 86.5f);
        public static readonly Rect Close = AstralJournalArt.Explorer ? new Rect(824f, 16f, 48f, 48f) : AstralJournalArt.Active ? new Rect(1062f, 20f, 56f, 56f) : M(1352f, 40f, 78f, 78f);

        // ---- Explorer's Flipbook (top-bound notebook, one sheet; StarJournal.Explorer.cs). Page contents keep the Paper* rect coordinates above:
        // the pages host is scaled by HostScale and placed so those coordinates land on the sheet (HostX / HostY = where the content origin goes). ----
        // PORTRAIT notebook (ChatGPT 23/12: width : height 0.7 : 1, ~640 units = 960 px tall at 1080p; the closed cover e01-00 has this same rect, no stretch).
        // One sub-page (the Left or the Right page root of a chapter) shows at a time: the Right roots are shifted by RightHome so both land on the same spot.
        public static readonly Rect Board = new Rect(416f, 40f, 448f, 640f), Sheet = new Rect(438f, 80f, 404f, 568f), Stack = new Rect(414f, 620f, 452f, 62f);
        public static readonly Rect Hinge = new Rect(470f, 30f, 340f, 36f), Clip = new Rect(565f, 4f, 150f, 62f), BookmarkFlip = new Rect(618f, 628f, 44f, 72f);
        public static readonly Rect SubBar = new Rect(486f, 84f, 308f, 32f); // two sub-page chips right under the clip, on the sheet
        public const float HostScale = 0.88f, HostX = 310.4f, HostY = 71.2f;
        public static readonly Vector2 RightHome = new Vector2(-454.75f, 0f); // right page (x 605..1053.7) lands on the left page (143.5..605.7), centred
        // Chapter tabs: a vertical column on the right edge, tucked 24 units under the board edge so only the outer part with the icon shows; the open one slides out.
        public const float PTabX = 840f, PTabY0 = 120f, PTabStep = 66f, PTabW = 100f, PTabH = 52f, PTabOut = 10f;
        public const float SpineX = 604.9f;
        public static readonly float TabX = AstralJournalArt.Active ? 1068f : 1395f * Mock, TabY = AstralJournalArt.Active ? 100f : 140f * Mock,
            TabStep = AstralJournalArt.Active ? 74f : 101f * Mock, TabW = AstralJournalArt.Active ? 176f : 232f * Mock, TabH = AstralJournalArt.Active ? 66f : 97f * Mock, TabOut = 12f; // R1 G02: tabs 6 % taller, 3 units closer; kit: 7 tabs in 100..610
        public static readonly Vector2 PageNumberLeft = new Vector2(193f * Mock, 776f * Mock), PageNumberRight = new Vector2(1330f * Mock, 778f * Mock);

        /// <summary>A rect measured on the mockups in mockup px.</summary>
        public static Rect M(float x, float y, float w, float h) { return new Rect(x * Mock, y * Mock, w * Mock, h * Mock); }
    }
}
