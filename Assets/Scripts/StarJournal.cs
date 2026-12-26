using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using ZenoniaProto.Rpg;
using U = ZenoniaProto.StarJournalUi;

namespace ZenoniaProto
{
    /// <summary>The seven chapters in book order (tabs top to bottom, page numbers 01-14). Mounts joined in the Astral Compass Edition.</summary>
    public enum JournalTab { Profile, Bag, Skills, Pet, Mounts, Quests, Settings }

    /// <summary>
    /// The Asteria Star Journal: the book menu that replaces the bag and the skill window (ChatGPT design + implementation spec,
    /// docs/reference/ui/hud-proposal-chatgpt/book-menu/ and docs/reference/ui/star-journal/star-journal-impl-spec-chatgpt.txt).
    /// One open book on the map: cover, paper, spine, compass and bookmark stay put; six chapter tabs on the right edge; each tab is a
    /// spread (left + right page, StarJournalSpread). Changing tab turns ONE sheet in 320 ms (StarJournalFlip), down = right-to-left.
    /// Opened through UiScreens (B / the HUD Bag button = Bag page, T / Skills button = Skills page) while Enabled; the old InventoryPanel
    /// and SkillTreeWindow stay as the fallback (--ui-book off). Modal like the other windows (hero frozen, Esc closes, offline pause).
    /// Layout: 1280 x 720 design units (spec 3.x), the frame scaled uniformly to fit the canvas. Partial: .Build (layers), .Spreads.
    /// </summary>
    public sealed partial class StarJournal : MonoBehaviour
    {
        public const float FrameW = 1280f, FrameH = 720f;
        /// <summary>The journal replaces the bag / skill windows. --ui-book off brings the old windows back.</summary>
        public static bool Enabled = System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "--ui-book") < 0
            || ArgValue("--ui-book") != "off";

        static StarJournal instance;
        RectTransform overlay, frame, pagesHost, fxHost, topHost;
        CanvasGroup pagesGroup;
        JournalTab tab = JournalTab.Bag;
        StarJournalTabs tabs;
        IJournalTurn flip; // StarJournalFlip (sideways curl, compass / old books) or StarJournalSheetFlip (flip-up sheet, explorer)
        HeroPortraitView heroView;

        public static bool IsOpen { get { return instance != null && instance.overlay.gameObject.activeSelf; } }
        public static bool Flipping { get { return instance != null && instance.flip != null && instance.flip.Running; } }
        public static JournalTab Tab { get { return instance != null ? instance.tab : JournalTab.Bag; } }
        public static bool IsOpenOn(JournalTab t) { return IsOpen && instance.flip.Target == t; }
        internal static StarJournal Instance { get { return instance; } }
        internal HeroPortraitView HeroView { get { return heroView; } }
        internal RectTransform Top { get { return topHost; } }
        internal RectTransform Frame { get { return frame; } }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Register() { UiWindows.RegisterModal(() => IsOpen, Close); }

        static string ArgValue(string flag)
        {
            string[] a = System.Environment.GetCommandLineArgs();
            int i = System.Array.IndexOf(a, flag);
            return i >= 0 && i + 1 < a.Length ? a[i + 1].ToLowerInvariant() : null;
        }

        /// <summary>Opens the book on `t`, or turns to it when the book is already open.</summary>
        public static void Open(JournalTab t)
        {
            if (RpgSession.Player == null || GameSession.Hero == null) return;
            Transform root = UiScreens.Root;
            if (root == null) return;
            if (instance == null)
            {
                var go = new GameObject("StarJournal");
                go.transform.SetParent(root, false);
                instance = go.AddComponent<StarJournal>();
                instance.Build(UiKit.Canvas(root).transform);
            }
            if (IsOpen)
            {
                if (instance.phase == AnimPhase.Closing) instance.FinishClose(); // reopened while the book was closing: start over
                else { instance.SnapOpen(); instance.TurnTo(t); return; }
            }
            instance.overlay.gameObject.SetActive(true);
            instance.overlay.SetAsLastSibling();
            instance.Spread(t, true).EnterChapter(); // a fresh opening: the chapter's default sub-page (B = straight to the Bag grid)
            instance.ShowOnly(t);
            instance.HideHud();
            GameClock.Paused = NetMode.UsesLocalTimeBending;
            instance.BeginOpenAnim();
        }

        /// <summary>Closes with the cover animation (X, Esc, the HUD key). Pages that open another window use CloseNow.</summary>
        public static void Close()
        {
            if (instance == null || !IsOpen) return;
            instance.RequestClose(false);
        }

        /// <summary>Closes at once, no animation (a page hands the screen to another window).</summary>
        public static void CloseNow()
        {
            if (instance == null || !IsOpen) return;
            instance.RequestClose(true);
        }

        /// <summary>Hides the book for good: spreads, HUD, game clock (the end of Close / CloseNow).</summary>
        void FinishClose()
        {
            ResetAnim();
            flip.Stop();
            foreach (StarJournalSpread s in spreads) if (s != null) s.OnHidden();
            overlay.gameObject.SetActive(false);
            ShowHud();
            heroView.Stop();
            GameClock.Paused = false;
            if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(null);
        }

        /// <summary>Toggle for a HUD key: closes when the book already shows `t`, else opens / turns to it.</summary>
        public static void Toggle(JournalTab t) { if (IsOpenOn(t)) Close(); else Open(t); }

        /// <summary>Online: a new server state arrived.</summary>
        public static void RefreshIfOpen() { if (IsOpen) instance.RefreshVisible(); }

        void OnDestroy()
        {
            if (instance != this) return;
            ShowHud();
            instance = null;
            GameClock.Paused = false;
        }

        void Update()
        {
            if (music != null) StarJournalMusicSfx.Tick(Time.unscaledDeltaTime); // 25 ms fades also run while the book closes
            if (!IsOpen) return;
            if (RpgSession.Player == null || GameSession.Hero == null) { CloseNow(); return; }
            Fit();
            heroView.Tick(Time.unscaledDeltaTime);
            AnimTick(Mathf.Min(Time.unscaledDeltaTime, 0.05f)); // a long first frame must not skip the cover animation
            flip.Tick(Time.unscaledDeltaTime);
            bool still = phase == AnimPhase.None;
            pagesGroup.blocksRaycasts = !flip.Running && still;
            if (bookGroup != null) bookGroup.blocksRaycasts = still;
            StarJournalSpread s = Spread(tab);
            if (!flip.Running && still && s != null) s.Tick();
        }

        void Fit()
        {
            Rect r = overlay.rect;
            float scale = Mathf.Min(r.width / FrameW, r.height / FrameH);
            frame.localScale = Vector3.one * Mathf.Max(0.1f, scale);
        }

        /// <summary>Changes page: one sheet turns (none when it is already the page).</summary>
        void TurnTo(JournalTab t)
        {
            if (t == flip.Target) return;
            SnapOpen();
            flip.Begin(t);
        }

        /// <summary>Shows spread `t` flat with no animation (opening the book, the end of a turn).</summary>
        internal void ShowOnly(JournalTab t)
        {
            tab = t;
            for (int i = 0; i < spreads.Length; i++)
                if (spreads[i] != null && i != (int)t) { spreads[i].SetVisible(false, false); spreads[i].OnHidden(); }
            StarJournalSpread s = Spread(t, true);
            s.SetVisible(true, true);
            s.OnShown();
            s.Refresh();
            if (tabs != null) tabs.Select(t, true); // the music box has no StarJournalTabs: its Settle presses the key
            flip.Settle(t);
            ShowSubBar(s);
        }

        RawImage heroFirst;

        /// <summary>Shows the hero portrait in `img` (Bag and Profile pages share one live render).</summary>
        internal void BindHero(RawImage img)
        {
            if (heroFirst == null) { heroView.Init(img); heroFirst = img; return; }
            img.texture = heroFirst.texture;
            img.material = heroFirst.material;
        }

        void RefreshVisible()
        {
            for (int i = 0; i < spreads.Length; i++) if (spreads[i] != null && spreads[i].Visible) spreads[i].Refresh();
        }
    }
}
