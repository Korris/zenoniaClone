using UnityEngine;
using UnityEngine.UI;
using ZenoniaProto.Net;
using ZenoniaProto.Rpg;
using U = ZenoniaProto.StarJournalUi;

namespace ZenoniaProto
{
    /// <summary>
    /// Mounts chapter (pages 09-10; mockup journal-ch05): left = the picked mount (portrait, element, speed, aura line, Ride / Dismount, Equip or Buy), right = the seven mounts of the
    /// account as a list (tap to look at one; Equipped / Owned / price). Same rules and messages as MountShopWindow: ownership is ACCOUNT data, the pick is per hero, buying and
    /// equipping go through PetActions.Send (InvOp MountBuy / MountPick), Star Gem purchases go through StarGemConfirmDialog (online only). Riding: offline HeroController.SetMount,
    /// online MountWanted (the Mounted bit of the input frames), as the C key does.
    /// </summary>
    public sealed partial class StarJournalMountSpread : StarJournalSpread
    {
        const float RowX = 650f, RowY = 152f, RowW = 372f, RowH = 48f, RowStep = 57f, ThumbW = 58f, ThumbH = 40f, RowPad = 8f;
        readonly Image[] rows = new Image[MountRules.All.Length];
        readonly Image[] thumbs = new Image[MountRules.All.Length];
        readonly Text[] rowName = new Text[MountRules.All.Length], rowTag = new Text[MountRules.All.Length];
        Image portrait;
        Text name, tag, speed, aura, hint;
        U.ArtButton rideBtn, mainBtn;
        MountDef selected;
        int shownState = -1;
        float hintLeft;

        public override int FirstPage { get { return 9; } }
        static readonly string[] SubCaptions = { "Mount", "Collection" };
        public override string[] SubNames { get { return SubCaptions; } }
        public override int DefaultSub { get { return 0; } }

        protected override void Build(RectTransform left, RectTransform right)
        {
            if (AstralJournalArt.MusicBox) { BuildMusic(left, right); return; } // Celestial Music Box: StarJournalMountSpread.MusicBox.cs
            StarJournalDecor.Heading(left, "Mounts", 198f, 82f, 340f, 58f, 46);
            U.Img(left, "Stage", 180f, 150f, 360f, 236f, "card-compare", false, 0.5f);
            portrait = U.Img(left, "Portrait", 196f, 160f, 328f, 216f, null);
            portrait.preserveAspect = true;
            name = U.Txt(left, "Name", 200f, 394f, 320f, 34f, "", 28, U.HeadingInk, TextAnchor.MiddleCenter, U.HeadingFont, FontStyle.BoldAndItalic);
            U.Fit(name, 18, 28);
            tag = U.Txt(left, "Tag", 200f, 428f, 320f, 24f, "", 17, U.TextSoft, TextAnchor.MiddleCenter, RoSoftTheme.ExtraBold);
            speed = U.Txt(left, "Speed", 200f, 454f, 320f, 26f, "", 20, U.Positive, TextAnchor.MiddleCenter, RoSoftTheme.ExtraBold);
            aura = U.Txt(left, "Aura", 200f, 482f, 320f, 50f, "", 16, U.Text, TextAnchor.UpperCenter, RoSoftTheme.Bold);
            aura.horizontalOverflow = HorizontalWrapMode.Wrap;
            rideBtn = new U.ArtButton(left, "Ride", 190f, 540f, 190f, 46f, "btn-primary", "btn-primary-disabled", "Ride", 21, Ride);
            mainBtn = new U.ArtButton(left, "Equip", 392f, 540f, 190f, 46f, "btn-primary", "btn-primary-disabled", "Equip", 21, MainAction);

            StarJournalDecor.Heading(right, "Collection", 663f, 82f, 330f, 58f, 46);
            for (int i = 0; i < rows.Length; i++)
            {
                int index = i;
                float y = RowY + i * RowStep;
                rows[i] = U.Img(right, "Row" + i, RowX, y, RowW, RowH, "chip", true);
                thumbs[i] = U.Img(rows[i].transform, "Thumb", RowPad, (RowH - ThumbH) * 0.5f, ThumbW, ThumbH, null);
                thumbs[i].preserveAspect = true;
                rowName[i] = U.Txt(rows[i].transform, "Name", RowPad + ThumbW + 8f, 0f, 170f, RowH, "", 19, U.Text, TextAnchor.MiddleLeft, RoSoftTheme.ExtraBold);
                U.Fit(rowName[i], 12, 19);
                rowTag[i] = U.Txt(rows[i].transform, "Tag", 236f, 0f, RowW - 236f - 18f, RowH, "", 16, U.Text, TextAnchor.MiddleRight, RoSoftTheme.Bold);
                U.Fit(rowTag[i], 11, 16);
                U.Clickable(rows[i], () => { selected = MountRules.All[index]; Refresh(); OpenSub(0); }); // portrait notebook: the tapped mount opens on its page (Ride / Equip / Buy)
            }
            hint = U.Txt(right, "Hint", 650f, RowY + rows.Length * RowStep + 2f, RowW, 44f, "", 15, U.TextSoft, TextAnchor.UpperLeft, RoSoftTheme.Bold);
            hint.horizontalOverflow = HorizontalWrapMode.Wrap;
        }

        public override void OnShown() { shownState = -1; }

        /// <summary>Redraws when the gold, ownership, the pick, the selection or the riding state changed (online answers arrive later).</summary>
        public override void Tick()
        {
            if (hintLeft > 0f) { hintLeft -= Time.unscaledDeltaTime; if (hintLeft <= 0f) shownState = -1; }
            PlayerState p = RpgSession.Player;
            if (p == null) return;
            int owned = 0;
            foreach (MountDef m in MountRules.All) if (p.OwnsMount(m.Id)) owned++;
            int state = MountRules.IndexOf(selected != null ? selected.Id : "") + 16 * MountRules.IndexOf(p.MountPick) + 256 * owned + (Riding() ? 4096 : 0) + (p.Gold / 1000) * 8192;
            if (state != shownState) Refresh();
        }

        static bool Riding() { HeroController h = GameSession.Hero; return h != null && (h.Riding != null || h.MountWanted); }

        public override void Refresh()
        {
            PlayerState p = RpgSession.Player;
            if (p == null) return;
            if (selected == null) selected = p.PickedMount ?? MountRules.All[0];
            int owned = 0;
            foreach (MountDef om in MountRules.All) if (p.OwnsMount(om.Id)) owned++;
            shownState = MountRules.IndexOf(selected.Id) + 16 * MountRules.IndexOf(p.MountPick) + 256 * owned + (Riding() ? 4096 : 0) + (p.Gold / 1000) * 8192;

            MountShopArt.Info info = MountShopArt.Of(selected);
            bool has = p.OwnsMount(selected.Id), equipped = p.MountPick == selected.Id;
            portrait.sprite = MountShopArt.Portrait(selected);
            portrait.enabled = portrait.sprite != null;
            portrait.color = has ? Color.white : new Color(0.72f, 0.72f, 0.78f, 1f);
            name.text = selected.Name;
            tag.text = info.Element + "  -  " + (selected.IsPremium ? "Legendary" : selected.Currency == MountCurrency.Gold ? "Gold mount" : "Free mount");
            speed.text = "Speed " + MountShopArt.Speed(selected) + (selected.IsPremium ? "   Aura: " + info.Aura : "");
            aura.text = info.AuraLine;
            bool canRide = p.OwnsMount(p.MountPick);
            rideBtn.Set(true, Riding() ? "Dismount" : "Ride", !canRide);
            mainBtn.Set(true, has ? (equipped ? "Equipped" : "Equip") : "Buy  " + MountShopArt.Price(selected) + (selected.Currency == MountCurrency.StarGem ? " Gems" : ""), has && equipped);

            for (int i = 0; i < rows.Length; i++)
            {
                MountDef m = MountRules.All[i];
                bool own = p.OwnsMount(m.Id), sel = m == selected;
                bool box = AstralJournalArt.MusicBox; // music box: cream tiles, the picked one with teal corner marks, brown ink on both
                StarJournalArt.Set(rows[i], box ? (sel ? "slot-item-selected" : "slot-item") : sel ? "chip-selected" : "chip");
                Color ink = sel && !box ? U.ButtonText : U.Text;
                rowName[i].text = m.Name; rowName[i].color = ink;
                rowTag[i].text = p.MountPick == m.Id && own ? "Equipped" : own ? "Owned" : MountShopArt.Price(m) + (m.Currency == MountCurrency.StarGem ? " Gems" : "");
                rowTag[i].color = ink;
                thumbs[i].sprite = MountShopArt.Portrait(m);
                thumbs[i].enabled = thumbs[i].sprite != null;
                thumbs[i].color = own ? Color.white : new Color(0.6f, 0.6f, 0.66f, 1f);
            }
            if (hintLeft <= 0f) hint.text = "[C] ride / get off     [Shift+C] next owned mount\nLegendary mounts cost Star Gems (online).";
            if (AstralJournalArt.MusicBox) countText.text = owned + " / " + MountRules.All.Length;
        }

        /// <summary>Ride / Dismount the equipped mount (the key C: offline straight away, online asks the zone with the Mounted bit).</summary>
        void Ride()
        {
            PlayerState p = RpgSession.Player;
            HeroController h = GameSession.Hero;
            if (p == null || h == null) return;
            if (!p.OwnsMount(p.MountPick)) { Say("Equip a mount you own first."); return; }
            if (NetMode.IsOffline) h.SetMount(h.Riding != null ? -1 : MountRules.IndexOf(p.MountPick));
            else h.MountWanted = !(h.MountWanted || h.Riding != null);
            Refresh();
        }

        /// <summary>The left button: Equip when owned, else Purchase (gold straight to the zone, Star Gem through the confirm dialog).</summary>
        void MainAction()
        {
            PlayerState p = RpgSession.Player;
            if (p == null || selected == null) return;
            MountDef m = selected;
            if (p.OwnsMount(m.Id))
            {
                if (p.MountPick == m.Id) { Say(m.Name + " is equipped. Press Ride."); return; }
                PetActions.Send(InvOp.MountPick, (byte)MountRules.IndexOf(m.Id));
                After(p);
                return;
            }
            if (m.Currency == MountCurrency.StarGem)
            {
                if (NetMode.IsOffline) { Say("Star Gem works online only."); return; }
                StarJournal.CloseNow(); // the confirm dialog is a window of its own: it needs the screen to itself
                StarGemConfirmDialog.Show(m);
                return;
            }
            if (p.Gold < m.Price) { Say("Not enough gold: " + m.Name + " costs " + MountShopArt.Gold(m.Price) + "."); return; }
            PetActions.Send(InvOp.MountBuy, (byte)MountRules.IndexOf(m.Id));
            After(p);
        }

        /// <summary>Offline the action ran at once (swap a riding hero to the new pick, save); online the answer comes later and Tick redraws then.</summary>
        void After(PlayerState p)
        {
            if (NetMode.IsOffline)
            {
                HeroController h = GameSession.Hero;
                if (h != null) h.OnMountPicked(p.PickedMount);
                if (RpgSession.Instance != null) RpgSession.Instance.SaveNow();
            }
            Refresh();
        }

        /// <summary>A refusal in the page itself (the game toasts sit under the book), and in the toast too.</summary>
        void Say(string text)
        {
            hint.text = text;
            hintLeft = 3f;
            RpgHud.Toast(text, new Color(1f, 0.7f, 0.5f));
            Refresh();
        }
    }
}
