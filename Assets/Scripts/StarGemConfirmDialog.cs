using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using ZenoniaProto.Net;
using ZenoniaProto.Rpg;
using W = ZenoniaProto.InventoryRoWidgets;

namespace ZenoniaProto
{
    /// <summary>
    /// "Purchase Confirm" for a Star Gem mount (Star Gem phase 03, approved mockup docs/reference/ui/star-gem-shop/fantasy/star-gem-fantasy-4-confirm-dialog-enough-vs-not-enough.png).
    /// Enough: Balance / Cost -N / Remaining (mint row), the restriction list, Cancel + Purchase. Not enough: Balance / Cost / Missing Star Gems (pink row),
    /// the coral "Not enough Star Gems!" box, a shorter list, Cancel + Top Up (opens the Star Gem Center; closing it comes back here, never buys by itself).
    /// Purchase sends the same InvOp GemShopBuy as before (the server re-checks balance and ownership); while it is in flight the button greys out and
    /// further taps are ignored, until the mount shows as owned (done, dialog closes) or 8 s pass (the refusal toast came instead). One dialog at a time.
    /// The view is redrawn from the live balance every frame it changes (.Layout builds both states).
    /// </summary>
    public sealed partial class StarGemConfirmDialog : MonoBehaviour
    {
        const float WinW = 470f, WinH = 456f, FlightSeconds = 8f;
        static StarGemConfirmDialog instance;
        static bool registered;

        RectTransform overlay, window;
        MountDef mount;
        float flightUntil;
        int shownGems = -1;
        bool shownFlight;

        public static bool IsOpen { get { return instance != null && instance.overlay.gameObject.activeSelf; } }
        static bool InFlight { get { return instance != null && Time.unscaledTime < instance.flightUntil; } }

        /// <summary>Asks before buying `m` (a Star Gem mount) for the local hero.</summary>
        public static void Show(MountDef m)
        {
            if (m == null || RpgSession.Player == null) return;
            if (instance == null)
            {
                var go = new GameObject("StarGemConfirmDialog");
                go.transform.SetParent(UiScreens.Root, false);
                instance = go.AddComponent<StarGemConfirmDialog>();
                instance.Build(UiKit.Canvas(UiScreens.Root).transform);
            }
            if (!registered) { registered = true; UiWindows.RegisterModal(() => IsOpen, Close); }
            if (instance.mount != m) instance.flightUntil = 0f;
            instance.mount = m;
            instance.overlay.gameObject.SetActive(true);
            instance.overlay.SetAsLastSibling();
            FitToCanvas(instance.overlay, instance.window);
            instance.shownGems = -1;
            instance.Refresh();
        }

        public static void Close()
        {
            if (!IsOpen) return;
            instance.overlay.gameObject.SetActive(false);
            if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(null);
        }

        void OnDestroy() { if (instance == this) instance = null; }

        static void FitToCanvas(RectTransform overlay, RectTransform window)
        {
            Rect r = overlay.rect;
            float s = Mathf.Min(1f, (r.width - 24f) / WinW, (r.height - 24f) / (WinH + 20f));
            window.localScale = new Vector3(s, s, 1f);
        }

        void Update()
        {
            if (!IsOpen) return;
            PlayerState p = RpgSession.Player;
            if (p == null) { Close(); return; }
            if (mount != null && p.OwnsMount(mount.Id)) { flightUntil = 0f; Close(); return; } // bought (the zone's toast says so)
            Refresh();
        }

        void Refresh()
        {
            PlayerState p = RpgSession.Player;
            int gems = StarGemUi.Gems(p);
            bool flight = InFlight;
            if (gems == shownGems && flight == shownFlight) return;
            shownGems = gems; shownFlight = flight;
            Fill(p, gems, flight);
        }

        void Confirm()
        {
            PlayerState p = RpgSession.Player;
            if (p == null || mount == null || InFlight) return; // double taps while the purchase is in flight do nothing
            if (NetMode.IsOffline) { RpgHud.Toast("Star Gem works online only", new Color(1f, 0.7f, 0.5f)); return; }
            if (StarGemUi.Gems(p) < mount.Price) { shownGems = -1; Refresh(); return; } // the balance fell meanwhile: show the not-enough state
            flightUntil = Time.unscaledTime + FlightSeconds;
            PetActions.Send(InvOp.GemShopBuy, (byte)MountRules.IndexOf(mount.Id)); // the client sends the mount, never a price; server-api charges
            Refresh();
        }

        void TopUp()
        {
            MountDef m = mount;
            Close();
            StarGemCenterWindow.Open(() => { if (MountShopWindow.IsOpen) Show(m); }); // back to this dialog after the Center, no automatic purchase
        }

        /// <summary>Capture hooks: the buttons as a tap presses them.</summary>
        internal static void TestPress(string button)
        {
            if (!IsOpen) return;
            if (button == "confirm") instance.Confirm(); else if (button == "topup") instance.TopUp(); else Close();
        }
    }
}
