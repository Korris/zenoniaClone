using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using ZenoniaProto.Rpg;
using W = ZenoniaProto.InventoryRoWidgets;

namespace ZenoniaProto
{
    /// <summary>
    /// "Star Gem Center" (Star Gem phase 03, approved mockup docs/reference/ui/star-gem-shop/fantasy/star-gem-fantasy-3-star-gem-center-top-up-packs.png):
    /// header (star badge, title, help, gold + Star Gem pills, close), the "Top-Up Star Gems" banner, the 5 pack cards (.Packs) and the restriction box with the
    /// first-purchase notes. No History tab (user 06/12). Opened from the HUD gem pill / "+", the Mount Shop gem pill and the "Top Up" button of the
    /// not-enough confirm dialog (that one passes `onClose`: closing the Center returns to the dialog, it never buys by itself). Online only.
    /// Positions are measured on the 1672 x 941 mockup (frame 22..1650 x 22..925) and mapped by X / Y / D, like MountShopWindow.
    /// </summary>
    public sealed partial class StarGemCenterWindow : MonoBehaviour
    {
        const float S = 0.7f, OX = 22f, OY = 22f, WinW = 1140f, WinH = 632f;
        static StarGemCenterWindow instance;
        static bool registered;

        RectTransform overlay, window;
        StarGemUi.Pill goldPill, gemPill;
        Action onClose;
        int shownGold = -1, shownGems = -1, shownFlags = -1;

        static float X(float mx) { return (mx - OX) * S; }
        static float Y(float my) { return (my - OY) * S; }
        static float D(float len) { return len * S; }

        public static bool IsOpen { get { return instance != null && instance.overlay.gameObject.activeSelf; } }

        /// <summary>Opens the Center over everything (also over the Mount Shop). `closed` runs once when it closes.</summary>
        public static void Open(Action closed = null)
        {
            if (RpgSession.Player == null) return;
            if (instance == null)
            {
                var go = new GameObject("StarGemCenterWindow");
                go.transform.SetParent(UiScreens.Root, false);
                instance = go.AddComponent<StarGemCenterWindow>();
                instance.Build(UiKit.Canvas(UiScreens.Root).transform);
            }
            if (!registered) { registered = true; UiWindows.RegisterModal(() => IsOpen, Close); }
            instance.onClose = closed;
            instance.overlay.gameObject.SetActive(true);
            instance.overlay.SetAsLastSibling();
            instance.FitToCanvas();
            instance.shownGold = instance.shownGems = instance.shownFlags = -1;
            instance.Refresh();
        }

        public static void Close()
        {
            if (!IsOpen) return;
            instance.overlay.gameObject.SetActive(false);
            if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(null);
            Action c = instance.onClose;
            instance.onClose = null;
            if (c != null) c();
        }

        void OnDestroy() { if (instance == this) instance = null; }

        void Build(Transform canvas)
        {
            overlay = UiKit.Fill(canvas, "StarGemCenterOverlay");
            UiKit.Panel(overlay, new Color(0.16f, 0.22f, 0.3f, 0.3f), true); // stops taps reaching the game / the shop behind
            window = UiWinKit.Anchored(overlay, "Window", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), 0f, 0f, WinW, WinH);
            W.Img(window, "Frame", 0f, 0f, WinW, WinH, "bag-window", true).color = RoSoftTheme.Hex("#EEF4FF");
            StarGemUi.Header(window, X(38f), Y(4f), D(510f), D(106f), "star-gem-center-badge", "Star Gem Center", 28);
            W.Clickable(W.Img(window, "Help", X(552f), Y(26f), D(52f), D(52f), "gacha-help", true), () => RpgHud.Toast(HelpText, new Color(0.7f, 1f, 0.7f)));
            goldPill = StarGemUi.CurrencyPill(window, "GoldPill", X(910f), Y(24f), D(288f), D(58f), false, false, null, 19);
            gemPill = StarGemUi.CurrencyPill(window, "GemPill", X(1228f), Y(24f), D(318f), D(58f), true, true, null, 19);
            W.Clickable(W.Img(window, "Close", X(1572f), Y(14f), D(76f), D(76f), "bag-close", true), Close);
            BuildBanner();
            BuildPacks();
            BuildFooter();
            overlay.gameObject.SetActive(false);
        }

        const string HelpText = "Star Gems are bought with real money and spent on Legendary mounts and special items. Each pack doubles its base gems the first time you buy it.";

        /// <summary>The blue banner: title + two lines on the left, the treasure chest art on the right (clipped by the banner like the mockup).</summary>
        void BuildBanner()
        {
            float bx = X(40f), by = Y(112f), bw = D(1592f), bh = D(160f);
            Image bg = W.Img(window, "Banner", bx, by, bw, bh, "star-gem-banner-bg");
            bg.gameObject.AddComponent<RectMask2D>();
            float artH = bh - 4f, artW = artH * 3f;
            W.Img(bg.transform, "Art", bw - artW - 30f, 4f, artW, artH, "star-gem-banner-art");
            Text title = W.Txt(bg.transform, "Title", D(80f), D(10f), 520f, D(70f), "Top-Up Star Gems", 30, Color.white);
            RoHud.Heavy(title, 1f);
            StarGemUi.ButtonRim(title, new Color(0.08f, 0.25f, 0.55f, 0.65f));
            Text sub = W.Txt(bg.transform, "Sub", D(80f), D(80f), 520f, D(66f), "Top up to get Star Gems and use them to purchase\nspecial mounts and exclusive items!", 16, Color.white);
            sub.lineSpacing = 0.95f;
            StarGemUi.ButtonRim(sub, new Color(0.08f, 0.25f, 0.55f, 0.55f));
        }

        /// <summary>Restriction box (two pairs of lines) + the x2 notes right of the divider.</summary>
        void BuildFooter()
        {
            float fx = X(40f), fy = Y(784f), fw = D(1592f), fh = D(112f), split = D(820f);
            RectTransform box = W.Img(window, "Footer", fx, fy, fw, fh, "bag-section").rectTransform;
            StarGemUi.RestrictionBox(box, 0f, 0f, split, fh, 2, 26f, 15).GetComponent<Image>().enabled = false; // the footer is the box
            W.Img(box, "Divider", split, 12f, 2f, fh - 24f, null).color = new Color(0.62f, 0.72f, 0.86f, 0.8f);
            W.Img(box, "X2", split + 24f, (fh - 56f) * 0.5f, 68f, 56f, "star-gem-x2");
            Text x2 = W.Txt(box, "X2Text", split + 24f + 42f, (fh - 56f) * 0.5f + 33f, 24f, 18f, "x2", 13, Color.white, TextAnchor.MiddleCenter);
            RoHud.Heavy(x2, 1f);
            Text notes = W.Txt(box, "Notes", split + 108f, 6f, fw - split - 120f, fh - 12f,
                "• The First Purchase x2 applies once per pack\n   (only the base amount is doubled).\n• Regular bonuses do not stack with the first-purchase bonus.", 14, W.Ink);
            notes.horizontalOverflow = HorizontalWrapMode.Wrap;
            notes.lineSpacing = 0.95f;
        }

        /// <summary>Keeps the window inside the canvas with a small margin on any screen shape.</summary>
        void FitToCanvas()
        {
            Rect r = overlay.rect;
            float s = Mathf.Min(1f, (r.width - 24f) / WinW, (r.height - 24f) / (WinH + 10f));
            window.localScale = new Vector3(s, s, 1f);
            window.anchoredPosition = new Vector2(0f, -5f * s);
        }

        void Update() { if (IsOpen) Refresh(); }

        void Refresh()
        {
            PlayerState p = RpgSession.Player;
            if (p == null) { Close(); return; }
            if (p.Gold != shownGold) { shownGold = p.Gold; goldPill.Value.text = StarGemPacks.Number(p.Gold) + " G"; }
            int g = StarGemUi.Gems(p);
            if (g != shownGems) { shownGems = g; gemPill.Value.text = StarGemPacks.Number(g); }
            int flags = StarGemPacks.FirstPurchaseUsed.Count + (StarGemPacks.CanPurchase ? 100 : 0);
            if (flags != shownFlags) { shownFlags = flags; RefreshPacks(); }
        }
    }
}
