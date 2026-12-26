using UnityEngine;

namespace ZenoniaProto
{
    /// <summary>
    /// Open / close animation of the Explorer's Flipbook (unscaled time; the book is modal and the clock may be paused). Opening: the closed notebook (e01-00) fades in above
    /// the centre and drops (0-180 ms, EaseOutCubic), hops 12 units (180-260), then its cover flips UP around the top edge (scale Y 1 -> 0, pivot top, darkening, 260-520) and shows
    /// the open notebook underneath; input is live after that. Re-opened within 10 s of closing: ~300 ms, no bounce. Closing reverses it: cover flips down (0-180, InOutSine),
    /// settles (180-250), shrinks and fades (250-340). Sounds: Audio/sfx/ui/journal/journal-drop, journal-cover-flip (page flip: StarJournalSheetFlip).
    /// `--journal-no-anim` (capture runs) and the other styles skip all of it.
    /// </summary>
    public sealed partial class StarJournal
    {
        enum AnimPhase { None, Opening, Closing }

        internal static readonly bool NoAnim = System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "--journal-no-anim") >= 0;
        static readonly float OpenHoldMs = HoldArg();
        static float HoldArg()
        {
            string[] a = System.Environment.GetCommandLineArgs();
            int i = System.Array.IndexOf(a, "--journal-open-hold");
            return i >= 0 && i + 1 < a.Length && float.TryParse(a[i + 1], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out float v) ? v : -1f;
        }
        const float QuickWindow = 10f;               // seconds after a close in which the next open is the short one
        const float DropMs = 180f, BounceMs = 260f, OpenMs = 520f;   // full opening timeline
        const float QuickDropMs = 80f, QuickOpenMs = 300f;           // re-open: no bounce
        const float CloseFlipMs = 180f, CloseSettleMs = 250f, CloseMs = 340f;
        const float DropHeight = 110f, QuickDropHeight = 28f, HopHeight = 12f, SettleDip = 8f, DarkAtFlipEnd = 0.45f;

        AnimPhase phase;
        float phaseMs, lastClosedAt = -999f;
        bool quick, flipSoundPlayed, dropSoundPlayed;

        static float EaseOutCubic(float p) { p = 1f - Mathf.Clamp01(p); return 1f - p * p * p; }
        static float EaseInOutSine(float p) { return 0.5f - 0.5f * Mathf.Cos(Mathf.PI * Mathf.Clamp01(p)); }

        bool Animates { get { return AstralJournalArt.Explorer && !NoAnim && cover != null && StarJournalFlip.HoldAt < 0f; } }

        void BeginOpenAnim()
        {
            if (AstralJournalArt.MusicBox) { BeginMusicOpen(); return; } // fade + scale (StarJournal.MusicBox.cs)
            if (!Animates) { EndOpen(); return; }
            quick = Time.unscaledTime - lastClosedAt < QuickWindow;
            phase = AnimPhase.Opening;
            phaseMs = 0f;
            flipSoundPlayed = dropSoundPlayed = false;
            cover.gameObject.SetActive(true);
            bookGroup.alpha = 0f;
            PoseOpen(0f);
        }

        /// <summary>The opening ends at once (a tab was tapped / a key pressed / the book is closing).</summary>
        void SnapOpen() { if (phase == AnimPhase.Opening) EndOpen(); }

        void EndOpen()
        {
            phase = AnimPhase.None;
            if (cover != null) cover.gameObject.SetActive(false);
            if (bookGroup != null) bookGroup.alpha = 1f;
            ResetBookPose();
        }

        void ResetAnim()
        {
            phase = AnimPhase.None;
            lastClosedAt = Time.unscaledTime;
            if (cover != null) { cover.gameObject.SetActive(false); cover.rectTransform.localScale = Vector3.one; }
            if (bookGroup != null) bookGroup.alpha = 1f;
            ResetBookPose();
        }

        void RequestClose(bool instantly)
        {
            if (phase == AnimPhase.Closing) { if (instantly) FinishClose(); return; }
            if (AstralJournalArt.MusicBox && !instantly && !NoAnim) { BeginMusicClose(); return; }
            if (instantly || !Animates) { FinishClose(); return; }
            SnapOpen();
            flip.Stop(); // a sheet still turning lands flat before the cover comes down
            foreach (StarJournalSpread s in spreads) if (s != null) s.OnHidden();
            phase = AnimPhase.Closing;
            phaseMs = 0f;
            flipSoundPlayed = false;
            cover.gameObject.SetActive(true);
            PoseClose(0f);
            if (UnityEngine.EventSystems.EventSystem.current != null) UnityEngine.EventSystems.EventSystem.current.SetSelectedGameObject(null);
        }

        void AnimTick(float dt)
        {
            if (phase == AnimPhase.None) return;
            if (AstralJournalArt.MusicBox) { MusicAnimTick(dt); return; }
            phaseMs = OpenHoldMs >= 0f && phase == AnimPhase.Opening ? OpenHoldMs : phaseMs + dt * 1000f; // capture: --journal-open-hold MS freezes the opening
            if (phase == AnimPhase.Opening)
            {
                if (phaseMs >= (quick ? QuickOpenMs : OpenMs)) { EndOpen(); return; }
                PoseOpen(phaseMs);
            }
            else
            {
                if (phaseMs >= CloseMs) { FinishClose(); return; }
                PoseClose(phaseMs);
            }
        }

        /// <summary>One frame of the opening at `ms`. The closed notebook IS the open one (board, clip, hinge, page stack, bookmark) with the leather
        /// cover lying on its sheet (23/12: the separate closed sprite was smaller than the open notebook and showed a second clip while flipping).</summary>
        void PoseOpen(float ms)
        {
            float drop = quick ? QuickDropMs : DropMs, flipStart = quick ? QuickDropMs : BounceMs, end = quick ? QuickOpenMs : OpenMs;
            if (ms < flipStart)
            {
                float p = Mathf.Clamp01(ms / drop), e = EaseOutCubic(p);
                float dy = Mathf.Lerp(-(quick ? QuickDropHeight : DropHeight), 0f, e);
                if (!quick && ms > drop) dy -= HopHeight * Mathf.Sin(Mathf.PI * Mathf.Clamp01((ms - drop) / (BounceMs - DropMs))); // small bounce after landing
                if (ms >= drop && !dropSoundPlayed) { dropSoundPlayed = true; PlaySfx("journal-drop", 0.7f); }
                SetCover(dy, 1f, e, 0f, 0f);
                return;
            }
            if (!flipSoundPlayed) { flipSoundPlayed = true; PlaySfx("journal-cover-flip", 0.65f); }
            float f = Mathf.Clamp01((ms - flipStart) / (end - flipStart)), s = EaseInOutSine(f);
            SetCover(0f, 1f, 1f, s * DarkAtFlipEnd * 0.4f, s * 100f); // 3D swing round the top hinge (StarJournalHingeTilt), no squash
        }

        /// <summary>One frame of the closing at `ms`: cover swings down, the notebook settles, then shrinks + fades.</summary>
        void PoseClose(float ms)
        {
            if (ms < CloseFlipMs)
            {
                float s = 1f - EaseInOutSine(ms / CloseFlipMs);
                if (!flipSoundPlayed) { flipSoundPlayed = true; PlaySfx("journal-cover-flip", 0.6f); }
                SetCover(0f, 1f, 1f, s * DarkAtFlipEnd * 0.4f, s * 100f);
                return;
            }
            if (ms < CloseSettleMs)
            {
                SetCover(SettleDip * Mathf.Sin(Mathf.PI * (ms - CloseFlipMs) / (CloseSettleMs - CloseFlipMs)), 1f, 1f, 0f, 0f);
                return;
            }
            float p = (ms - CloseSettleMs) / (CloseMs - CloseSettleMs), k = Mathf.Lerp(1f, 0.9f, EaseInOutSine(p));
            SetCover(0f, k, 1f - EaseInOutSine(p), 0f, 0f);
        }

        /// <summary>Pose of the whole notebook: `dy` units down, scale `k` round the frame centre, opacity; the leather cover (e01-60, the leather of the
        /// closed-notebook art) over the sheet, darkened by `dark`, swung `tiltDegrees` round the hinge under the clip.</summary>
        void SetCover(float dy, float k, float alpha, float dark, float tiltDegrees)
        {
            book.localScale = new Vector3(k, k, 1f);
            book.anchoredPosition = new Vector2(FrameW * (1f - k) * 0.5f, -(FrameH * (1f - k) * 0.5f + dy));
            bookGroup.alpha = Mathf.Clamp01(alpha);
            RectTransform rt = cover.rectTransform;
            var tilt = cover.GetComponent<StarJournalHingeTilt>() ?? cover.gameObject.AddComponent<StarJournalHingeTilt>();
            tilt.HingeFromTop = 0f;
            tilt.Set(tiltDegrees);
            cover.sprite = AstralCompassArt.Get("e01-60");
            cover.preserveAspect = false;
            Rect b = StarJournalLayout.Board, sh = StarJournalLayout.Sheet;
            float top = StarJournalLayout.Hinge.yMax - 6f, bottom = StarJournalLayout.Stack.y + 8f; // from the hinge bar down to the page-stack edge
            rt.pivot = new Vector2(0.5f, 1f);
            rt.localScale = new Vector3(k, k, 1f);
            rt.anchoredPosition = new Vector2(FrameW * 0.5f, -(FrameH * (1f - k) * 0.5f + (top * k) + dy));
            rt.sizeDelta = new Vector2(b.width - 6f, bottom - top);
            float v = 1f - dark;
            cover.color = new Color(v, v, v, Mathf.Clamp01(alpha));
        }

        /// <summary>The notebook back at rest (open or hidden).</summary>
        void ResetBookPose()
        {
            if (book == null) return;
            book.localScale = Vector3.one;
            book.anchoredPosition = Vector2.zero;
        }
    }
}