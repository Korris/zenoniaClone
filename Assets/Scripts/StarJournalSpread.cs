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
    public abstract class StarJournalSpread
    {
        public RectTransform Left, Right;
        /// <summary>The paper of each page, shown only while that page is the turning sheet.</summary>
        public Image LeftPaper, RightPaper;
        public bool Visible { get; private set; }
        Text leftNumber, rightNumber;

        /// <summary>Page numbers printed at the bottom corners (01/02 Profile, 03/04 Bag, 05/06 Skills ...).</summary>
        public abstract int FirstPage { get; }

        public void Create(Transform host, string name)
        {
            Left = Page(host, name + "Left", StarJournalLayout.PaperLeft, "paper-left", out LeftPaper);
            Right = Page(host, name + "Right", StarJournalLayout.PaperRight, "paper-right", out RightPaper);
            leftNumber = U.Txt(Left, "PageNo", StarJournalLayout.PageNumberLeft.x, StarJournalLayout.PageNumberLeft.y, 40f, 24f, FirstPage.ToString("00"), 18, U.Text, TextAnchor.MiddleCenter, RoSoftTheme.ExtraBold);
            rightNumber = U.Txt(Right, "PageNo", StarJournalLayout.PageNumberRight.x, StarJournalLayout.PageNumberRight.y, 40f, 24f, (FirstPage + 1).ToString("00"), 18, U.Text, TextAnchor.MiddleCenter, RoSoftTheme.ExtraBold);
            Build(Left, Right);
            leftNumber.transform.SetAsLastSibling();
            rightNumber.transform.SetAsLastSibling();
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
