using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using U = ZenoniaProto.StarJournalUi;
using C = ZenoniaProto.StarJournalPageCurl.State;

namespace ZenoniaProto
{
    /// <summary>
    /// The 320 ms page turn of the Star Journal (spec 4.5): a tab further down turns the right page to the left, further up the left page
    /// to the right; jumping several chapters still turns one sheet. Front of the sheet = the page that leaves, back = the destination's
    /// facing page; under it the other two pages lie flat. The sheet's angle follows the spec's timeline (0 ms 0 deg ... 300 ms 180 deg),
    /// turned into the curl of StarJournalPageCurl (radius peaks at ~75 units mid-turn, top corner ~25 ms ahead of the bottom, the curled
    /// part rises a little like mockup 4). The painted shadow (turn-shadow) runs along the curl on the page underneath; the landing bounces
    /// 2-3 units and the compass needle wobbles. A tap on another tab mid-turn becomes the next target and hurries the current turn.
    /// </summary>
    public sealed class StarJournalFlip : IJournalTurn
    {
        public const float Seconds = 0.32f;
        static readonly float[] KeyMs = { 0f, 25f, 50f, 80f, 110f, 145f, 160f, 180f, 210f, 250f, 285f, 300f, 320f };
        static readonly float[] KeyDeg = { 0f, 2f, 9f, 30f, 60f, 92f, 110f, 130f, 152f, 170f, 178f, 180f, 180f }; // R2: 130 deg at 180 ms puts the free edge where mockup 4 has it
        const float BendDeg = 60f, BowDeg = 26f, TiltDeg = 2f, PerspK = 0.00035f; // R3: less top/bottom asymmetry

        readonly StarJournal journal;
        const int Bands = 12; // the shadow follows the curved edge in 12 overlapping bands, so it reads as one soft shape (review R3 F01)
        readonly RawImage[] near = new RawImage[Bands], far = new RawImage[Bands];
        readonly RectTransform shadowHolder;
        readonly List<StarJournalPageCurl> curls = new List<StarJournalPageCurl>();
        StarJournalSpread from, to;
        Image frontPaper, backPaper;
        JournalTab current, target, pending;
        float t, speed = 1f;
        int dir;

        public bool Running { get; private set; }
        /// <summary>The chapter the book shows, or is turning to.</summary>
        public JournalTab Target { get { return Running ? pending : current; } }
        /// <summary>Capture runs: hold the turn at this time (seconds) instead of playing it; negative = play.</summary>
        public static float HoldAt = -1f;

        public StarJournalFlip(StarJournal owner, RectTransform fxHost)
        {
            journal = owner;
            shadowHolder = UiKit.Rect(fxHost, "TurnShadows", 0f, 0f, StarJournal.FrameW, StarJournal.FrameH);
            for (int b = 0; b < Bands; b++)
            {
                near[b] = Band(shadowHolder, "Near" + b, b);
                far[b] = Band(shadowHolder, "Far" + b, b);
            }
            ShowShadows(false);
        }

        /// <summary>The book shows `t` flat (no turn running).</summary>
        public void Settle(JournalTab tab) { current = pending = target = tab; }

        /// <summary>Sub-pages exist only in the portrait notebook (StarJournalSheetFlip): the two-page books show both pages at once.</summary>
        public void BeginSub(int sub) { }

        public void Begin(JournalTab tab)
        {
            if (Running) { pending = tab; speed = 2.5f; return; } // the latest tap wins; finish this sheet quickly
            if (tab == current) return;
            target = pending = tab;
            dir = (int)tab > (int)current ? 1 : -1;
            from = journal.Spread(current, true);
            to = journal.Spread(tab, true);
            to.Refresh();
            from.OnHidden();
            RectTransform front = dir > 0 ? from.Right : from.Left, back = dir > 0 ? to.Left : to.Right;
            from.SetVisible(true, true);
            to.SetVisible(true, true);
            shadowHolder.SetParent(journal.PagesHost, false); // under the turning sheet, over the pages lying flat (review R2 F01)
            shadowHolder.SetAsLastSibling();
            front.SetAsLastSibling();
            back.SetAsLastSibling();
            frontPaper = dir > 0 ? from.RightPaper : from.LeftPaper;
            backPaper = dir > 0 ? to.LeftPaper : to.RightPaper;
            frontPaper.enabled = backPaper.enabled = true;
            Attach(front, false);
            Attach(back, true);
            journal.Tabs.Select(tab, false);
            t = 0f; speed = 1f;
            Running = true;
            Apply();
        }

        void Attach(RectTransform root, bool isBack)
        {
            foreach (Graphic g in root.GetComponentsInChildren<Graphic>(true))
            {
                StarJournalPageCurl c = g.GetComponent<StarJournalPageCurl>() ?? g.gameObject.AddComponent<StarJournalPageCurl>();
                c.Back = isBack;
                c.enabled = true;
                curls.Add(c);
            }
        }

        public void Tick(float dt)
        {
            journal.Tabs.Tick(dt);
            if (!Running) return;
            t = HoldAt >= 0f ? HoldAt : t + dt * speed;
            if (t >= Seconds && HoldAt < 0f) { Finish(); return; }
            Apply();
        }

        /// <summary>Closing the book mid-turn: drop the sheet, show the target flat.</summary>
        public void Stop()
        {
            if (!Running) return;
            pending = target; // closing drops any queued chapter
            Finish();
        }

        void Finish()
        {
            foreach (StarJournalPageCurl c in curls) if (c != null) c.enabled = false;
            curls.Clear();
            ShowShadows(false);
            if (frontPaper != null) frontPaper.enabled = false;
            if (backPaper != null) backPaper.enabled = false;
            Running = false;
            journal.SetNeedle(0f);
            JournalTab next = pending;
            journal.ShowOnly(target);
            if (next != target) Begin(next);
        }

        static float Degrees(float ms)
        {
            for (int i = 1; i < KeyMs.Length; i++)
                if (ms <= KeyMs[i]) return Mathf.Lerp(KeyDeg[i - 1], KeyDeg[i], Mathf.SmoothStep(0f, 1f, (ms - KeyMs[i - 1]) / (KeyMs[i] - KeyMs[i - 1])));
            return 180f;
        }

        void Apply()
        {
            float ms = t * 1000f, p = Degrees(ms) / 180f, w = StarJournalLayout.PaperRight.width;
            float curl = Mathf.Sin(Mathf.PI * p);
            RectTransform book = journal.Frame;
            C.Book = book;
            C.Dir = dir;
            C.SpineX = StarJournalLayout.SpineX - StarJournal.FrameW * 0.5f;
            C.MidY = StarJournal.FrameH * 0.5f - (StarJournalLayout.PaperRight.y + StarJournalLayout.PaperRight.height * 0.5f);
            C.PageW = w;
            C.HalfH = StarJournalLayout.PaperRight.height * 0.5f;
            C.Phi = p * 180f;
            C.Bend = BendDeg * curl * Mathf.Cos(0.69f * Mathf.PI * p); // outer edge lags while the sheet rises, none at ~180 ms, leads a little as it lands
            C.Bow = BowDeg * curl;            // the middle of the free edge lags the corners: the hollow edge of mockup 4
            C.Tilt = TiltDeg * curl;          // top corner ~25 ms ahead of the bottom
            C.Persp = PerspK;
            C.Curl = curl;
            C.Prepare();
            C.BackDrop = ms > 300f ? -2.5f * Mathf.Sin(Mathf.PI * Mathf.Clamp01((ms - 300f) / 20f)) : 0f;
            foreach (StarJournalPageCurl c in curls) if (c != null) c.Touch();
            journal.SetNeedle(ms > 280f ? 7f * Mathf.Sin((ms - 280f) / 40f * Mathf.PI * 2f) * Mathf.Clamp01((340f - ms) / 60f) : 0f);
            PlaceShadows(p, curl);
        }

        /// <summary>
        /// Shadow of the lifted sheet on the page underneath: first beside the sheet's farthest reach on the revealed page (p &lt; 0.55), then beside the free
        /// edge on the old page it is about to cover. Positions in frame units (top-left origin), mirrored for a backward turn.
        /// </summary>
        void PlaceShadows(float p, float curl)
        {
            float spine = StarJournalLayout.SpineX, top = StarJournalLayout.PaperRight.y, bandH = StarJournalLayout.PaperRight.height / Bands;
            bool showNear = p < 0.6f && curl > 0.02f, showFar = p > 0.42f && curl > 0.02f;
            float nearA = Mathf.Clamp01(curl * 1.3f) * Mathf.Clamp01((0.6f - p) / 0.15f), farA = Mathf.Clamp01(curl * 1.6f) * Mathf.Clamp01((p - 0.42f) / 0.1f);
            for (int b = 0; b < Bands; b++)
            {
                float fy = 1f - (b + 0.5f) * 2f / Bands; // +0.67 top band, 0 middle, -0.67 bottom
                float free = C.EdgeX(fy, 1f), apex = 0f;
                for (int i = 0; i <= 20; i++) apex = Mathf.Max(apex, C.EdgeX(fy, i / 20f));
                float mid = 1f - Mathf.Abs(fy) * 0.45f; // wider in the middle of the page than near the corners (80-105 vs 50-75)
                near[b].enabled = showNear; far[b].enabled = showFar;
                Place(near[b], spine + dir * apex, (35f + 50f * curl) * mid, top + b * bandH, bandH, nearA, dir);
                Place(far[b], spine + dir * free, (55f + 50f * curl) * mid, top + b * bandH, bandH, farA, -dir); // past the spine the free edge shades the old page
            }
        }

        /// <summary>
        /// One band of the turn shadow: a slice of the painted shadow (turn-shadow) whose UVs continue from the band above, so the 12 bands
        /// read as one picture: only the top and bottom bands carry the painting's soft ends (review R4: the faded ends of every band
        /// drew light seams).
        /// </summary>
        static RawImage Band(RectTransform parent, string name, int b)
        {
            RawImage img = UiKit.Rect(parent, name, 0f, 0f, 80f, 40f).gameObject.AddComponent<RawImage>();
            img.raycastTarget = false;
            Sprite s = StarJournalArt.Get("turn-shadow");
            img.texture = s != null ? s.texture : null;
            img.uvRect = new Rect(0f, 1f - (b + 1f) / Bands, 1f, 1f / Bands); // band 0 = the top of the painting
            return img;
        }

        void ShowShadows(bool on) { for (int b = 0; b < Bands; b++) near[b].enabled = far[b].enabled = on; }

        void Place(RawImage img, float edgeX, float width, float top, float height, float alpha, int facing)
        {
            if (!img.enabled) return;
            RectTransform rt = img.rectTransform;
            rt.sizeDelta = new Vector2(width, height); // bands meet edge to edge: an overlap would draw a darker seam
            rt.localScale = new Vector3(facing, 1f, 1f); // the art fades away from the edge toward +x; -1 = toward -x
            rt.pivot = new Vector2(0f, 1f);
            rt.anchoredPosition = new Vector2(edgeX, -top);
            img.color = new Color(1f, 1f, 1f, alpha);
        }
    }
}
