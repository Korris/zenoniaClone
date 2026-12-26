using UnityEngine;
using UnityEngine.UI;
using U = ZenoniaProto.StarJournalUi;

namespace ZenoniaProto
{
    /// <summary>
    /// Shell of the Explorer's Flipbook (23/12/2026, mockups docs/reference/ui/hud-redesign-261223/journal-flipup-bag-mockup-chatgpt.png and journal-asteria-cover-topbound-chatgpt.png):
    /// a top-bound clipboard notebook like the Select Character screen. Layers of `book` (the open notebook), bottom to top: leather back board, page-stack edge, ONE cream sheet,
    /// the pages host (the old two-column content, scaled to sit on the sheet), tab row, brass hinge bar, teal clip, bookmark, close X. Above `book`: the closed notebook `cover`
    /// (open / close animation, StarJournal.Anim.cs), then `topHost`. Pieces are the kit e01-KK (AstralJournalArt), nothing is drawn in code.
    /// </summary>
    public sealed partial class StarJournal
    {
        RectTransform book;
        CanvasGroup bookGroup;
        Image cover;
        // The closed notebook (353 x 497, ratio 0.71) has EXACTLY the open notebook's rect: it never stretches when the cover flips (23/12 Sổ lỗi).
        static float ClosedW { get { return StarJournalLayout.Board.width; } }
        static float ClosedH { get { return StarJournalLayout.Board.height; } }
        static float ClosedTop { get { return StarJournalLayout.Board.y; } }

        RectTransform subBar;
        StarJournalPageDrag pageDrag;
        readonly Image[] subChips = new Image[2];
        readonly Text[] subLabels = new Text[2];

        void BuildExplorerShell()
        {
            book = UiKit.Rect(frame, "Book", 0f, 0f, FrameW, FrameH);
            bookGroup = book.gameObject.AddComponent<CanvasGroup>();
            tabs = new StarJournalTabs(book, OnTab); // first: the tab plates tuck under the board's right edge
            SlicedPiece(book, "Board", StarJournalLayout.Board, "e01-06", 0.2f, 56f);
            Image stack = U.Img(book, "PageStack", StarJournalLayout.Stack.x, StarJournalLayout.Stack.y, StarJournalLayout.Stack.width, StarJournalLayout.Stack.height, "e01-07");
            stack.preserveAspect = false;
            SlicedPiece(book, "Sheet", StarJournalLayout.Sheet, AstralJournalArt.Paper, 0.2f, 48f);
            // invisible grab layer over the sheet + page-stack edge, behind the page roots: empty paper turns the page by dragging (StarJournalPageDrag)
            Image grab = U.Img(book, "PageDrag", StarJournalLayout.Stack.x, StarJournalLayout.Sheet.y, StarJournalLayout.Stack.width, StarJournalLayout.Stack.yMax - StarJournalLayout.Sheet.y, null, true);
            pageDrag = grab.gameObject.AddComponent<StarJournalPageDrag>();

            pagesHost = UiKit.Rect(book, "Pages", 0f, 0f, FrameW, FrameH); // pivot top-left: the content origin lands at (HostX, HostY) on the sheet
            pagesHost.localScale = Vector3.one * StarJournalLayout.HostScale;
            pagesHost.anchoredPosition = new Vector2(StarJournalLayout.HostX, -StarJournalLayout.HostY);
            pagesGroup = pagesHost.gameObject.AddComponent<CanvasGroup>();
            fxHost = UiKit.Rect(book, "TurnFx", 0f, 0f, FrameW, FrameH);
            BuildSubBar();

            Rect h = StarJournalLayout.Hinge, c = StarJournalLayout.Clip, m = StarJournalLayout.BookmarkFlip, x = StarJournalLayout.Close;
            U.Img(book, "Hinge", h.x, h.y, h.width, h.height, "e01-03").preserveAspect = false;
            U.Img(book, "Clip", c.x, c.y, c.width, c.height, "e01-02");
            U.Img(book, "Bookmark", m.x, m.y, m.width, m.height, "e01-09");
            U.Clickable(U.Img(book, "Close", x.x, x.y, x.width, x.height, AstralJournalArt.CloseButton, true), () => Close(), true);

            // the closed notebook: top-centre pivot = the hinge under the clip; it drops in, then flips up around that edge
            cover = U.Img(frame, "ClosedCover", 0f, 0f, ClosedW, ClosedH, "e01-00");
            cover.preserveAspect = false;
            RectTransform cr = cover.rectTransform;
            cr.pivot = new Vector2(0.5f, 1f);
            cr.anchoredPosition = new Vector2(FrameW * 0.5f, -ClosedTop);
            cover.gameObject.SetActive(false);

            topHost = UiKit.Rect(frame, "Top", 0f, 0f, FrameW, FrameH);
        }

        /// <summary>The two sub-page chips under the clip (Equipment | Bag, Hero | Stats ...): the chosen one teal. They sit on the sheet, outside the pages, so they never turn with them.</summary>
        void BuildSubBar()
        {
            Rect r = StarJournalLayout.SubBar;
            subBar = UiKit.Rect(book, "SubBar", r.x, r.y, r.width, r.height);
            float w = (r.width - 8f) * 0.5f;
            for (int i = 0; i < 2; i++)
            {
                int index = i;
                subChips[i] = U.Img(subBar, "Sub" + i, i * (w + 8f), 0f, w, r.height, "chip", true);
                subLabels[i] = U.Txt(subChips[i].transform, "Label", 0f, 0f, w, r.height, "", 17, U.Text, TextAnchor.MiddleCenter, RoSoftTheme.ExtraBold);
                U.Fit(subLabels[i], 11, 17);
                U.Clickable(subChips[i], () => TurnSub(Spread(flip.Target), index));
            }
            subBar.gameObject.SetActive(false);
        }

        /// <summary>Shows the chips of chapter `s`: its sub-page names, the open one selected.</summary>
        internal void ShowSubBar(StarJournalSpread s)
        {
            if (subBar == null || s == null) return;
            string[] names = s.SubNames;
            subBar.gameObject.SetActive(names != null && names.Length > 1);
            if (names == null) return;
            for (int i = 0; i < 2 && i < names.Length; i++)
            {
                bool on = s.Sub == i;
                StarJournalArt.Set(subChips[i], on ? "chip-selected" : "chip");
                subLabels[i].text = names[i];
                subLabels[i].color = on ? U.ButtonText : U.Text;
                Outline o = subLabels[i].GetComponent<Outline>() ?? subLabels[i].gameObject.AddComponent<Outline>();
                o.effectColor = U.ButtonRim; o.enabled = on;
            }
        }

        /// <summary>Opens sub-page `sub` of chapter `s` with a short paper flip (a page asks for it: the Skills tree opens the details when a skill is tapped).</summary>
        internal void TurnSub(StarJournalSpread s, int sub)
        {
            if (s == null || !AstralJournalArt.Explorer || s.Sub == sub || sub < 0 || sub > 1) return;
            if (!s.Visible || flip.Running || flip.Target != TabOf(s)) { if (!flip.Running) s.Sub = sub; return; }
            SnapOpen();
            flip.BeginSub(sub);
        }

        JournalTab TabOf(StarJournalSpread s) { for (int i = 0; i < spreads.Length; i++) if (spreads[i] == s) return (JournalTab)i; return tab; }

        /// <summary>A sub-page change without animation (capture hooks, a page that must be on one sub-page before it is shown).</summary>
        internal void SetSubNow(StarJournalSpread s, int sub)
        {
            if (s == null) return;
            s.Sub = sub;
            if (s.Visible) { s.SetVisible(true, true); s.Refresh(); }
            if (spreads[(int)flip.Target] == s) ShowSubBar(s);
        }

        /// <summary>A 9-slice piece of the kit stretched over `r`; its corners keep `cornerUnits` on screen whatever the box size.</summary>
        internal static Image SlicedPiece(Transform parent, string name, Rect r, string id, float frac, float cornerUnits)
        {
            Image img = U.Img(parent, name, r.x, r.y, r.width, r.height, null);
            Sprite s = AstralCompassArt.Sliced(AstralJournalArt.Box(id), frac); // music box: its Cozy Stationery redraw
            img.sprite = s;
            img.type = Image.Type.Sliced;
            img.enabled = s != null;
            if (s != null) img.pixelsPerUnitMultiplier = Mathf.Max(0.01f, s.border.x / Mathf.Max(1f, cornerUnits)); // border px / multiplier = border units
            return img;
        }

        /// <summary>UI sound of the journal (Audio/sfx/ui/journal/, server-api/scripts/generate-sound-effects.mjs): silent when the clip is not generated yet.</summary>
        internal static void PlaySfx(string name, float volume) { GameSfx.Play("ui/journal/" + name + "-a", volume, 0.03f); }
    }
}
