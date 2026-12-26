using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using ZenoniaProto.Rpg;
using U = ZenoniaProto.StarJournalUi;

namespace ZenoniaProto
{
    /// <summary>
    /// The pinned item card at the foot of the Equipment page (spec 3.4 B, mockup 2 "Tide Star"): icon, name in the item's rarity ink,
    /// "Rare • Necklace • Lv. 75", "Compared with ..." and the three most telling stats (value + change, green up / red down), the big
    /// blue action (Equip / Unequip / Use) and two round icon buttons (Enhance, Discard: red, then "Discard this item?"). Nothing selected:
    /// the hero's totals (ATK, DEF, HP, MP, Crit, Speed) in two columns.
    /// </summary>
    public sealed partial class StarJournalBagSpread
    {
        static readonly string[] CardStats = { "ATK", "DEF", "HP", "Crit", "Speed", "MP" };
        const float StatsX = 90f, StatsY = 76f, StatRow = 21f; // card-local (the card box is 395 x 148, top-left origin)
        const float CardW = 395f, CardH = 148f, CardEquipX = 160f, CardEquipY = 462f;

        RectTransform cardRoot;
        StarJournalCell cardIcon;
        Text cardName, cardInfo, cardCompare, cardHint;
        readonly Text[] statLabel = new Text[3], statValue = new Text[3], statDiff = new Text[3];
        readonly Text[] totals = new Text[6];
        U.ArtButton primary;
        Image enhanceBtn, discardBtn;

        /// <summary>
        /// The item card is ONE object that lives on whichever sub-page shows (Equipment: at the foot; Bag: under the grid), so the selected item's compare / Equip / Enhance / Discard
        /// are always at hand (the portrait notebook never needs a trip to the Equipment page to equip). Built on the Left root, moved by PlaceCard.
        /// </summary>
        void BuildCard(RectTransform left)
        {
            cardRoot = UiKit.Rect(left, "ItemCard", CardEquipX, CardEquipY, CardW, CardH);
            RectTransform c = cardRoot;
            U.Img(c, "Card", 0f, 0f, CardW, CardH, "card-compare", false, 0.5f);
            U.Img(c, "Pin", 5f, -10f, 30f, 30f, "pin");
            cardIcon = new StarJournalCell(c, "CardIcon", 14f, 28f, 72f, 72f, "slot-item", null);
            cardIcon.Back.enabled = false; // R1 B04: the icon stands on the card itself, like Tide Star
            cardName = U.Txt(c, "Name", StatsX, 8f, 292f, 27f, "", 25, U.RareInk, TextAnchor.MiddleLeft, RoSoftTheme.ExtraBold);
            U.Fit(cardName, 16, 26);
            cardInfo = U.Txt(c, "Info", StatsX, 36f, 292f, 19f, "", 16, U.TextSoft, TextAnchor.MiddleLeft, RoSoftTheme.Bold);
            cardCompare = U.Txt(c, "Compare", StatsX, 56f, 178f, 18f, "", 15, U.TextSoft, TextAnchor.MiddleLeft, RoSoftTheme.Body, FontStyle.Italic);
            U.Fit(cardCompare, 11, 15); // stops before the Equip button
            for (int i = 0; i < 3; i++)
            {
                float y = StatsY + i * StatRow;
                statLabel[i] = U.Txt(c, "StatL" + i, StatsX, y, 178f, StatRow, "", 16, U.Text, TextAnchor.UpperLeft, RoSoftTheme.Bold);
                statLabel[i].horizontalOverflow = HorizontalWrapMode.Wrap; // a potion blurb wraps over the three rows
                statValue[i] = U.Txt(c, "StatV" + i, StatsX + 84f, y, 46f, StatRow, "", 18, U.Text, TextAnchor.MiddleRight, RoSoftTheme.ExtraBold);
                statDiff[i] = U.Txt(c, "StatD" + i, StatsX + 138f, y, 50f, StatRow, "", 18, U.Positive, TextAnchor.MiddleLeft, RoSoftTheme.ExtraBold);
            }
            for (int i = 0; i < totals.Length; i++)
                totals[i] = U.Txt(c, "Total" + i, 30f + (i % 2) * 180f, 30f + (i / 2) * 32f, 170f, 28f, "", 17, U.Text, TextAnchor.MiddleLeft, RoSoftTheme.ExtraBold);
            cardHint = U.Txt(c, "Hint", 30f, 8f, 350f, 22f, "", 16, U.TextSoft, TextAnchor.MiddleLeft, RoSoftTheme.Bold, FontStyle.Italic);
            primary = new U.ArtButton(c, "Primary", 272f, 66f, 112f, 44f, "btn-primary", "btn-primary-disabled", "Equip", 22, Activate);
            enhanceBtn = IconButton(c, "Enhance", 274f, 113f, "icon-enhance", Enhance);
            discardBtn = IconButton(c, "Discard", 333f, 113f, "icon-discard", Discard);
        }

        /// <summary>Puts the item card on the Equipment page (`bag` false) or under the Bag grid; explorer style only, the two-page books keep it on the Left page.</summary>
        void PlaceCard(bool bag)
        {
            if (cardRoot == null || !AstralJournalArt.Explorer) return;
            RectTransform page = bag ? Right : Left;
            if (cardRoot.parent != page) cardRoot.SetParent(page, false);
            float x = bag ? BagPageX + (BagPageW - CardW) * 0.5f : CardEquipX, y = bag ? BagCardY : CardEquipY;
            cardRoot.anchoredPosition = new Vector2(x, -y);
            cardRoot.SetAsLastSibling();
        }

        static Image IconButton(RectTransform parent, string name, float x, float y, string icon, System.Action onClick)
        {
            Image b = U.Img(parent, name, x, y, 48f, 32f, "btn-round", true);
            b.preserveAspect = false;
            U.Img(b.transform, "Icon", 12f, 4f, 24f, 24f, icon);
            U.Clickable(b, onClick);
            return b;
        }

        void ShowStats(bool item)
        {
            for (int i = 0; i < 3; i++) statLabel[i].gameObject.SetActive(item);
            for (int i = 0; i < 3; i++) { statValue[i].gameObject.SetActive(item); statDiff[i].gameObject.SetActive(item); }
            foreach (Text t in totals) t.gameObject.SetActive(!item);
            cardIcon.Root.gameObject.SetActive(item);
            cardName.gameObject.SetActive(item); cardInfo.gameObject.SetActive(item); cardCompare.gameObject.SetActive(item);
            cardHint.gameObject.SetActive(!item);
        }

        void RefreshCard(PlayerState p)
        {
            BagSupply kind = BagSupply.Coin;
            bool supply = model.Worn < 0 && model.SupplyAt(model.Cell, out kind);
            Item item = supply ? null : model.Selected(p);
            bool any = supply || item != null;
            ShowStats(any);
            enhanceBtn.gameObject.SetActive(item != null);
            discardBtn.gameObject.SetActive(item != null && model.Worn < 0);
            StarJournalArt.Set(discardBtn, confirmDiscard ? "btn-danger" : "btn-round");
            discardBtn.preserveAspect = false;
            if (!any) { ShowTotals(p); primary.Set(false); return; }
            cardIcon.SetState(false, false);
            if (supply) { ShowSupply(p, kind); return; }
            bool worn = model.Worn >= 0, usable = p.CanEquip(item);
            cardIcon.SetIcon(LootSprites.Icon(item), usable ? Color.white : new Color(1f, 0.65f, 0.65f, 0.6f), 0.95f);
            ItemEnhanceSlotFx.Show(cardIcon.Icon, item);
            cardIcon.SetCount("", false);
            cardName.text = BagText.ItemName(item);
            cardName.color = NameInk(BagText.RarityName(item).ToLowerInvariant());
            string lvl = EquipLevel.Applies(item) ? (worn || p.MeetsLevel(item) ? EquipLevel.Label(item) : "<color=#CB352B>" + EquipLevel.Label(item) + "</color>") : "Lv. " + item.itemLevel;
            cardInfo.text = BagText.RarityName(item) + "  •  " + ItemInfo.SlotLabel(item.slot) + "  •  " + lvl + (usable ? "" : "  <color=#CB352B>" + RpgClasses.Get(item.classId).Name + " only</color>");
            Item wornItem = p.GetEquipped(item.slot);
            cardCompare.text = worn ? "Equipped" : wornItem != null ? "Compared with " + BagText.ItemName(wornItem) : "Nothing equipped here";
            FillStats(item, worn ? null : wornItem);
            primary.Set(true, worn ? "Unequip" : usable ? "Equip" : "Class only", !worn && !usable);
            enhanceBtn.GetComponent<Button>().interactable = EnhanceStats.IsEnhanceable(item) && BagActions.Preview(p, item).Can;
        }

        /// <summary>The first three of ATK, DEF, HP, Crit, Speed, MP the item (or the worn one) has: value and change versus the worn piece.</summary>
        void FillStats(Item item, Item compare)
        {
            var byLabel = new Dictionary<string, StatLine>();
            foreach (StatLine l in ItemInfo.Lines(item, compare)) byLabel[l.Label] = l;
            int row = 0;
            foreach (string label in CardStats)
            {
                StatLine l;
                if (row >= 3 || !byLabel.TryGetValue(label, out l)) continue;
                statLabel[row].text = label == "Crit" ? "Crit Rate" : label;
                statValue[row].text = BagText.TableValue(l.Value, l.Percent);
                double shown;
                string change = BagText.Change(l, compare != null, out shown);
                statDiff[row].text = shown == 0 ? "" : change;
                statDiff[row].color = shown > 0 ? U.Positive : U.Negative;
                row++;
            }
            for (; row < 3; row++) statLabel[row].text = statValue[row].text = statDiff[row].text = "";
        }

        /// <summary>Name inks readable on cream paper (R1 B04): Common #49322D, Rare #185C91, Epic #7343AE, Legendary #A34C0D.</summary>
        static string FirstSentence(string s) { int i = s.IndexOf(". "); return i > 0 ? s.Substring(0, i + 1) : s; }

        static Color NameInk(string rarity)
        {
            switch (rarity)
            {
                case "uncommon": return RoSoftTheme.Hex("#2F6B34");
                case "rare": return RoSoftTheme.Hex("#185C91");
                case "epic": return RoSoftTheme.Hex("#7343AE");
                case "legendary": case "mythic": return RoSoftTheme.Hex("#A34C0D");
                default: return RoSoftTheme.Hex("#49322D");
            }
        }

        void ShowSupply(PlayerState p, BagSupply kind)
        {
            int count = BagModel.SupplyCount(p, kind);
            cardIcon.SetIcon(BagText.SupplySprite(kind), Color.white, 0.85f);
            ItemEnhanceSlotFx.Show(cardIcon.Icon, null);
            cardIcon.SetCount("", false);
            cardName.text = BagText.SupplyName(kind);
            cardName.color = U.Text;
            cardInfo.text = (BagModel.IsPotion(kind) ? "Consumable" : "Material") + "  •  x" + count;
            cardCompare.text = BagText.IsQuickPotion(p, kind) ? "Assigned to quick slot" : "";
            statLabel[0].text = FirstSentence(BagText.SupplyBlurb(kind)); // R2 B01: short, clear of the card edge
            statValue[0].text = statDiff[0].text = "";
            for (int i = 1; i < 3; i++) statLabel[i].text = statValue[i].text = statDiff[i].text = "";
            primary.Set(BagModel.IsPotion(kind), "Use", count <= 0);
        }

        void ShowTotals(PlayerState p)
        {
            string[] v = BagText.StatusValues(p); // HP, MP, ATK, DEF, Magic ATK, Magic DEF, CRI Rate, Move Speed
            cardHint.text = model.Worn >= 0 ? "Empty slot: pick an item from the bag." : "Select an item to compare.";
            totals[0].text = "ATK   " + v[2]; totals[1].text = "DEF   " + v[3];
            totals[2].text = "HP   " + v[0]; totals[3].text = "MP   " + v[1];
            totals[4].text = "Crit Rate   " + v[6]; totals[5].text = "Speed   " + v[7];
        }
    }
}
