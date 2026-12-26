using System.Globalization;
using UnityEngine;
using UnityEngine.UI;
using ZenoniaProto.Rpg;
using U = ZenoniaProto.StarJournalUi;

namespace ZenoniaProto
{
    /// <summary>
    /// Right page "Bag" (spec 3.4 C): heading, capacity pill (bag items / 50), Sort (display orders + Tidy Bag in a paper card),
    /// 6 filter chips in 2 rows of 3, the 7 x 5 grid (56-unit cells, 60 step; supplies first, then the bag; pages of 35 with arrows and
    /// "1 / 2"), gold and Star Gem pills, and a short message toast over the grid's foot.
    /// </summary>
    public sealed partial class StarJournalBagSpread
    {
        const int GridCols = 7, GridRows = 5;
        // Two-page books: the old right-page numbers. Portrait notebook (explorer): the Bag sub-page is its own tighter layout, 444 units wide from x 607 (the Right root's original
        // coordinates): [capacity .. Sort] row, 2 rows of filter chips, the 7 x 5 grid (50 / 54), [pager + gold + Star Gems] row, then the item card (BagCardY).
        // (No shared `Ex` field: static initialisers of a partial class run in no fixed file order.)
        static readonly float GridX = AstralJournalArt.Explorer ? 642f : 619f, GridY = AstralJournalArt.Explorer ? 178f : 232f,
            Cell = AstralJournalArt.Explorer ? 50f : 56f, Step = AstralJournalArt.Explorer ? 54f : 60f,
            ChipX = AstralJournalArt.Explorer ? 610f : 621f, ChipW = AstralJournalArt.Explorer ? 142f : 133f, ChipH = AstralJournalArt.Explorer ? 33f : 34f, ChipGap = 6f;
        const float BagPageX = 607f, BagPageW = 444f, BagCardY = 490f, FootY = 450f;
        static readonly BagFilter[] Filters = { BagFilter.All, BagFilter.WeaponGroup, BagFilter.ArmorGroup, BagFilter.Accessory, BagFilter.Consumable, BagFilter.Material };
        static readonly string[] FilterNames = { "All", "Weapon", "Armor", "Accessory", "Consumable", "Material" };
        static readonly BagSort[] Sorts = { BagSort.BagOrder, BagSort.Rarity, BagSort.Level, BagSort.Type };
        static readonly string[] SortNames = { "Bag Order", "Rarity", "Level", "Type", "Tidy Bag" };

        readonly StarJournalCell[] cells = new StarJournalCell[GridCols * GridRows];
        readonly Image[] chips = new Image[6];
        readonly Text[] chipLabels = new Text[6];
        readonly Image[] sortRows = new Image[5];
        Text capacity, pageLabel, gold, gems;
        RectTransform sortCard, pager;

        void BuildGrid(RectTransform right)
        {
            bool ex = AstralJournalArt.Explorer;
            if (!ex) StarJournalDecor.Heading(right, "Bag", 643f, 77f, 158f, 60f, 52); // portrait: the sub-page chip already says "Bag"
            Image cap = U.Img(right, "Capacity", ex ? 611f : 818f, ex ? 61f : 98f, 96f, ex ? 34f : 36f, "pill-count", false);
            capacity = U.Txt(cap.transform, "Text", 0f, 0f, 96f, ex ? 34f : 36f, "", 19, U.Text, TextAnchor.MiddleCenter, RoSoftTheme.ExtraBold);
            Image sort = U.Img(right, "Sort", ex ? 952f : 924f, ex ? 59f : 95f, 95f, ex ? 37f : 41f, "btn-sort", true);
            U.Img(sort.transform, "Icon", 12f, 10f, 20f, 21f, "icon-sort");
            Text st = U.OnButton(sort.transform, "Sort", 19);
            st.rectTransform.offsetMin = new Vector2(30f, 0f);
            U.Clickable(sort, ToggleSort);
            for (int i = 0; i < Filters.Length; i++)
            {
                int f = i;
                chips[i] = U.Img(right, "Chip" + FilterNames[i], ChipX + (i % 3) * (ChipW + ChipGap), (ex ? 100f : 150f) + (i / 3) * (ex ? 37f : 39f), ChipW, ChipH, "chip", true);
                chipLabels[i] = U.Txt(chips[i].transform, "Label", 0f, 0f, ChipW, ChipH, FilterNames[i], 17, U.Text, TextAnchor.MiddleCenter, RoSoftTheme.ExtraBold);
                U.Clickable(chips[i], () => PickFilter(Filters[f]));
            }
            for (int i = 0; i < cells.Length; i++)
            {
                int c = i;
                cells[i] = new StarJournalCell(right, "Cell" + i, GridX + (i % GridCols) * Step, GridY + (i / GridCols) * Step, Cell, Cell, "slot-item", () => OnCell(c));
            }
            float pillW = ex ? 70f : 100f, pagerW = ex ? 148f : 190f;
            pager = UiKit.Rect(right, "Pager", ex ? 611f : 735f, ex ? FootY : 534f, pagerW, 33f);
            U.Clickable(U.Img(pager, "Prev", 0f, 0f, 33f, 33f, "arrow-left", true), () => TurnBagPage(-1));
            Image pill = U.Img(pager, "Pill", ex ? 39f : 45f, 0f, pillW, 33f, "pill-count", false);
            pageLabel = U.Txt(pill.transform, "Text", 0f, 0f, pillW, 33f, "", 18, U.Text, TextAnchor.MiddleCenter, RoSoftTheme.ExtraBold);
            U.Clickable(U.Img(pager, "Next", pagerW - 33f, 0f, 33f, 33f, "arrow-right", true), () => TurnBagPage(1));
            gold = Currency(right, "Gold", ex ? 767f : 670f, "coin");
            gems = Currency(right, "Gems", ex ? 905f : 838f, "star-gem");
            BuildSortCard(right);
        }

        static Text Currency(RectTransform right, string name, float x, string icon)
        {
            bool ex = AstralJournalArt.Explorer;
            float w = ex ? 132f : 154f, h = ex ? 33f : 34f;
            Image pill = U.Img(right, name, x, ex ? FootY : 570f, w, h, "pill-currency", false);
            U.Img(pill.transform, "Icon", -4f, -4f, 42f, 42f, icon);
            Text value = U.Txt(pill.transform, "Value", 40f, 0f, w - 50f, h, "", 20, U.Text, TextAnchor.MiddleCenter, RoSoftTheme.ExtraBold);
            if (ex) U.Fit(value, 12, 20); // 132 wide: a seven-digit amount shrinks instead of spilling
            return value;
        }

        void BuildSortCard(RectTransform right)
        {
            sortCard = U.Img(right, "SortCard", AstralJournalArt.Explorer ? 833f : 808f, AstralJournalArt.Explorer ? 98f : 142f, 216f, 218f, "card-dropdown", true, 0.5f).rectTransform;
            for (int i = 0; i < SortNames.Length; i++)
            {
                int row = i;
                sortRows[i] = U.Img(sortCard, "Row" + i, 12f, 12f + i * 39f, 192f, 36f, "chip", true);
                U.Txt(sortRows[i].transform, "Label", 0f, 0f, 192f, 36f, SortNames[i], 17, U.Text, TextAnchor.MiddleCenter, RoSoftTheme.ExtraBold);
                U.Clickable(sortRows[i], () => PickSort(row));
            }
            sortCard.gameObject.SetActive(false);
        }

        void ToggleSort() { sortCard.gameObject.SetActive(!sortCard.gameObject.activeSelf); sortCard.SetAsLastSibling(); }

        void CloseSort() { if (sortCard != null) sortCard.gameObject.SetActive(false); }

        /// <summary>A display order (the bag itself is untouched), or Tidy Bag (BagActions.TidyBag: the server reorders online).</summary>
        void PickSort(int row)
        {
            CloseSort();
            PlayerState p = RpgSession.Player;
            if (p == null) return;
            lastTap = -1;
            if (row < Sorts.Length) { model.Sort = Sorts[row]; Refresh(); return; }
            model.Sort = BagSort.BagOrder;
            if (!BagActions.TidyBag(model, p).Pending) Refresh();
        }

        void PickFilter(BagFilter f)
        {
            CloseSort();
            if (model.SetFilter(f)) confirmDiscard = false;
            model.Worn = -1;
            lastTap = -1;
            Refresh();
        }

        /// <summary>Bag page arrows (the book itself does not turn, spec: only the grid changes).</summary>
        void TurnBagPage(int by)
        {
            CloseSort();
            model.TurnPage(by);
            Refresh();
        }

        void RefreshGrid(PlayerState p)
        {
            capacity.text = p.Inventory.Count + " / " + PlayerState.InventorySize;
            for (int i = 0; i < Filters.Length; i++)
            {
                bool on = model.Filter == Filters[i];
                StarJournalArt.Set(chips[i], on ? "chip-selected" : "chip");
                chipLabels[i].color = on ? U.ButtonText : U.Text;
                Outline o = chipLabels[i].GetComponent<Outline>() ?? chipLabels[i].gameObject.AddComponent<Outline>();
                o.effectColor = U.ButtonRim; o.enabled = on;
            }
            for (int i = 0; i < sortRows.Length; i++) StarJournalArt.Set(sortRows[i], i < Sorts.Length && model.Sort == Sorts[i] ? "chip-selected" : "chip");
            pager.gameObject.SetActive(model.PageCount > 1);
            pageLabel.text = (model.Page + 1) + " / " + model.PageCount;
            gold.text = p.Gold.ToString("N0", CultureInfo.InvariantCulture);
            gems.text = (p.Account != null ? p.Account.crystals : 0).ToString("N0", CultureInfo.InvariantCulture);

            for (int i = 0; i < cells.Length; i++)
            {
                int cell = model.Page * model.PageSize + i;
                StarJournalCell v = cells[i];
                bool selected = model.Worn < 0 && cell == model.Cell;
                BagSupply kind;
                if (model.SupplyAt(cell, out kind))
                {
                    v.SetState(selected, false);
                    v.SetIcon(BagText.SupplySprite(kind), Color.white, 0.8f);
                    ItemEnhanceSlotFx.Show(v.Icon, null);
                    v.SetCount(BagModel.SupplyCount(p, kind).ToString("N0", CultureInfo.InvariantCulture), true);
                    continue;
                }
                Item item = model.ItemAt(cell);
                bool tooLow = item != null && p.CanEquip(item) && !p.MeetsLevel(item);
                v.SetState(selected && item != null, item == null, cell >= model.CellCount);
                Color tint = item == null || p.CanEquip(item) && !tooLow ? Color.white : tooLow ? new Color(0.6f, 0.6f, 0.65f, 0.7f) : new Color(1f, 0.65f, 0.65f, 0.6f);
                v.SetIcon(item != null ? LootSprites.Icon(item) : null, tint, 0.86f);
                ItemEnhanceSlotFx.Show(v.Icon, item);
                int plus = EnhanceStats.Level(item);
                v.SetCount(tooLow ? "<color=#ff8a80>Lv" + EquipLevel.Required(item) + "</color>" : plus > 0 ? "+" + plus : "", false);
            }
        }

        // ---- capture hooks (DebugCapture.Book.cs) ----

        public void TestSelectBagItem(int bagIndex)
        {
            PlayerState p = RpgSession.Player;
            if (p == null) return;
            model.SetFilter(BagFilter.All);
            model.Worn = -1;
            model.Rebuild(p);
            model.SelectCell(model.Cells.FindAll(c => c.IsSupply).Count + bagIndex);
            Refresh();
        }

        public void TestUi(string what)
        {
            if (what == "sort") ToggleSort();
            else if (what == "discard") Discard();
            else if (what.StartsWith("filter:")) PickFilter(Filters[int.Parse(what.Substring(7)) % Filters.Length]);
            else if (what == "page") TurnBagPage(1);
        }
    }
}
