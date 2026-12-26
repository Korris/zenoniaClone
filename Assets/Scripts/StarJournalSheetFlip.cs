using UnityEngine;
using UnityEngine.UI;

namespace ZenoniaProto
{
    /// <summary>What StarJournal needs from a chapter change: the sideways curl (StarJournalFlip) or the flip-up sheet (StarJournalSheetFlip).</summary>
    public interface IJournalTurn
    {
        bool Running { get; }
        /// <summary>The chapter the book shows, or is turning to.</summary>
        JournalTab Target { get; }
        void Settle(JournalTab tab);
        void Begin(JournalTab tab);
        /// <summary>Portrait notebook: flips to the other sub-page of the open chapter (no-op for the two-page books).</summary>
        void BeginSub(int sub);
        void Tick(float dt);
        void Stop();
    }

    /// <summary>
    /// Portrait notebook page change (unscaled time). The new page is already shown flat under the sheet; the old one (a copy of the paper + the old page root) swings UP around
    /// the top edge of the paper (scale Y 1 -> 0, pivot at the top-centre, a little narrower, darker) like a page flipped over a clipboard.
    /// Two drivers share one pose function (Apply):
    ///  - a timer: tab taps (chapter, 220 ms) and the sub-page chips (140 ms);
    ///  - the pointer (StarJournalPageDrag): dragging empty paper UP lifts the sheet toward the hinge and shows the NEXT page, dragging DOWN lets the PREVIOUS page (hinged at the top)
    ///    fall back over the current one. The pose follows the drag distance; release past 40 % of the sheet height (or a fast flick) commits, otherwise the sheet falls back.
    /// Page order (14 pages) = Profile (Hero, Stats), Bag (Equipment, Bag), Skills (Tree, Details) ... Settings (Sound, Display); it stops at both ends (no wrap).
    /// A chapter shows one page root at a time (StarJournalSpread.ActiveRoot); the Right roots rest at StarJournalLayout.RightHome.
    /// </summary>
    public sealed class StarJournalSheetFlip : IJournalTurn
    {
        public const float Seconds = 0.46f, SubSeconds = 0.36f; // a real paper roll needs time to read (the 0.22 s squash looked cheap, 23/12)
        public const float DragFullFraction = 0.8f, CommitFraction = 0.4f, FlickUnitsPerSecond = 900f, SettlePerSecond = 6f;
        const int PageCount = 14;
        static readonly Color Shade = new Color(0.55f, 0.46f, 0.38f, 1f);

        readonly StarJournal journal;
        readonly Image paper, paperBack;
        readonly RectTransform paperRt, host;
        readonly System.Collections.Generic.List<StarJournalPaperRoll> rolls = new System.Collections.Generic.List<StarJournalPaperRoll>();
        readonly Vector2 pivotInHost;   // top-centre of the sheet in pages-host coordinates (the hinge of the flip)
        StarJournalSpread from, to, swingOwner;
        RectTransform fromRoot, toRoot, swingRoot;
        CanvasGroup groupSwing;
        JournalTab current, target, pending;
        float t, speed = 1f, duration = Seconds;
        // pointer-driven turn
        bool manual, dragging, reverse;
        float prog, goal, lastDist, lastTime, vel;
        StarJournalSpread dstSpread;
        JournalTab dstTab;
        int origSub, dstBackupSub;

        public bool Running { get; private set; }
        public JournalTab Target { get { return Running ? pending : current; } }

        public StarJournalSheetFlip(StarJournal owner, RectTransform host)
        {
            journal = owner;
            this.host = host;
            Rect s = StarJournalLayout.Sheet;
            float k = StarJournalLayout.HostScale;
            Rect local = new Rect((s.x - StarJournalLayout.HostX) / k, (s.y - StarJournalLayout.HostY) / k, s.width / k, s.height / k);
            pivotInHost = new Vector2(local.x + local.width * 0.5f, local.y);
            paper = StarJournal.SlicedPiece(host, "FlipPaper", local, AstralJournalArt.Paper, 0.2f, 48f / k);
            paperRt = paper.rectTransform;
            paperRt.pivot = new Vector2(0.5f, 1f);
            paperRt.anchoredPosition = new Vector2(pivotInHost.x, -pivotInHost.y);
            paper.gameObject.SetActive(false);
            // the back of the rolled sheet: a second paper copy drawn above the swinging page, showing only where the sheet faces away
            paperBack = StarJournal.SlicedPiece(host, "FlipPaperBack", local, AstralJournalArt.Paper, 0.2f, 48f / k);
            paperBack.raycastTarget = false;
            paperBack.gameObject.AddComponent<StarJournalPaperRoll>().Back = true;
            paperBack.gameObject.SetActive(false);
        }

        public void Settle(JournalTab tab) { current = pending = target = tab; }

        // ---------------- timer-driven turns (tabs, sub-page chips) ----------------

        public void Begin(JournalTab tab)
        {
            if (Running) { if (!manual) { pending = tab; speed = 2.5f; } return; } // the latest tap wins; finish this sheet quickly (a held drag is not interrupted)
            if (tab == current) return;
            target = pending = tab;
            from = journal.Spread(current, true);
            to = journal.Spread(tab, true);
            to.EnterChapter();
            to.Refresh();
            from.OnHidden();
            fromRoot = from.ActiveRoot;
            from.SetVisible(true, true);
            to.SetVisible(true, true);
            toRoot = to.ActiveRoot;
            journal.Tabs.Select(tab, false);
            journal.ShowSubBar(to);
            Launch(Seconds);
        }

        /// <summary>The open chapter flips to its other sub-page.</summary>
        public void BeginSub(int sub)
        {
            if (Running) return;
            from = to = journal.Spread(current, true);
            if (from.Sub == sub) return;
            fromRoot = from.ActiveRoot;
            from.Sub = sub;
            target = pending = current;
            from.Refresh();
            from.SetVisible(true, true);
            toRoot = from.ActiveRoot;
            fromRoot.gameObject.SetActive(true); // both page roots are up while the old one swings away
            journal.ShowSubBar(from);
            Launch(SubSeconds);
        }

        void Launch(float seconds)
        {
            duration = seconds;
            manual = false; reverse = false;
            swingRoot = fromRoot; swingOwner = from;
            Stack(toRoot, swingRoot);
            t = 0f; speed = 1f;
            Running = true;
            StarJournal.PlaySfx("journal-page-flip", seconds < Seconds ? 0.4f : 0.55f);
            Apply();
        }

        /// <summary>Order inside the pages host: the page that stays (flat), then the paper copy, then the swinging page on top of it, hinged at the sheet's top edge.</summary>
        void Stack(RectTransform stays, RectTransform swing)
        {
            stays.SetAsLastSibling();
            paper.gameObject.SetActive(true);
            paper.color = Color.white;
            paperRt.localScale = Vector3.one;
            paperRt.SetAsLastSibling();
            swing.SetAsLastSibling();
            HingeAtTop(swing);
            groupSwing = Group(swing);
            groupSwing.alpha = 1f;
            paperBack.gameObject.SetActive(true);
            paperBack.color = Color.white;
            paperBack.rectTransform.SetAsLastSibling();
            // roll geometry in pages-host space, measured on the paper copy (= the sheet)
            Vector3[] w = new Vector3[4];
            paperRt.GetWorldCorners(w);
            Vector3 lo = host.InverseTransformPoint(w[0]), hi = host.InverseTransformPoint(w[2]);
            StarJournalPaperRoll.State.Book = host;
            StarJournalPaperRoll.State.YBot = lo.y;
            StarJournalPaperRoll.State.YTop = hi.y;
            StarJournalPaperRoll.State.Cx = (lo.x + hi.x) * 0.5f;
            StarJournalPaperRoll.State.R = (hi.y - lo.y) * 0.085f;
            rolls.Clear();
            StarJournalPaperRoll.Attach(paperRt, rolls);
            StarJournalPaperRoll.Attach(swing, rolls);
            rolls.Add(paperBack.GetComponent<StarJournalPaperRoll>());
        }

        /// <summary>The turn ended: the page lies flat again (effects off, the back copy hidden).</summary>
        void Unroll()
        {
            foreach (StarJournalPaperRoll r in rolls) if (r != null && !r.Back) { r.enabled = false; r.Touch(); }
            rolls.Clear();
            paperBack.gameObject.SetActive(false);
        }

        static CanvasGroup Group(RectTransform rt) { return rt.GetComponent<CanvasGroup>() ?? rt.gameObject.AddComponent<CanvasGroup>(); }

        /// <summary>Pivot of a full-frame page root at the hinge (top-centre of the sheet), keeping the root where it is (it rests at HomeOf).</summary>
        void HingeAtTop(RectTransform rt)
        {
            Vector2 size = rt.sizeDelta, home = swingOwner.HomeOf(rt);
            Vector2 np = new Vector2((pivotInHost.x - home.x) / size.x, 1f - pivotInHost.y / size.y);
            rt.pivot = np;
            rt.anchoredPosition = home + new Vector2(np.x * size.x, (np.y - 1f) * size.y); // the old pivot was the top-left corner (0, 1)
        }

        void ResetRoot(RectTransform rt)
        {
            rt.pivot = new Vector2(0f, 1f);
            rt.anchoredPosition = swingOwner.HomeOf(rt);
            rt.localScale = Vector3.one;
            CanvasGroup g = rt.GetComponent<CanvasGroup>();
            if (g != null) g.alpha = 1f;
        }

        public void Tick(float dt)
        {
            journal.Tabs.Tick(dt);
            if (!Running) return;
            if (manual)
            {
                if (!dragging)
                {
                    prog = Mathf.MoveTowards(prog, goal, dt * SettlePerSecond);
                    if (Mathf.Approximately(prog, goal)) { FinishManual(); return; }
                }
                Apply();
                return;
            }
            t = StarJournalFlip.HoldAt >= 0f ? StarJournalFlip.HoldAt : t + dt * speed;
            if (t >= duration && StarJournalFlip.HoldAt < 0f) { Finish(); return; }
            Apply();
        }

        /// <summary>Closing the book mid-turn: drop the sheet, show the target flat.</summary>
        public void Stop()
        {
            if (!Running) return;
            if (manual) { dragging = false; goal = prog > 0.5f ? 1f : 0f; FinishManual(); return; }
            pending = target; // closing drops any queued chapter
            Finish();
        }

        void Finish()
        {
            Unroll();
            ResetRoot(swingRoot);
            paper.gameObject.SetActive(false);
            Running = false;
            JournalTab next = pending;
            journal.ShowOnly(target);
            if (next != target) Begin(next);
        }

        /// <summary>One pose of the sheet. `p` = how far the turn has gone (0 = the page lies flat, 1 = the sheet has swung to the hinge); a page coming back down (reverse) grows from the hinge.</summary>
        void Apply()
        {
            float p = manual ? prog : Mathf.Clamp01(t / duration), e = 0.5f - 0.5f * Mathf.Cos(Mathf.PI * p); // InOutSine
            float lies = reverse ? e : 1f - e;                 // 1 = the swinging page covers the sheet
            // the sheet rolls up from its bottom edge (StarJournalPaperRoll): the fold line climbs the page, the flap folds over and goes behind the hinge
            StarJournalPaperRoll.State.SetProgress(1f - lies);
            foreach (StarJournalPaperRoll r in rolls) if (r != null) r.Touch();
        }

        // ---------------- pointer-driven turn (StarJournalPageDrag) ----------------

        /// <summary>The pointer grabbed empty paper: `dir` +1 = dragging up (next page), -1 = dragging down (previous page). False when there is no such page or a turn is running.</summary>
        public bool BeginDrag(int dir)
        {
            if (Running) return false;
            from = journal.Spread(current, true);
            int index = (int)current * 2 + from.Sub + dir;
            if (index < 0 || index >= PageCount) return false; // the first / last page: nothing to turn to (no wrap)
            dstTab = (JournalTab)(index / 2);
            dstSpread = journal.Spread(dstTab, true);
            origSub = from.Sub;
            dstBackupSub = dstSpread.Sub;
            fromRoot = from.ActiveRoot;
            dstSpread.Sub = index % 2;
            dstSpread.Refresh();
            dstSpread.SetVisible(true, true);
            toRoot = dstSpread.ActiveRoot;
            fromRoot.gameObject.SetActive(true);
            reverse = dir < 0;
            swingRoot = reverse ? toRoot : fromRoot;
            swingOwner = reverse ? dstSpread : from;
            Stack(reverse ? fromRoot : toRoot, swingRoot);
            manual = true; dragging = true;
            prog = goal = 0f; vel = 0f; lastDist = 0f; lastTime = Time.unscaledTime;
            target = pending = current; // the chapter stays the current one until the drag commits
            Running = true;
            Apply();
            return true;
        }

        /// <summary>Distance dragged along the turn direction, in frame units (0 at the grab point).</summary>
        public void Drag(float dist)
        {
            if (!manual || !dragging) return;
            float now = Time.unscaledTime, dt = Mathf.Max(0.001f, now - lastTime);
            vel = Mathf.Lerp(vel, (dist - lastDist) / dt, 0.5f);
            lastDist = dist; lastTime = now;
            prog = Mathf.Clamp01(dist / (StarJournalLayout.Sheet.height * DragFullFraction));
            Apply();
        }

        /// <summary>Released: past 40 % of the sheet height (or flicked) the turn completes, else the sheet falls back.</summary>
        public void EndDrag()
        {
            if (!manual || !dragging) return;
            dragging = false;
            bool commit = lastDist >= StarJournalLayout.Sheet.height * CommitFraction || vel >= FlickUnitsPerSecond;
            goal = commit ? 1f : 0f;
            if (commit) StarJournal.PlaySfx("journal-page-flip", 0.55f);
        }

        void FinishManual()
        {
            Unroll();
            ResetRoot(swingRoot);
            paper.gameObject.SetActive(false);
            Running = false; manual = false; reverse = false;
            if (goal > 0.5f)
            {
                target = pending = dstTab;
                journal.ShowOnly(dstTab); // also hides the old chapter, selects the tab, shows the sub-page chips
                return;
            }
            dstSpread.Sub = dstBackupSub; // fell back: undo the early sub-page switch
            from.Sub = origSub;
            if (dstSpread != from) dstSpread.SetVisible(false, false);
            journal.ShowOnly(current);
        }
    }
}
