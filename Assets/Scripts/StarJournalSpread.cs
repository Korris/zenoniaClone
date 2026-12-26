using UnityEngine;
using UnityEngine.UI;
using U = ZenoniaProto.StarJournalUi;

namespace ZenoniaProto
{
    /// <summary>
    /// One chapter of the Star Journal: a left and a right page. Each page root covers the whole 1280 x 720 frame (so the spec's absolute
    /// coordinates work as they are) and starts with its own paper piece, so the paper bends with the content when the sheet turns.
    /// Subclasses build their content in Build(Left, Right) and redraw in Refresh(); Tick runs every frame while the spread is shown and idle.
    /// </summary>
    public abstract partial class StarJournalSpread
    {
        public RectTransform Left, Right;
        /// <summary>The paper of each page, shown only while that page is the turning sheet.</summary>
        public Image LeftPaper, RightPaper;
        public bool Visible { get; private set; }
        Text leftNumber, rightNumber;

        // ---- portrait notebook: a chapter shows ONE of its two page roots at a time (a sub-page) ----
        /// <summary>0 = the Left page root, 1 = the Right one (explorer style only).</summary>
        public int Sub;
        /// <summary>The sub-page a chapter opens on (Bag: the Bag grid, B straight to the items).</summary>
        public virtual int DefaultSub { get { return 0; } }
        /// <summary>Captions of the two sub-page chips.</summary>
        public virtual string[] SubNames { get { return null; } }
        public RectTransform ActiveRoot { get { return Sub == 1 ? Right : Left; } }
        /// <summary>Where the root rests inside the pages host: the Right roots are shifted onto the Left page's place.</summary>
        public Vector2 HomeOf(RectTransform root)
        {
            if (AstralJournalArt.MusicBox) return new Vector2(root == Right ? StarJournalMusicLayout.PageShift : -StarJournalMusicLayout.PageShift, 0f); // the two pages sit centred on their trays
            return AstralJournalArt.Explorer && root == Right ? StarJournalLayout.RightHome : Vector2.zero;
        }
        /// <summary>Entering the chapter from another one (or opening the book on it): back to its default sub-page.</summary>
        public void EnterChapter() { Sub = DefaultSub; }
        /// <summary>A page asks for another sub-page (a tapped skill opens its details).</summary>
        protected void OpenSub(int sub) { if (StarJournal.Instance != null) StarJournal.Instance.TurnSub(this, sub); }
        /// <summary>The sub-page `sub` was just shown (the Bag moves its item card there).</summary>
        protected virtual void OnSubShown(int sub) { }

        /// <summary>Page numbers printed at the bottom corners (01/02 Profile, 03/04 Bag, 05/06 Skills ...).</summary>
        public abstract int FirstPage { get; }

        public void Create(Transform host, string name)
        {
            Left = Page(host, name + "Left", StarJournalLayout.PaperLeft, "paper-left", out LeftPaper);
            Right = Page(host, name + "Right", StarJournalLayout.PaperRight, "paper-right", out RightPaper);
            leftNumber = U.Txt(Left, "PageNo", StarJournalLayout.PageNumberLeft.x, StarJournalLayout.PageNumberLeft.y, 40f, 24f, FirstPage.ToString("00"), 18, U.Text, TextAnchor.MiddleCenter, RoSoftTheme.ExtraBold);
            rightNumber = U.Txt(Right, "PageNo", StarJournalLayout.PageNumberRight.x, StarJournalLayout.PageNumberRight.y, 40f, 24f, (FirstPage + 1).ToString("00"), 18, U.Text, TextAnchor.MiddleCenter, RoSoftTheme.ExtraBold);
            Sub = DefaultSub;
            if (AstralJournalArt.Explorer) Right.anchoredPosition = StarJournalLayout.RightHome;
            if (AstralJournalArt.MusicBox) { Left.anchoredPosition = HomeOf(Left); Right.anchoredPosition = HomeOf(Right); }
            Build(Left, Right);
            leftNumber.transform.SetAsLastSibling();
            rightNumber.transform.SetAsLastSibling();
            if (AstralJournalArt.Explorer || AstralJournalArt.MusicBox) { leftNumber.gameObject.SetActive(false); rightNumber.gameObject.SetActive(false); } // one sheet per chapter / the music box trays: no 01 / 02 folios
            SetVisible(false, false);
        }

        static RectTransform Page(Transform host, string name, Rect paper, string piece, out Image img)
        {
            RectTransform root = UiKit.Rect(host, name, 0f, 0f, StarJournal.FrameW, StarJournal.FrameH);
            img = U.Img(root, "Paper", paper.x, paper.y, paper.width, paper.height, piece);
            img.preserveAspect = false;
            img.enabled = false; // the book's own paper shows while the page lies flat; this copy only bends with a turning sheet
            return root;
        }

        public void SetVisible(bool left, bool right)
        {
            if (AstralJournalArt.Explorer) // portrait: only the chosen sub-page root is on
            {
                bool on = left || right;
                Left.gameObject.SetActive(on && Sub == 0);
                Right.gameObject.SetActive(on && Sub == 1);
                Visible = on;
                if (on) OnSubShown(Sub);
                return;
            }
            Left.gameObject.SetActive(left);
            Right.gameObject.SetActive(right);
            Visible = left || right;
        }

        protected abstract void Build(RectTransform left, RectTransform right);
        public virtual void Refresh() { }
        public virtual void Tick() { }
        public virtual void OnShown() { }
        /// <summary>Leaving the page or closing the book: drop pending confirmations, drags and popups.</summary>
        public virtual void OnHidden() { }
    }
}
