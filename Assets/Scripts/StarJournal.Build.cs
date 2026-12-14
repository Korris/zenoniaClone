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

            Piece("BookShadow", StarJournalLayout.Shadow, "book-shadow").color = new Color(1f, 1f, 1f, 0.4f);
            Piece("Cover", StarJournalLayout.Cover, "book-cover");
            pagesHost = UiKit.Rect(frame, "Pages", 0f, 0f, FrameW, FrameH);
            pagesGroup = pagesHost.gameObject.AddComponent<CanvasGroup>();
            fxHost = UiKit.Rect(frame, "TurnFx", 0f, 0f, FrameW, FrameH);
            Piece("Spine", StarJournalLayout.Spine, "book-spine");
            Piece("Compass", StarJournalLayout.Compass, "book-compass");
            Image needle = Piece("CompassNeedle", StarJournalLayout.Needle, "book-compass-needle");
            compassNeedle = needle.rectTransform;
            compassNeedle.pivot = new Vector2(0.5f, 0.5f);
            compassNeedle.anchoredPosition += new Vector2(StarJournalLayout.Needle.width * 0.5f, -StarJournalLayout.Needle.height * 0.5f);
            Piece("Bookmark", StarJournalLayout.Bookmark, "book-bookmark");
            tabs = new StarJournalTabs(frame, OnTab);
            Rect c = StarJournalLayout.Close;
            U.Clickable(U.Img(frame, "Close", c.x, c.y, c.width, c.height, "book-close", true), Close, true); // live during a turn (spec 4.8)
            topHost = UiKit.Rect(frame, "Top", 0f, 0f, FrameW, FrameH);

            heroView = gameObject.AddComponent<HeroPortraitView>();
            flip = new StarJournalFlip(this, fxHost);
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
        public static readonly Rect PaperLeft = new Rect(143.5f, 58.9f, 462.2f, 571.9f);
        public static readonly Rect PaperRight = new Rect(605.0f, 75.8f, 448.7f, 541.2f);
        public static readonly Rect Spine = new Rect(588.5f, 106.4f, 33.7f, 519.0f);
        public static readonly Rect Compass = new Rect(540.6f, 0.8f, 132.4f, 113.3f);
        public static readonly Rect Needle = new Rect(578f, 27f, 56f, 56f);
        public static readonly Rect Bookmark = new Rect(570.5f, 632.4f, 69.6f, 86.5f);
        public static readonly Rect Close = M(1352f, 40f, 78f, 78f);
        public const float SpineX = 604.9f;
        public static readonly float TabX = 1395f * Mock, TabY = 140f * Mock, TabStep = 101f * Mock, TabW = 232f * Mock, TabH = 97f * Mock, TabOut = 12f; // R1 G02: tabs 6 % taller, 3 units closer
        public static readonly Vector2 PageNumberLeft = new Vector2(193f * Mock, 776f * Mock), PageNumberRight = new Vector2(1330f * Mock, 778f * Mock);

        /// <summary>A rect measured on the mockups in mockup px.</summary>
        public static Rect M(float x, float y, float w, float h) { return new Rect(x * Mock, y * Mock, w * Mock, h * Mock); }
    }
}
