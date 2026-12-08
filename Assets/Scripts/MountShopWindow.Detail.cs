using UnityEngine;
using UnityEngine.UI;
using ZenoniaProto.Net;
using ZenoniaProto.Rpg;
using W = ZenoniaProto.InventoryRoWidgets;

namespace ZenoniaProto
{
    /// <summary>
    /// Mount Shop right panel (mockup): wine banner with the element badge and the name, laurel "Legendary Premium" tag, the plaza stage with
    /// the mount on its pedestal (arrows step through the cards of the page), Move SPD, Element Aura, then Purchase / Equip / Equipped and Try Mount (Star Gem phase 03 mockup 2).
    /// Purchase = InvOp MountBuy (gold, once per account) or GemShopBuy (Star Gem, online; server-api charges); Equip = InvOp MountPick (only owned). Sent with PetActions.Send:
    /// the client never sends a price, and the answer (toast + new state) comes from the rules / the zone.
    /// </summary>
    public sealed partial class MountShopWindow
    {
        Image bannerBadge, laurel, laurelRight, stagePortrait, auraIcon, buyBtn, buyIcon, equipTick;
        Text bannerName, laurelText, speedText, auraTitle, auraLine, buyPrice, buyCaption, standardNote;
        GameObject restrictions, standardBox;

        void BuildDetail()
        {
            RectTransform panel = W.Img(window, "DetailPanel", X(1035f), Y(125f), D(605f), D(745f), "panel").rectTransform;
            float pw = D(605f);
            Image banner = W.Img(panel, "Banner", 8f, 10f, 272f, 46f, "mount-title-banner");
            bannerBadge = W.Img(banner.transform, "Badge", 14f, 3f, 40f, 40f, null);
            bannerName = W.Txt(banner.transform, "Name", 58f, 0f, 200f, 46f, "", 21, Color.white, TextAnchor.MiddleCenter);
            bannerName.resizeTextForBestFit = true; bannerName.resizeTextMinSize = 15; bannerName.resizeTextMaxSize = 21;
            bannerName.horizontalOverflow = HorizontalWrapMode.Wrap; bannerName.verticalOverflow = VerticalWrapMode.Truncate;
            // two laurel branches with the words between them (ChatGPT review: the text sat on the laurel)
            laurel = W.Img(panel, "LaurelL", 284f, 8f, 32f, 50f, "mount-laurel-left");
            laurelRight = W.Img(panel, "LaurelR", 384f, 8f, 32f, 50f, "mount-laurel-right");
            laurelText = W.Txt(panel, "LaurelText", 312f, 8f, 76f, 50f, "", 13, RoSoftTheme.Hex("#6B3B12"), TextAnchor.MiddleCenter);
            laurelText.horizontalOverflow = HorizontalWrapMode.Wrap;
            laurelText.lineSpacing = 0.85f;

            // the plaza stage, the real in-game portrait (Try Mount runs the mount's own run sheet here, .Preview)
            Image stage = W.Img(panel, "Stage", 8f, 62f, pw - 16f, 186f, "mount-preview-stage");
            stage.preserveAspect = false;
            stagePortrait = W.Img(stage.transform, "Mount", 40f, 8f, pw - 96f, 170f, null);
            stagePortrait.preserveAspect = true;
            W.Clickable(W.Img(stage.transform, "Prev", 8f, 69f, 34f, 48f, "gacha-arrow-left", true), () => Step(-1));
            W.Clickable(W.Img(stage.transform, "Next", pw - 16f - 42f, 69f, 34f, 48f, "gacha-arrow-right", true), () => Step(1));

            // Move SPD row: white pill, wing-boot icon, label, green value (padding 14, gap 10)
            Image spd = W.Img(panel, "Speed", 8f, 254f, pw - 16f, 32f, "bag-pill-white");
            StarGemUi.Round(spd, 32f);
            W.Img(spd.transform, "Boot", 14f, 5f, 26f, 22f, "bag-stat-speed");
            W.Txt(spd.transform, "Label", 50f, 0f, 120f, 32f, "Move SPD", 16, W.Ink);
            speedText = W.Txt(spd.transform, "Value", 150f, 0f, 120f, 32f, "", 21, W.Good);
            RoHud.Heavy(speedText, 1f);

            // Element Aura box
            W.Img(panel, "AuraBox", 8f, 292f, pw - 16f, 52f, "bag-section");
            auraIcon = W.Img(panel, "AuraIcon", 20f, 298f, 40f, 40f, null);
            auraTitle = W.Txt(panel, "AuraTitle", 74f, 294f, pw - 100f, 24f, "", 15, W.Ink);
            auraLine = W.Txt(panel, "AuraLine", 74f, 315f, pw - 100f, 26f, "", 14, W.Ink, TextAnchor.MiddleLeft, false);
            auraLine.horizontalOverflow = HorizontalWrapMode.Wrap;

            // Legendary: the restriction list; Standard: one line on how it is owned
            restrictions = StarGemUi.RestrictionBox(panel, 8f, 350f, pw - 16f, 102f, 1, 17f, 13, "Star Gem Rules").gameObject;
            standardBox = W.Img(panel, "StandardBox", 8f, 350f, pw - 16f, 102f, "bag-section").gameObject;
            W.Img(standardBox.transform, "Info", 12f, 34f, 34f, 34f, "wanted-icon-info");
            standardNote = W.Txt(standardBox.transform, "Note", 60f, 6f, pw - 90f, 74f, "", 14, W.Ink);
            standardNote.horizontalOverflow = HorizontalWrapMode.Wrap;

            // Purchase / Equip / Equipped (one button, by ownership) and Try Mount (a run preview, never buys)
            float bw = (pw - 16f - 12f) * 0.5f, by = 458f, bh = 56f;
            buyBtn = W.Img(panel, "Buy", 8f, by, bw, bh, "btn-mint", true);
            buyIcon = W.Img(buyBtn.transform, "Currency", 30f, 5f, 24f, 24f, null);
            buyPrice = W.Txt(buyBtn.transform, "Price", 58f, 3f, bw - 70f, 28f, "", 19, Color.white, TextAnchor.MiddleLeft);
            buyCaption = W.Txt(buyBtn.transform, "Caption", 0f, 27f, bw, 26f, "Purchase", 19, Color.white, TextAnchor.MiddleCenter);
            equipTick = W.Img(buyBtn.transform, "Tick", 18f, 17f, 30f, 21f, "mount-owned-tick");
            RoHud.Heavy(buyPrice, 1f); RoHud.Heavy(buyCaption, 1f);
            SoftRim(buyPrice); SoftRim(buyCaption);
            W.Clickable(buyBtn, Buy);
            BuildTryButton(panel, 8f + bw + 12f, by, bw, bh);
        }

        void RefreshDetail(PlayerState p)
        {
            MountDef m = selected ?? p.PickedMount;
            MountShopArt.Info info = MountShopArt.Of(m);
            bannerName.text = m.Name;
            bannerBadge.sprite = info.Badge != null ? W.Art(info.Badge) : null;
            bannerBadge.enabled = bannerBadge.sprite != null;
            laurel.enabled = laurelRight.enabled = m.IsPremium;
            laurelText.text = m.IsPremium ? "Legendary\nPremium" : m.Currency == MountCurrency.Gold ? "Gold\nMount" : "Free Mount";
            ShowStill(m);
            speedText.text = MountShopArt.Speed(m);
            auraIcon.sprite = info.Badge != null ? W.Art(info.Badge) : W.Art("mount-nav-horse");
            auraTitle.text = (m.IsPremium ? "Element Aura - " : "Element - ") + info.Element;
            auraLine.text = info.AuraLine;
            restrictions.SetActive(m.IsPremium);
            standardBox.SetActive(!m.IsPremium);
            standardNote.text = m.Currency == MountCurrency.Free ? "Free for every hero, always yours.\nAccount bound." : "Bought once with gold, shared by every hero of your account. Account bound, cannot be traded.";

            bool owned = p.OwnsMount(m.Id), equipped = p.MountPick == m.Id, afford = Affordable(p, m), gem = m.Currency == MountCurrency.StarGem;
            bool greyed = equipped || (!owned && !gem && !afford); // short of gold = disabled look (the toast says why); short of gems = mint, the dialog says how many are missing
            W.SetArt(buyBtn, greyed ? "btn-grey" : "btn-mint");
            buyIcon.sprite = gem ? W.Art(StarGemUi.Icon) : LootSprites.Coin();
            buyIcon.preserveAspect = true;
            buyIcon.enabled = !owned && buyIcon.sprite != null;
            buyPrice.text = owned ? "" : MountShopArt.Price(m);
            float pw = buyPrice.preferredWidth, bw = buyBtn.rectTransform.sizeDelta.x, start = (bw - 24f - 6f - pw) * 0.5f; // [icon] 6 [price] centred
            buyIcon.rectTransform.anchoredPosition = new Vector2(start, -5f);
            buyPrice.rectTransform.anchoredPosition = new Vector2(start + 30f, -3f);
            buyCaption.text = owned ? (equipped ? "Equipped" : "Equip") : afford || gem ? "Purchase" : "Not enough gold";
            buyCaption.rectTransform.anchoredPosition = new Vector2(0f, owned ? -15f : -27f);
            equipTick.enabled = equipped;
        }

        /// <summary>A light brown rim for white button text (the shared W.Rim is too heavy here, ChatGPT review).</summary>
        static void SoftRim(Text t)
        {
            Outline o = t.gameObject.AddComponent<Outline>();
            o.effectColor = new Color(0.35f, 0.22f, 0.1f, 0.55f);
            o.effectDistance = new Vector2(0.7f, -0.7f);
        }

        /// <summary>The arrows on the stage: previous / next card of the current page.</summary>
        void Step(int dir)
        {
            PlayerState p = RpgSession.Player;
            if (p == null) return;
            int start = MountRules.IndexOf(selected != null ? selected.Id : ""), n = MountRules.All.Length;
            for (int k = 1; k <= n; k++)
            {
                MountDef m = MountRules.All[((start + dir * k) % n + n) % n];
                if (!minePage || p.OwnsMount(m.Id)) { Select(m); return; }
            }
        }

        /// <summary>The left button: Equip when owned, else Purchase (Star Gem = the confirm dialog, gold = straight to the zone as before).</summary>
        void Buy()
        {
            PlayerState p = RpgSession.Player;
            if (p == null || selected == null) return;
            MountDef m = selected;
            if (p.OwnsMount(m.Id)) { Equip(); return; }
            if (m.Currency == MountCurrency.StarGem)
            {
                if (NetMode.IsOffline) { Toast("Star Gem works online only", false); return; }
                StarGemConfirmDialog.Show(m); // the dialog sends GemShopBuy; the server decides (our balance may be a little old)
                return;
            }
            if (p.Gold < m.Price) { Toast("Not enough gold: " + m.Name + " costs " + MountShopArt.Gold(m.Price) + " (you have " + MountShopArt.Gold(p.Gold) + ")", false); return; }
            PetActions.Send(InvOp.MountBuy, (byte)MountRules.IndexOf(m.Id));
            AfterAction();
        }

        void Equip()
        {
            PlayerState p = RpgSession.Player;
            if (p == null || selected == null) return;
            if (!p.OwnsMount(selected.Id)) { Toast("Buy " + selected.Name + " first", false); return; }
            if (p.MountPick == selected.Id) { Toast(selected.Name + " is already equipped. Press C to ride", true); return; }
            PetActions.Send(InvOp.MountPick, (byte)MountRules.IndexOf(selected.Id));
            AfterAction();
        }

        /// <summary>Offline the action ran at once (redraw, ride the new pick); online the answer comes later and Update redraws then.</summary>
        void AfterAction()
        {
            PlayerState p = RpgSession.Player;
            if (p != null && NetMode.IsOffline) { PickedNow(p); if (RpgSession.Instance != null) RpgSession.Instance.SaveNow(); }
            shownState = -1;
            Refresh();
        }

        /// <summary>A riding local hero swaps straight to the new pick.</summary>
        static void PickedNow(PlayerState p)
        {
            HeroController h = HeroController.Instance;
            if (h != null) h.OnMountPicked(p.PickedMount);
        }
    }
}
