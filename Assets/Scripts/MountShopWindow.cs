using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using ZenoniaProto.Net;
using ZenoniaProto.Rpg;
using W = ZenoniaProto.InventoryRoWidgets;

namespace ZenoniaProto
{
    /// <summary>
    /// "Mount Shop" (06/12/2026; user: "có" to a mount shop with purchase UI, price, currency and saved ownership). Layout = ChatGPT's mockup
    /// docs/reference/mounts/shop-ui/mount-shop-mockup-chatgpt-2.png (chat "Thiết kế pet cưỡi"), RO Soft kit + ChatGPT pieces mount-* (Tools/ui-ro-soft-sheets/mount-shop-a-kit.json).
    /// Opened from HUD More > Mounts (RoHudMenu; ChatGPT's choice). Header: horse badge, title, help, gold, close. Left: Mount Shop / My Mounts pages.
    /// Centre: cards (.Grid). Right: the selected mount, its speed and aura, Purchase / Equip (.Detail). Footer: how to ride.
    /// Rules: ownership is ACCOUNT data (AccountMounts: gold mounts 50,000 G, premium mounts Star Gem, the free boar), the pick is per hero (PlayerState.Mounts). Buying and equipping go
    /// through PetActions.Send like pets (offline = local rules, online = InvOp MountBuy / GemShopBuy / MountPick answered by the zone). Star Gem needs the online server.
    /// Positions are measured on the 1672 x 941 mockup (frame 22..1650 x 22..925) and mapped by X / Y / D.
    /// </summary>
    public sealed partial class MountShopWindow : MonoBehaviour
    {
        const float S = 0.7f, OX = 22f, OY = 22f, WinW = 1140f, WinH = 632f;
        static MountShopWindow instance;
        static bool registered;

        RectTransform overlay, window;
        StarGemUi.Pill goldPill, gemPill;
        Text footText, myMountsLabel;
        Image navShop, navMine;
        bool minePage;
        MountDef selected;
        int shownGold = -1, shownGems = -1, shownState = -1, shownOnline = -1;

        static float X(float mx) { return (mx - OX) * S; }
        static float Y(float my) { return (my - OY) * S; }
        static float D(float len) { return len * S; }

        public static bool IsOpen { get { return instance != null && instance.overlay.gameObject.activeSelf; } }

        public static void Open()
        {
            if (RpgSession.Player == null) return;
            if (instance == null) // first use, or the canvas was rebuilt with the scene
            {
                var go = new GameObject("MountShopWindow");
                go.transform.SetParent(UiScreens.Root, false);
                instance = go.AddComponent<MountShopWindow>();
                instance.Build(UiKit.Canvas(UiScreens.Root).transform);
            }
            if (!registered) { registered = true; UiWindows.RegisterModal(() => IsOpen, Close); } // hero frozen, Esc closes
            instance.overlay.gameObject.SetActive(true);
            instance.overlay.SetAsLastSibling();
            instance.ToastsOnTop();
            instance.FitToCanvas();
            instance.minePage = false;
            instance.selected = RpgSession.Player.PickedMount.IsPremium ? RpgSession.Player.PickedMount : MountRules.Get("leon");
            instance.shownState = -1;
            if (!NetMode.IsOffline) PetActions.Send(InvOp.GemShopBuy, PlayerRpg.RefreshSlot); // re-read the wallet: gems granted while online show up now
            instance.Refresh();
        }

        public static void Close()
        {
            if (!IsOpen) return;
            instance.overlay.gameObject.SetActive(false);
            if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(null);
        }

        void OnDestroy() { if (instance == this) instance = null; }

        /// <summary>Refusals ("Not enough gold ...") show over this window.</summary>
        void ToastsOnTop()
        {
            NotificationToast toasts = FindFirstObjectByType<NotificationToast>();
            if (toasts != null && toasts.transform.parent == overlay.parent) toasts.transform.SetAsLastSibling();
        }

        void Build(Transform canvas)
        {
            overlay = UiKit.Fill(canvas, "MountShopOverlay");
            UiKit.Panel(overlay, new Color(0.16f, 0.22f, 0.3f, 0.22f), true); // stops taps reaching the game
            window = UiWinKit.Anchored(overlay, "Window", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), 0f, 0f, WinW, WinH);
            W.Img(window, "Frame", 0f, 0f, WinW, WinH, "bag-window", true).color = RoSoftTheme.Hex("#EEF4FF"); // the pale ice-blue glass of the in-game windows
            BuildHeader();
            BuildNav();
            BuildGrid();
            BuildDetail();
            BuildFilters();
            // how-to-ride hint under the nav buttons (the mockup's grid panel takes the old footer row)
            W.Img(window, "FootInfo", X(40f), Y(392f), 24f, 24f, "wanted-icon-info");
            footText = W.Txt(window, "Foot", X(40f), Y(430f), D(222f), 150f, "", 13, W.InkSoft, TextAnchor.UpperLeft, false);
            footText.horizontalOverflow = HorizontalWrapMode.Wrap;
            overlay.gameObject.SetActive(false);
        }

        /// <summary>Header (Star Gem phase 03 mockup 2): blue capsule title with the horse badge, help, gold pill, Star Gem pill with the "+" (opens the Star Gem Center), close.</summary>
        void BuildHeader()
        {
            StarGemUi.Header(window, X(30f), Y(4f), D(430f), D(106f), "mount-title-badge", "Mount Shop", 28);
            W.Clickable(W.Img(window, "Help", X(466f), Y(28f), D(52f), D(52f), "gacha-help", true), () => Toast(HelpText, true));
            goldPill = StarGemUi.CurrencyPill(window, "GoldPill", X(918f), Y(24f), D(282f), D(58f), false, false, null, 19);
            gemPill = StarGemUi.CurrencyPill(window, "GemPill", X(1228f), Y(24f), D(316f), D(58f), true, true, StarGemUi.OpenCenter, 19);
            W.Clickable(W.Img(window, "Close", X(1574f), Y(14f), D(76f), D(76f), "bag-close", true), Close);
        }

        /// <summary>The game's gold coin (LootSprites.Coin, the bag / shops coin) on an image.</summary>
        static Image Coin(Image img) { return LootSprites.CoinOn(img); }

        /// <summary>Keeps the whole window (badge included) inside the canvas with a small margin on any screen shape.</summary>
        void FitToCanvas()
        {
            Rect r = ((RectTransform)overlay).rect;
            float s = Mathf.Min(1f, (r.width - 24f) / WinW, (r.height - 24f) / (WinH + 10f));
            window.localScale = new Vector3(s, s, 1f);
            window.anchoredPosition = new Vector2(0f, -5f * s);
        }

        const string HelpText = "Mounts belong to your whole account: buy once, every hero can ride. Galebeak and Stag cost gold, Legendary mounts cost Star Gem (online). Equip one, then press C to ride.";

        /// <summary>Left column: Mount Shop and My Mounts (n / 7), the active one teal (btn-mint), the other ivory; icon + caption, box model padding 12 / gap 10.</summary>
        void BuildNav()
        {
            navShop = NavButton("NavShop", Y(140f), "mount-nav-saddle", "Mount\nShop", () => ShowPage(false), out _);
            navMine = NavButton("NavMine", Y(240f), "mount-nav-horse", "My Mounts", () => ShowPage(true), out myMountsLabel);
        }

        Image NavButton(string name, float y, string icon, string caption, UnityEngine.Events.UnityAction onTap, out Text label)
        {
            float w = D(212f), h = D(88f), pad = 10f, iconS = 38f;
            Image b = W.Img(window, name, X(30f), y, w, h, "btn-ivory", true);
            W.Img(b.transform, "Icon", pad, (h - iconS) * 0.5f - 2f, iconS, iconS, icon);
            label = W.Txt(b.transform, "Caption", pad + iconS + 8f, -2f, w - pad * 2f - iconS - 8f, h, caption, 16, W.Ink);
            label.lineSpacing = 0.9f;
            W.Clickable(b, onTap);
            return b;
        }

        void ShowPage(bool mine)
        {
            minePage = mine;
            shownState = -1;
            Refresh();
        }

        void Toast(string text, bool ok)
        {
            RpgHud.Toast(text, ok ? new Color(0.7f, 1f, 0.7f) : new Color(1f, 0.7f, 0.5f));
            ToastsOnTop();
        }

        void Update() { if (IsOpen) { Refresh(); TickPreview(); } }

        /// <summary>Redraws when gold, ownership, the pick, the page or the selection changed.</summary>
        void Refresh()
        {
            PlayerState p = RpgSession.Player;
            if (p == null) { Close(); return; }
            if (p.Gold != shownGold) { shownGold = p.Gold; goldPill.Value.text = MountShopArt.Gold(p.Gold); }
            AccountState acc = p.Account;
            int gems = acc != null ? acc.Gems : 0;
            if (gems != shownGems) { shownGems = gems; gemPill.Value.text = StarGemPacks.Number(gems); }
            int online = StarGemUi.Online ? 1 : 0;
            if (online != shownOnline) { shownOnline = online; gemPill.SetOnline(online == 1); }
            int ownedCount = 0;
            foreach (MountDef om in MountRules.All) if (p.OwnsMount(om.Id)) ownedCount++;
            int state = (minePage ? 1 : 0) + 2 * MountRules.IndexOf(selected != null ? selected.Id : "") + 32 * MountRules.IndexOf(p.MountPick) + 1024 * ownedCount + (Affordable(p, selected) ? 65536 : 0) + 131072 * filter;
            if (state == shownState) return;
            shownState = state;
            W.SetArt(navShop, minePage ? "btn-ivory" : "btn-mint");
            W.SetArt(navMine, minePage ? "btn-mint" : "btn-ivory");
            int owned = 0;
            foreach (MountDef m in MountRules.All) if (p.OwnsMount(m.Id)) owned++;
            myMountsLabel.text = "My Mounts\n(" + owned + " / " + MountRules.All.Length + ")";
            footText.text = NetMode.IsOffline
                ? "Legendary mounts need the online server.\n\nPress [C] to ride your equipped mount, [Shift+C] to switch."
                : "Mounts are bought once for the whole account.\n\nPress [C] to ride your equipped mount, [Shift+C] to switch.";
            RefreshGrid(p);
            RefreshDetail(p);
        }

        /// <summary>Whether the hero (gold) or the account (Star Gem) can pay for `m` now. Only for the button look: the zone / server-api decide the real purchase.</summary>
        static bool Affordable(PlayerState p, MountDef m)
        {
            if (m == null) return false;
            if (m.Currency == MountCurrency.StarGem) return p.Account != null && p.Account.Gems >= m.Price;
            return p.Gold >= m.Price;
        }

        /// <summary>A card was tapped.</summary>
        void Select(MountDef m)
        {
            selected = m;
            shownState = -1;
            Refresh();
        }
    }
}
