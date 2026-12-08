using UnityEngine;
using UnityEngine.UI;
using ZenoniaProto.Rpg;
using W = ZenoniaProto.InventoryRoWidgets;

namespace ZenoniaProto
{
    /// <summary>
    /// Layout of the Purchase Confirm dialog (mockup 4, dialog 670 x 650 px -> 470 x 456 units). Box model: padding 20 / 28, thumbnail 96,
    /// summary rows 32 high (the third row on a mint / pink plate 34), restriction lines 25 (19 in the shorter not-enough list), buttons 50 high, gap 14.
    /// </summary>
    public sealed partial class StarGemConfirmDialog
    {
        static readonly Color Green = RoSoftTheme.Hex("#24945A");

        Image portrait, mintRow, pinkRow, buyBtn;
        Text title, balance, cost, third, thirdLabel, buyCaption, warnSub;
        GameObject warn, listLong, listShort, buyGo, topUpGo;

        void Build(Transform canvas)
        {
            overlay = UiKit.Fill(canvas, "StarGemConfirmOverlay");
            UiKit.Panel(overlay, new Color(0f, 0f, 0f, 0.45f), true);
            window = UiWinKit.Anchored(overlay, "Dialog", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), 0f, -6f, WinW, WinH);
            W.Img(window, "Frame", 0f, 0f, WinW, WinH, "bag-window", true).color = RoSoftTheme.Hex("#EEF4FF");
            StarGemUi.Header(window, 4f, -18f, 330f, 72f, "star-gem-cart-badge", "Confirm Purchase", 24);
            W.Clickable(W.Img(window, "Close", WinW - 58f, -10f, 54f, 54f, "bag-close", true), Close);

            Image thumb = W.Img(window, "Thumb", 24f, 64f, 104f, 104f, "bag-slot");
            portrait = W.Img(thumb.transform, "Mount", 6f, 6f, 92f, 92f, null);
            portrait.preserveAspect = true;
            title = W.Txt(window, "Title", 140f, 60f, 310f, 32f, "", 20, StarGemUi.Navy);
            title.resizeTextForBestFit = true; title.resizeTextMinSize = 15; title.resizeTextMaxSize = 20;
            title.horizontalOverflow = HorizontalWrapMode.Wrap;

            RectTransform sum = W.Img(window, "Summary", 140f, 96f, 306f, 114f, "panel").rectTransform;
            mintRow = W.Img(sum, "MintRow", 6f, 74f, 294f, 34f, "star-gem-row-mint");
            pinkRow = W.Img(sum, "PinkRow", 6f, 74f, 294f, 34f, "star-gem-row-pink");
            StarGemUi.Round(mintRow, 34f); StarGemUi.Round(pinkRow, 34f);
            Row(sum, "Balance", 6f, out balance);
            Row(sum, "Cost", 40f, out cost);
            thirdLabel = Row(sum, "Remaining", 75f, out third);

            warn = W.Img(window, "Warn", 20f, 214f, 430f, 72f, "star-gem-warn-panel").gameObject;
            W.Img(warn.transform, "Alert", 16f, 15f, 46f, 42f, "wanted-icon-alert");
            Text wt = W.Txt(warn.transform, "Title", 76f, 8f, 340f, 24f, "Not enough Star Gems!", 18, StarGemUi.Coral);
            RoHud.Heavy(wt, 1f);
            warnSub = W.Txt(warn.transform, "Sub", 76f, 33f, 340f, 34f, "", 14, StarGemUi.Navy);
            warnSub.horizontalOverflow = HorizontalWrapMode.Wrap;

            listLong = StarGemUi.RestrictionBox(window, 20f, 226f, 430f, 136f, 1, 27f, 15).gameObject;
            listShort = StarGemUi.RestrictionBox(window, 20f, 292f, 430f, 86f, 1, 19.5f, 14).gameObject;

            Image img;
            Text c = StarGemUi.LabelButton(window, "Cancel", 30f, 386f, 170f, 50f, "btn-ivory", null, "Cancel", 19, StarGemUi.Navy, Close, out img);
            buyCaption = StarGemUi.LabelButton(window, "Purchase", 216f, 386f, 226f, 50f, "btn-mint", null, "Purchase", 19, Color.white, Confirm, out buyBtn);
            StarGemUi.ButtonRim(buyCaption, new Color(0.05f, 0.35f, 0.3f, 0.7f));
            buyGo = buyBtn.gameObject;
            Text tu = StarGemUi.LabelButton(window, "TopUp", 216f, 386f, 226f, 50f, "btn-mint", StarGemUi.Icon, "Top Up", 19, Color.white, TopUp, out img);
            StarGemUi.ButtonRim(tu, new Color(0.05f, 0.35f, 0.3f, 0.7f));
            topUpGo = img.gameObject;
            overlay.gameObject.SetActive(false);
        }

        /// <summary>One summary row: gem icon, label, value right-aligned (padding 10, icon 22, gap 8).</summary>
        static Text Row(Transform parent, string label, float y, out Text value)
        {
            W.Img(parent, label + "Icon", 14f, y + 5f, 22f, 22f, StarGemUi.Icon);
            Text l = W.Txt(parent, label, 44f, y, 160f, 32f, label, 16, StarGemUi.Navy);
            value = W.Txt(parent, label + "Value", 150f, y, 140f, 32f, "", 19, StarGemUi.Navy, TextAnchor.MiddleRight);
            RoHud.Heavy(value, 1f);
            return l;
        }

        /// <summary>Shows the enough / not-enough state for `gems` against the mount's price.</summary>
        void Fill(PlayerState p, int gems, bool flight)
        {
            int price = mount.Price, missing = Mathf.Max(0, price - gems);
            bool enough = missing == 0;
            portrait.sprite = MountShopArt.Portrait(mount);
            portrait.enabled = portrait.sprite != null;
            title.text = "Purchase " + mount.Name + "?";
            balance.text = StarGemPacks.Number(gems);
            cost.text = StarGemPacks.Number(price); // same notation in both states (ChatGPT review 10); coral = a deduction
            cost.color = enough ? StarGemUi.Coral : StarGemUi.Navy;
            thirdLabel.text = enough ? "Remaining" : "Missing Star Gems";
            thirdLabel.color = enough ? StarGemUi.Navy : StarGemUi.Coral;
            third.text = StarGemPacks.Number(enough ? gems - price : missing);
            third.color = enough ? Green : StarGemUi.Coral;
            mintRow.enabled = enough; pinkRow.enabled = !enough;
            warn.SetActive(!enough);
            warnSub.text = "You need " + StarGemPacks.Number(missing) + " more Star Gems to complete this purchase.";
            listLong.SetActive(enough); listShort.SetActive(!enough);
            buyGo.SetActive(enough); topUpGo.SetActive(!enough);
            W.SetArt(buyBtn, flight ? "btn-grey" : "btn-mint");
            buyCaption.text = flight ? "Processing..." : "Purchase";
        }
    }
}
