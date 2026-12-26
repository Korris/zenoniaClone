using UnityEngine;
using UnityEngine.UI;
using ZenoniaProto.Rpg;
using U = ZenoniaProto.StarJournalUi;

namespace ZenoniaProto
{
    /// <summary>
    /// Bag & Equipment in the Celestial Music Box (ChatGPT mockup docs/reference/ui/hud-redesign-261223/musicbox/page-02-bag-mockup-chatgpt.png, spec page-02-bag-spec-chatgpt.txt).
    /// Left tray: Equipment heading, the hero on the zodiac ring with the 8 worn slots on both sides (4 + 4), the CP plate and the item card at the foot (name, type, compared stats, Use / Equip
    /// / Unequip with Enhance + Discard). Right tray: Bag heading + Sort + "n / 50", the 6 filter chips in two rows, the 7 x 5 grid, the pager and the gold + Star Gem pills. Same fields and
    /// handlers as the other styles, so RefreshEquip / RefreshGrid / RefreshCard and every action (equip, use, enhance, discard, sort, filter, paging) work unchanged; only the layout is new.
    /// </summary>
    public sealed partial class StarJournalBagSpread
    {
        Text cpPlate;
        static readonly string[] FilterIcons = { "icon-filter-all", "icon-filter-weapon", "icon-filter-armor", "icon-filter-necklace", "icon-filter-consumable", "icon-filter-material" };

        void BuildMusic(RectTransform left, RectTransform right)
        {
            // ---- left tray: Equipment ----
            Heading(left, "Equipment");
            Pic(left, "Zodiac", 379f, 234f, 162f, 162f, "zodiac-character").color = U.Zodiac;
            heroImage = HeroBox(left, "Hero", 460f, 394f, 150f);
            for (int i = 0; i < WornOrder.Length; i++)
            {
                int slot = Slots.Index(WornOrder[i]);
                float x = i < 4 ? 322f : 554f, y = 238f + (i % 4) * 48f;
                worn[slot] = SlotCell(left, "Worn_" + WornOrder[i], x, y, 44f, "slot-equip", () => OnWorn(slot));
            }
            heroName = Tx(left, "HeroName", 400f, 396f, 10f, 10f, "", 10f, Ink, TextAnchor.MiddleCenter); // not in the mockup: kept only because RefreshEquip fills it
            heroLevel = Tx(left, "HeroLevel", 400f, 396f, 10f, 10f, "", 10f, Ink, TextAnchor.MiddleCenter);
            heroName.gameObject.SetActive(false); heroLevel.gameObject.SetActive(false);
            Image cp = Slice(left, "CpPlate", 400f, 406f, 120f, 22f, "e01-14", 0.45f);
            cpPlate = U.OnButton(cp.transform, "", Mathf.RoundToInt(14f / S));
            BuildCardMusic(left);

            // ---- right tray: Bag ----
            Heading(right, "Bag", 140f);
            Image sort = Btn(right, "Sort", 668f, 203f, 78f, 22f, "e01-20", "Sort", 12f, ToggleSort);
            sort.name = "Sort";
            Image cap = Slice(right, "Capacity", 916f, 203f, 76f, 22f, "e01-17", 0.45f);
            capacity = Label(cap, "", 12f, false);
            string[] filterIcons = FilterIcons;
            float[] fx = { 680f, 757f, 834f, 911f, 740f, 835f }, fy = { 236f, 236f, 236f, 236f, 260f, 260f }, fw = { 72f, 72f, 72f, 72f, 90f, 90f };
            for (int i = 0; i < Filters.Length; i++)
            {
                int f = i;
                Vector2 p = Loc(right, fx[i], fy[i]);
                chips[i] = U.Img(right, "Chip" + FilterNames[i], p.x, p.y, fw[i] / S, 20f / S, "chip", true);
                Image ic = UiKit.Rect(chips[i].transform, "Icon", 7f / S, 3.5f / S, 13f / S, 13f / S).gameObject.AddComponent<Image>();
                ic.sprite = PaperIcon(filterIcons[i]); ic.enabled = ic.sprite != null; ic.preserveAspect = true; ic.raycastTarget = false;
                chipLabels[i] = U.Txt(chips[i].transform, "Label", 15f / S, 0f, (fw[i] - 17f) / S, 20f / S, FilterNames[i], Mathf.RoundToInt(11f / S), U.Text, TextAnchor.MiddleCenter, RoSoftTheme.ExtraBold);
                U.Fit(chipLabels[i], Mathf.RoundToInt(8f / S), Mathf.RoundToInt(11.5f / S));
                U.Clickable(chips[i], () => PickFilter(Filters[f]));
            }
            const float cell = 38f, pitch = 41.5f, gx = 688.5f, gy = 284f;
            for (int i = 0; i < cells.Length; i++)
            {
                int c = i;
                cells[i] = SlotCell(right, "Cell" + i, gx + (i % GridCols) * pitch, gy + (i / GridCols) * pitch, cell, "slot-item", () => OnCell(c));
            }
            Vector2 pp = Loc(right, 772f, 493f);
            pager = UiKit.Rect(right, "Pager", pp.x, pp.y, 120f / S, 18f / S);
            U.Clickable(U.Img(pager, "Prev", 0f, 0f, 18f / S, 18f / S, "arrow-left", true), () => TurnBagPage(-1));
            Image pill = U.Img(pager, "Pill", 24f / S, 0f, 72f / S, 18f / S, "pill-count", false);
            pageLabel = U.Txt(pill.transform, "Text", 0f, 0f, 72f / S, 18f / S, "", Mathf.RoundToInt(12f / S), U.Text, TextAnchor.MiddleCenter, RoSoftTheme.ExtraBold);
            U.Clickable(U.Img(pager, "Next", 102f / S, 0f, 18f / S, 18f / S, "arrow-right", true), () => TurnBagPage(1));
            gold = CurrencyMusic(right, "Gold", 676f, "e01-28");
            gems = CurrencyMusic(right, "Gems", 838f, "e01-29");

            sortCard = Slice(right, "SortCard", 668f, 228f, 100f, 6f + 5f * 22f + 4f, "e01-20", 0.45f, 8f).rectTransform;
            for (int i = 0; i < SortNames.Length; i++)
            {
                int row = i;
                sortRows[i] = U.Img(sortCard, "Row" + i, 6f / S, (6f + i * 22f) / S, 88f / S, 20f / S, "chip", true);
                U.Txt(sortRows[i].transform, "Label", 0f, 0f, 88f / S, 20f / S, SortNames[i], Mathf.RoundToInt(11f / S), U.Text, TextAnchor.MiddleCenter, RoSoftTheme.ExtraBold);
                U.Clickable(sortRows[i], () => PickSort(row));
            }
            sortCard.gameObject.SetActive(false);

            Vector2 tp = Loc(right, 690f, 468f);
            toast = U.Img(right, "Toast", tp.x, tp.y, 284f / S, 22f / S, "pill-count", false); // over the grid's foot, only while a message shows
            message = U.Txt(toast.transform, "Message", 8f / S, 0f, 268f / S, 22f / S, "", Mathf.RoundToInt(12f / S), U.Extra, TextAnchor.MiddleCenter, RoSoftTheme.ExtraBold);
            U.Fit(message, Mathf.RoundToInt(8f / S), Mathf.RoundToInt(12f / S));
            toast.gameObject.SetActive(false);
        }

        /// <summary>Cream pill with the kit coin / Star Gem on its left end and the amount in it.</summary>
        Text CurrencyMusic(RectTransform right, string name, float sx, string icon)
        {
            Image pill = Slice(right, name, sx, 515f, 150f, 20f, "e01-17", 0.45f);
            U.Img(pill.transform, "Icon", -3f / S, -2.5f / S, 24f / S, 24f / S, icon);
            Text value = U.Txt(pill.transform, "Value", 22f / S, 0f, 124f / S, 20f / S, "", Mathf.RoundToInt(12.5f / S), U.Text, TextAnchor.MiddleCenter, RoSoftTheme.ExtraBold);
            U.Fit(value, Mathf.RoundToInt(8f / S), Mathf.RoundToInt(12.5f / S));
            return value;
        }

        /// <summary>The item card at the foot of the left tray (mockup: icon, name, type, description, Use). Same fields as BuildCard; Enhance + Discard sit as two small round buttons under the main one.</summary>
        void BuildCardMusic(RectTransform left)
        {
            Vector2 cp = Loc(left, 292f, 438f);
            cardRoot = UiKit.Rect(left, "ItemCard", cp.x, cp.y, 324f / S, 98f / S);
            RectTransform c = cardRoot;
            StarJournal.SlicedPiece(c, "Card", new Rect(0f, 0f, 324f / S, 98f / S), "e01-05", 0.22f, 12f / S);
            cardIcon = new StarJournalCell(c, "CardIcon", 8f / S, 16f / S, 50f / S, 50f / S, "slot-item", null);
            cardIcon.Back.enabled = false; // the icon stands on the card itself
            int s11 = Mathf.RoundToInt(11f / S);
            cardName = U.Txt(c, "Name", 64f / S, 6f / S, 166f / S, 18f / S, "", Mathf.RoundToInt(14f / S), U.RareInk, TextAnchor.MiddleLeft, RoSoftTheme.ExtraBold);
            U.Fit(cardName, Mathf.RoundToInt(9f / S), Mathf.RoundToInt(14f / S));
            cardInfo = U.Txt(c, "Info", 64f / S, 24f / S, 166f / S, 13f / S, "", Mathf.RoundToInt(10.5f / S), U.TextSoft, TextAnchor.MiddleLeft, RoSoftTheme.Bold);
            U.Fit(cardInfo, Mathf.RoundToInt(8f / S), Mathf.RoundToInt(10.5f / S));
            cardCompare = U.Txt(c, "Compare", 64f / S, 37f / S, 166f / S, 13f / S, "", Mathf.RoundToInt(10f / S), U.TextSoft, TextAnchor.MiddleLeft, RoSoftTheme.Body, FontStyle.Italic);
            U.Fit(cardCompare, Mathf.RoundToInt(8f / S), Mathf.RoundToInt(10f / S));
            for (int i = 0; i < 3; i++)
            {
                float y = 52f + i * 12f;
                statLabel[i] = U.Txt(c, "StatL" + i, 64f / S, y / S, 160f / S, 12f / S, "", s11, U.Text, TextAnchor.UpperLeft, RoSoftTheme.Bold);
                statLabel[i].horizontalOverflow = HorizontalWrapMode.Wrap; // a potion blurb wraps over the rows
                statValue[i] = U.Txt(c, "StatV" + i, 120f / S, y / S, 50f / S, 12f / S, "", Mathf.RoundToInt(11.5f / S), U.Text, TextAnchor.MiddleRight, RoSoftTheme.ExtraBold);
                statDiff[i] = U.Txt(c, "StatD" + i, 176f / S, y / S, 50f / S, 12f / S, "", Mathf.RoundToInt(11.5f / S), U.Positive, TextAnchor.MiddleLeft, RoSoftTheme.ExtraBold);
            }
            for (int i = 0; i < totals.Length; i++)
                totals[i] = U.Txt(c, "Total" + i, (64f + (i % 2) * 84f) / S, (24f + (i / 2) * 16f) / S, 82f / S, 15f / S, "", Mathf.RoundToInt(11.5f / S), U.Text, TextAnchor.MiddleLeft, RoSoftTheme.ExtraBold);
            cardHint = U.Txt(c, "Hint", 64f / S, 6f / S, 250f / S, 14f / S, "", s11, U.TextSoft, TextAnchor.MiddleLeft, RoSoftTheme.Bold, FontStyle.Italic);
            primary = new U.ArtButton(c, "Primary", 238f / S, 8f / S, 78f / S, 26f / S, "btn-primary", "btn-primary-disabled", "Equip", Mathf.RoundToInt(13f / S), Activate);
            enhanceBtn = IconButton(c, "Enhance", 238f / S, 46f / S, "icon-enhance", Enhance);
            discardBtn = IconButton(c, "Discard", 278f / S, 46f / S, "icon-discard", Discard);
        }

        /// <summary>Music box extras after every refresh: the CP plate over the hero.</summary>
        void RefreshMusic(PlayerState p)
        {
            if (cpPlate != null) cpPlate.text = CpText(p);
        }
    }
}
