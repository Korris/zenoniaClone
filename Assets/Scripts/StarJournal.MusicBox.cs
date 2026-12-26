using UnityEngine;

namespace ZenoniaProto
{
    /// <summary>
    /// Celestial Music Box shell of the Star Journal (default look while the e04 kit is installed; `--journal-style explorer|compass|old` bring the others back):
    /// StarJournalMusicBox paints it, StarJournalMusicTurn changes chapter (no sub-pages, no page drag, no paper roll, no cover flip). Open: fade + scale 0.97 -> 1.00 in 140 ms
    /// (OutCubic); close: fade + scale 1 -> 0.98 in 100 ms. `--journal-no-anim` skips both (and their sounds). The HUD stays visible around the box (StarJournal.Hud.cs).
    /// </summary>
    public sealed partial class StarJournal
    {
        const float MusicOpenMs = 140f, MusicCloseMs = 100f, MusicOpenScale = 0.97f, MusicCloseScale = 0.98f;
        StarJournalMusicBox music;

        void BuildMusicBoxShell()
        {
            book = UiKit.Rect(frame, "Book", 0f, 0f, FrameW, FrameH);
            bookGroup = book.gameObject.AddComponent<CanvasGroup>();
            // 23/12/2026 user: the box must not fill the screen (the mockup leaves the beach around it): the whole box (shell + pages) is drawn at ShellScale
            // round the frame centre. Layout numbers stay those of the full-size box.
            float k = StarJournalMusicLayout.ShellScale;
            RectTransform shell = UiKit.Rect(book, "Shell", FrameW * (1f - k) * 0.5f, FrameH * (1f - k) * 0.5f, FrameW, FrameH);
            shell.localScale = new Vector3(k, k, 1f);
            music = new StarJournalMusicBox(shell, OnTab, () => Close());
            pagesHost = UiKit.Rect(music.Inner, "Pages", 0f, 0f, FrameW, FrameH); // content coordinates of the old two-page book, scaled by the Inner host
            pagesGroup = pagesHost.gameObject.AddComponent<CanvasGroup>();
            topHost = UiKit.Rect(frame, "Top", 0f, 0f, FrameW, FrameH);
        }

        /// <summary>The chapter shown changed (the music box tracks it itself).</summary>
        internal void SetTabNow(JournalTab t) { tab = t; }

        /// <summary>A page cue ("item", "equip", "confirm", "invalid") in the music-box style; silent in the other styles.</summary>
        internal static void UiCue(string cue) { if (AstralJournalArt.MusicBox) StarJournalMusicSfx.Cue(cue); }

        void BeginMusicOpen()
        {
            if (NoAnim) { EndOpen(); return; }
            phase = AnimPhase.Opening;
            phaseMs = 0f;
            PoseMusic(0f, MusicOpenScale);
            StarJournalMusicSfx.Open();
        }

        void BeginMusicClose()
        {
            SnapOpen();
            flip.Stop();
            foreach (StarJournalSpread s in spreads) if (s != null) s.OnHidden();
            phase = AnimPhase.Closing;
            phaseMs = 0f;
            PoseMusic(1f, 1f);
            StarJournalMusicSfx.Close();
            if (UnityEngine.EventSystems.EventSystem.current != null) UnityEngine.EventSystems.EventSystem.current.SetSelectedGameObject(null);
        }

        void MusicAnimTick(float dt)
        {
            phaseMs += dt * 1000f;
            if (phase == AnimPhase.Opening)
            {
                if (phaseMs >= MusicOpenMs) { EndOpen(); return; }
                float e = EaseOutCubic(phaseMs / MusicOpenMs);
                PoseMusic(e, Mathf.Lerp(MusicOpenScale, 1f, e));
            }
            else
            {
                if (phaseMs >= MusicCloseMs) { FinishClose(); return; }
                float p = phaseMs / MusicCloseMs;
                PoseMusic(1f - p, Mathf.Lerp(1f, MusicCloseScale, p));
            }
        }

        /// <summary>The box at opacity `alpha`, scaled by `k` round the frame centre.</summary>
        void PoseMusic(float alpha, float k)
        {
            bookGroup.alpha = Mathf.Clamp01(alpha);
            book.localScale = new Vector3(k, k, 1f);
            book.anchoredPosition = new Vector2(FrameW * (1f - k) * 0.5f, -FrameH * (1f - k) * 0.5f);
        }
    }
}
