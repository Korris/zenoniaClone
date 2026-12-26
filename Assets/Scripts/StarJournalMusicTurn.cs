using UnityEngine;

namespace ZenoniaProto
{
    /// <summary>
    /// Chapter change of the Celestial Music Box (IJournalTurn): no page turn and no sub-pages, both page roots of a chapter are visible at once. The new chapter is shown at once
    /// underneath while the old one fades out and the new one fades in with an 8-unit slide, ~100 ms (unscaled time). Tapping another key mid-change cancels the old one (it lands
    /// at once). Never reports Running, so taps on page content and keys are never blocked. Also ticks the box (keys, gears, cylinder) and plays the key note + gear sound.
    /// </summary>
    public sealed class StarJournalMusicTurn : IJournalTurn
    {
        const float Seconds = 0.10f, SlideUnits = 8f;

        readonly StarJournal journal;
        readonly StarJournalMusicBox box;
        JournalTab current;
        StarJournalSpread from, to;
        float t;
        int dir;
        bool active;

        public StarJournalMusicTurn(StarJournal owner, StarJournalMusicBox musicBox) { journal = owner; box = musicBox; }

        public bool Running { get { return false; } }
        public JournalTab Target { get { return current; } }
        public void BeginSub(int sub) { }

        /// <summary>The book shows `tab` flat (opening, the end of a ShowOnly): drops any change in progress, keys snap.</summary>
        public void Settle(JournalTab tab)
        {
            active = false;
            Reset(from); Reset(to);
            current = tab;
            box.Select(tab, true);
        }

        public void Begin(JournalTab tab)
        {
            if (tab == current) return; // re-tapping the open key: nothing, no sound
            if (active) Finish();
            from = journal.Spread(current, true);
            to = journal.Spread(tab, true);
            dir = (int)tab > (int)current ? 1 : -1;
            from.OnHidden();
            to.SetVisible(true, true);
            to.OnShown();
            to.Refresh();
            journal.SetTabNow(tab);
            Block(from, false);
            current = tab;
            box.Select(tab, false);
            box.Kick();
            StarJournalMusicSfx.Key(tab);
            StarJournalMusicSfx.Gear();
            t = 0f;
            active = true;
            Apply(0f);
            if (StarJournal.NoAnim) Finish(); // --journal-no-anim (captures): land at once, never a frame of two chapters cross-fading
        }

        public void Tick(float dt)
        {
            box.Tick(dt);
            if (!active) return;
            t += dt;
            float p = Mathf.Clamp01(t / Seconds);
            Apply(p);
            if (p >= 1f) Finish();
        }

        /// <summary>The change lands at once (a new tap, closing the book).</summary>
        public void Stop() { if (active) Finish(); }

        void Finish()
        {
            active = false;
            if (from != null) from.SetVisible(false, false);
            Reset(from); Reset(to);
        }

        void Apply(float p)
        {
            float e = 1f - (1f - p) * (1f - p); // out-quad
            Pose(from, 1f - e, -dir * SlideUnits * e);
            Pose(to, e, dir * SlideUnits * (1f - e));
        }

        static void Pose(StarJournalSpread s, float alpha, float dx)
        {
            if (s == null) return;
            foreach (RectTransform root in new[] { s.Left, s.Right })
            {
                Group(root).alpha = alpha;
                Vector2 home = s.HomeOf(root);
                root.anchoredPosition = new Vector2(home.x + dx, home.y);
            }
        }

        static void Reset(StarJournalSpread s)
        {
            if (s == null) return;
            Pose(s, 1f, 0f);
            Block(s, true);
        }

        static void Block(StarJournalSpread s, bool on)
        {
            if (s == null) return;
            Group(s.Left).blocksRaycasts = on;
            Group(s.Right).blocksRaycasts = on;
        }

        static CanvasGroup Group(RectTransform rt)
        {
            CanvasGroup g;
            return rt.TryGetComponent(out g) ? g : rt.gameObject.AddComponent<CanvasGroup>();
        }
    }
}
