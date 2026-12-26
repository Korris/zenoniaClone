using UnityEngine;
using UnityEngine.UI;
using ZenoniaProto.Rpg;
using U = ZenoniaProto.StarJournalUi;

namespace ZenoniaProto
{
    /// <summary>
    /// Bag chapter of the Star Journal (mockup 2 + spec 3.4): left page Equipment (hero, 8 worn slots, item card), right page Bag
    /// (count, Sort, 6 filters in 2 rows, 7 x 5 paged grid: supplies first then the 50 bag slots, gold + Star Gem). Same data and actions as
    /// InventoryPanel: BagModel lists / selects, BagActions equips, uses, enhances, discards, tidies (online the server decides and its reply
    /// redraws). Partial: .Equip (left page), .Grid (right page), .Card (the item card). A second tap within 0.35 s activates.
    /// </summary>
    public sealed partial class StarJournalBagSpread : StarJournalSpread
    {
        const float DoubleTapSeconds = 0.35f, MessageSeconds = 2.2f, ConfirmSeconds = 2.5f;
        const int WornTapBase = 1000;

        readonly BagModel model = new BagModel { PageSize = GridCols * GridRows, ListCoin = false, ListEmptySupplies = false };
        Text message;
        Image toast;
        float messageUntil, lastTapTime, confirmUntil;
        int lastTap = -1, signature;
        bool confirmDiscard;

        public override int FirstPage { get { return 3; } }
        public override int DefaultSub { get { return 1; } } // B opens straight on the Bag grid
        static readonly string[] SubCaptions = { "Equipment", "Bag" };
        public override string[] SubNames { get { return SubCaptions; } }

        /// <summary>Portrait notebook: the item card follows the page that shows.</summary>
        protected override void OnSubShown(int sub) { PlaceCard(sub == 1); }

        protected override void Build(RectTransform left, RectTransform right)
        {
            if (AstralJournalArt.MusicBox) { BuildMusic(left, right); return; } // Celestial Music Box: StarJournalBagSpread.MusicBox.cs
            BuildEquip(left);
            BuildGrid(right);
            bool ex = AstralJournalArt.Explorer;
            toast = U.Img(right, "Toast", ex ? 611f : 640f, ex ? FootY + 2f : 498f, ex ? 420f : 374f, 30f, "pill-count", false); // over the grid's foot, only while a message shows
            message = U.Txt(toast.transform, "Message", 8f, 0f, (ex ? 420f : 374f) - 16f, 30f, "", 15, U.Extra, TextAnchor.MiddleCenter, RoSoftTheme.ExtraBold);
            U.Fit(message, 11, 15);
            toast.gameObject.SetActive(false);
        }

        public override void OnHidden()
        {
            confirmDiscard = false;
            CloseSort();
            message.text = "";
            toast.gameObject.SetActive(false);
        }

        public override void Tick()
        {
            if (message.text.Length > 0 && Time.unscaledTime > messageUntil) { message.text = ""; toast.gameObject.SetActive(false); }
            if (confirmDiscard && Time.unscaledTime > confirmUntil) { confirmDiscard = false; Refresh(); }
            PlayerState p = RpgSession.Player;
            if (p != null && Signature(p) != signature) Refresh();
            int dx = (InputAdapter.Pressed(GameKey.Right) ? 1 : 0) - (InputAdapter.Pressed(GameKey.Left) ? 1 : 0);
            int dy = (InputAdapter.Pressed(GameKey.Down) ? 1 : 0) - (InputAdapter.Pressed(GameKey.Up) ? 1 : 0);
            if (dx != 0 || dy != 0) { Navigate(dx, dy); Refresh(); }
            if (InputAdapter.Pressed(GameKey.Attack)) Activate();
        }

        /// <summary>Everything the pages show, so server pushes and outside changes redraw them.</summary>
        static int Signature(PlayerState p)
        {
            int h = p.Gold * 7 + p.Level + p.Inventory.Count * 131 + p.UpgradeStone * 17 + p.HpPotions * 3 + p.MpPotions * 5 + p.HpPotionsMedium * 11 + p.MpPotionsMedium * 13 + p.HpPotionsLarge * 19 + p.MpPotionsLarge * 23;
            foreach (Item i in p.Inventory) h = h * 31 + (i.uid != null ? i.uid.GetHashCode() : 0) + i.enhance;
            foreach (string s in Slots.All) { Item e = p.GetEquipped(s); h = h * 37 + (e != null && e.uid != null ? e.uid.GetHashCode() + e.enhance : 1); }
            return h + (p.Account != null ? p.Account.crystals * 41 : 0);
        }

        public override void Refresh()
        {
            PlayerState p = RpgSession.Player;
            HeroController hero = GameSession.Hero;
            if (p == null || hero == null) return;
            signature = Signature(p);
            model.Rebuild(p);
            RefreshEquip(p, hero);
            RefreshGrid(p);
            RefreshCard(p);
            if (AstralJournalArt.MusicBox) RefreshMusic(p);
        }

        // ---- input ----

        bool DoubleTap(int index)
        {
            bool same = index == lastTap && Time.unscaledTime - lastTapTime < DoubleTapSeconds;
            lastTap = index;
            lastTapTime = Time.unscaledTime;
            confirmDiscard = false;
            CloseSort();
            return same;
        }

        void OnCell(int pageCell)
        {
            int cell = model.Page * model.PageSize + pageCell;
            bool twice = DoubleTap(cell);
            model.Worn = -1;
            model.Cell = cell;
            if (twice) Activate(); else { StarJournal.UiCue("item"); Refresh(); }
        }

        void OnWorn(int slotIndex)
        {
            if (Slots.All[slotIndex] == Slots.Pet) { StarJournal.Open(JournalTab.Pet); return; }
            bool twice = DoubleTap(WornTapBase + slotIndex);
            model.Worn = slotIndex;
            model.SetFilter(BagModel.FilterOf(Slots.All[slotIndex]));
            if (twice) Activate(); else { StarJournal.UiCue("item"); Refresh(); }
        }

        /// <summary>Arrows: in the grid move the selection (pages follow); Left from the first column goes to the worn slots.</summary>
        void Navigate(int dx, int dy)
        {
            confirmDiscard = false;
            if (model.Worn >= 0)
            {
                if (dx > 0) { model.Worn = -1; model.Cell = model.Page * model.PageSize; return; }
                int i = System.Array.IndexOf(WornOrder, Slots.All[model.Worn]);
                model.Worn = Slots.Index(WornOrder[(i + dy + WornOrder.Length) % WornOrder.Length]);
                return;
            }
            if (dx < 0 && model.Cell % GridCols == 0) { model.Worn = Slots.Index(WornOrder[0]); return; }
            model.SelectCell(Mathf.Clamp(model.Cell + dx + dy * GridCols, 0, Mathf.Max(0, model.CellCount - 1)));
        }

        // ---- actions (BagActions does the work) ----

        /// <summary>Use a potion, equip a bag item, unequip a worn one.</summary>
        void Activate()
        {
            PlayerState p = RpgSession.Player;
            if (p == null) return;
            BagSupply kind;
            bool worn = model.Worn >= 0;
            if (!worn && model.SupplyAt(model.Cell, out kind))
            {
                if (BagModel.IsPotion(kind))
                {
                    BagResult used = BagActions.UsePotion(p, kind);
                    StarJournal.UiCue(used.Ok ? "confirm" : "invalid");
                    Show(used);
                }
                else Refresh();
                return;
            }
            Item item = model.Selected(p);
            if (item == null) return;
            BagResult r = worn ? BagActions.Unequip(p, item) : BagActions.Equip(p, item);
            StarJournal.UiCue(!r.Ok ? "invalid" : worn ? "item" : "equip");
            if (r.Ok && !worn) model.Worn = Mathf.Max(0, Slots.Index(item.slot));
            Show(r);
        }

        void Enhance()
        {
            PlayerState p = RpgSession.Player;
            Show(BagActions.Enhance(p, p != null ? model.Selected(p) : null));
        }

        /// <summary>First tap arms (the button turns red, "Discard this item?"), a second within 2.5 s discards.</summary>
        void Discard()
        {
            PlayerState p = RpgSession.Player;
            Item item = p != null ? model.Selected(p) : null;
            if (item == null || model.Worn >= 0) return;
            if (!confirmDiscard) { confirmDiscard = true; confirmUntil = Time.unscaledTime + ConfirmSeconds; Flash("Discard this item? Tap again."); Refresh(); return; }
            confirmDiscard = false;
            Show(BagActions.Discard(p, item));
        }

        void Show(BagResult r)
        {
            if (r.Message != null) Flash(r.Message);
            if (!r.Pending) Refresh();
        }

        void Flash(string text)
        {
            message.text = text;
            toast.gameObject.SetActive(true);
            toast.transform.SetAsLastSibling();
            messageUntil = Time.unscaledTime + MessageSeconds;
        }
    }
}
