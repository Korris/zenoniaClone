using UnityEngine;
using UnityEngine.UI;
using ZenoniaProto.Net;
using ZenoniaProto.Rpg;
using U = ZenoniaProto.StarJournalUi;

namespace ZenoniaProto
{
    /// <summary>
    /// Pets chapter (pages 07-08; mockup journal-ch04): left = the pet you picked (art, rarity, level, stars, passive, skill), right = the collection of all species (owned ones lit,
    /// the team marked), the five team slots, Set to team / Level up / Star up, and the ways to the Gacha, the Monster Cards and the full Pet Camp. Every action is the same InvOp the
    /// Pet Camp window sends (PetActions.Send: PetEquip / PetLevelUp / PetStarUp); the rules and costs come from PetRules / PetGrowth.
    /// </summary>
    public sealed partial class StarJournalPetSpread : StarJournalSpread
    {
        const int Cols = 5;
        const float CellSize = 66f, CellStepX = 74f, CellStepY = 76f, GridX = 652f, GridY = 150f, SlotSize = 54f, SlotStep = 66f;
        const float BtnY = 404f, BtnW = 122f, BtnH = 46f, BtnGap = 6f, LinkY = 520f, LinkW = 118f, LinkH = 44f;
        static readonly Color Gold = new Color(1f, 0.84f, 0.45f, 1f), InTeam = new Color(0.82f, 0.96f, 0.82f, 1f);

        readonly Image[] cells = new Image[PetConfig.All.Length], cellIcons = new Image[PetConfig.All.Length];
        readonly Text[] cellStars = new Text[PetConfig.All.Length];
        readonly Image[] slots = new Image[PetRules.TeamSize], slotIcons = new Image[PetRules.TeamSize];
        readonly Text[] slotLock = new Text[PetRules.TeamSize];
        Image icon;
        Text name, line, passive, skill, levelCost, starCost, teamCost, msg;
        U.ArtButton teamBtn, levelBtn, starBtn;
        int selected = -1, shownState = int.MinValue;
        float msgLeft;

        public override int FirstPage { get { return 7; } }
        static readonly string[] SubCaptions = { "Companion", "Collection" };
        public override string[] SubNames { get { return SubCaptions; } }
        StarJournalDecor.HeadingBox collectionHeading; // portrait notebook: the collection page names the pet the buttons act on

        protected override void Build(RectTransform left, RectTransform right)
        {
            if (AstralJournalArt.MusicBox) { BuildMusic(left, right); return; } // Celestial Music Box: StarJournalPetSpread.MusicBox.cs
            StarJournalDecor.Heading(left, "Companion", 198f, 82f, 340f, 58f, 46);
            U.Img(left, "Zodiac", 234f, 150f, 250f, 250f, "zodiac-character").color = new Color(1f, 1f, 1f, 0.85f);
            icon = U.Img(left, "Pet", 279f, 196f, 160f, 160f, null);
            icon.preserveAspect = true;
            name = U.Txt(left, "Name", 200f, 404f, 320f, 34f, "", 28, U.HeadingInk, TextAnchor.MiddleCenter, U.HeadingFont, FontStyle.BoldAndItalic);
            U.Fit(name, 18, 28);
            line = U.Txt(left, "Line", 200f, 440f, 320f, 26f, "", 19, U.Text, TextAnchor.MiddleCenter, RoSoftTheme.ExtraBold);
            passive = U.Txt(left, "Passive", 190f, 470f, 340f, 24f, "", 17, U.Positive, TextAnchor.MiddleCenter, RoSoftTheme.ExtraBold);
            U.Fit(passive, 11, 17);
            skill = U.Txt(left, "Skill", 190f, 498f, 340f, 84f, "", 15, U.TextSoft, TextAnchor.UpperCenter, RoSoftTheme.Bold);
            skill.horizontalOverflow = HorizontalWrapMode.Wrap;

            collectionHeading = StarJournalDecor.Heading(right, "Collection", 663f, 82f, 330f, 58f, 46);
            for (int i = 0; i < cells.Length; i++)
            {
                int index = i;
                float x = GridX + (i % Cols) * CellStepX, y = GridY + (i / Cols) * CellStepY;
                cells[i] = U.Img(right, "Cell" + i, x, y, CellSize, CellSize, "slot-item", true);
                cellIcons[i] = U.Img(cells[i].transform, "Icon", 8f, 6f, CellSize - 16f, CellSize - 16f, null);
                cellIcons[i].preserveAspect = true;
                cellStars[i] = U.Txt(cells[i].transform, "Stars", 0f, CellSize - 22f, CellSize - 6f, 20f, "", 14, U.Text, TextAnchor.MiddleRight, RoSoftTheme.ExtraBold);
                U.Clickable(cells[i], () => { selected = index; Refresh(); });
            }
            U.Txt(right, "TeamLabel", GridX - 2f, 300f, 200f, 24f, "Team", 18, U.HeadingInk, TextAnchor.MiddleLeft, RoSoftTheme.ExtraBold);
            for (int i = 0; i < slots.Length; i++)
            {
                int slot = i;
                slots[i] = U.Img(right, "Slot" + i, GridX + i * SlotStep, 326f, SlotSize, SlotSize, "slot-equip", true);
                slotIcons[i] = U.Img(slots[i].transform, "Icon", 5f, 4f, SlotSize - 10f, SlotSize - 10f, null);
                slotIcons[i].preserveAspect = true;
                slotLock[i] = U.Txt(slots[i].transform, "Lock", 0f, 0f, SlotSize, SlotSize, "", 13, U.TextSoft, TextAnchor.MiddleCenter, RoSoftTheme.ExtraBold);
                U.Clickable(slots[i], () => { PlayerState p = PetActions.Me; PetDef d = p != null ? PetConfig.Get(p.Team[slot]) : null; if (d != null) { selected = PetConfig.IndexOf(d); Refresh(); } });
            }
            teamBtn = new U.ArtButton(right, "Team", GridX - 2f, BtnY, BtnW, BtnH, "btn-primary", "btn-primary-disabled", "Set to team", 17, SetToTeam);
            levelBtn = new U.ArtButton(right, "Level", GridX - 2f + BtnW + BtnGap, BtnY, BtnW, BtnH, "btn-primary", "btn-primary-disabled", "Level up", 17, LevelUp);
            starBtn = new U.ArtButton(right, "Star", GridX - 2f + (BtnW + BtnGap) * 2f, BtnY, BtnW, BtnH, "btn-primary", "btn-primary-disabled", "Star up", 17, StarUp);
            teamCost = Cost(right, 0); levelCost = Cost(right, 1); starCost = Cost(right, 2);
            msg = U.Txt(right, "Msg", GridX - 2f, 488f, 370f, 28f, "", 15, U.Warning, TextAnchor.MiddleCenter, RoSoftTheme.ExtraBold);
            U.Fit(msg, 11, 15);
            // ways out of the book: Gacha (Lumi's counter), Monster Cards, the full Pet Camp (rename, resets, bonds)
            Link(right, 0, "Gacha", () => { StarJournal.CloseNow(); UiScreens.Open(UiScreen.Gacha); });
            Link(right, 1, "Cards", () => { StarJournal.CloseNow(); UiScreens.Open(UiScreen.Card); });
            Link(right, 2, "Pet Camp", () => { StarJournal.CloseNow(); if (PetRoWindow.Wanted) PetRoWindow.Open(); else PetWindow.Open(); });
        }

        static Text Cost(RectTransform page, int k)
        {
            Text t = U.Txt(page, "Cost" + k, GridX - 2f + (BtnW + BtnGap) * k, BtnY + BtnH + 2f, BtnW, 34f, "", 13, U.TextSoft, TextAnchor.UpperCenter, RoSoftTheme.Bold);
            t.horizontalOverflow = HorizontalWrapMode.Wrap;
            return t;
        }

        static void Link(RectTransform page, int k, string text, System.Action go)
        {
            new U.ArtButton(page, "Link" + text, GridX - 2f + k * (LinkW + 8f), LinkY, LinkW, LinkH, "btn-primary", null, text, 18, go);
        }

        public override void OnShown() { shownState = int.MinValue; }

        /// <summary>Redraws when the pick, the team, a level / star, the food or the gold changed (online answers arrive later).</summary>
        public override void Tick()
        {
            if (msgLeft > 0f) { msgLeft -= Time.unscaledDeltaTime; if (msgLeft <= 0f) msg.text = ""; }
            if (State() != shownState) Refresh();
        }

        int State()
        {
            PlayerState p = PetActions.Me;
            AccountState a = PetActions.Account;
            if (p == null) return 0;
            int h = selected;
            foreach (string t in p.Team) h = h * 31 + (t ?? "").GetHashCode();
            if (a != null)
            {
                h = h * 31 + a.food;
                foreach (PetDef d in PetConfig.All) { OwnedPet o = a.Pet(d.Id); h = h * 31 + (o == null ? 0 : o.level * 8 + o.stars + o.shards * 64); }
            }
            return h * 31 + p.Gold;
        }

        public override void Refresh()
        {
            PlayerState p = PetActions.Me;
            AccountState a = PetActions.Account;
            if (p == null) return;
            if (selected < 0) selected = p.Pet != null ? PetConfig.IndexOf(p.Pet) : FirstOwned(a);
            PetDef d = PetConfig.ByIndex(selected) ?? PetConfig.All[0];
            OwnedPet o = a != null ? a.Pet(d.Id) : null;
            int level = o != null ? o.level : 1, stars = o != null ? o.stars : 1;
            bool owned = o != null, inTeam = PetTeam.Has(p.Team, d.Id);

            icon.sprite = PetArt.Icon(d);
            icon.enabled = icon.sprite != null;
            icon.color = owned ? PetArt.TintOf(d) : new Color(0.55f, 0.58f, 0.66f, 0.85f);
            name.text = d.Name;
            if (AstralJournalArt.Explorer && collectionHeading != null) collectionHeading.SetText(d.Name);
            line.text = PetConfig.RarityLabel(d) + "    " + (owned ? "Lv. " + level + " / " + PetRules.MaxLevel + "    " + PetArt.Stars(stars) : "Not owned");
            passive.text = PetConfig.PassiveText(d, owned ? stars : 1);
            skill.text = PetConfig.SkillText(d) + (owned ? "" : "\n\nPull it at the Pet Gacha.");

            for (int i = 0; i < cells.Length; i++)
            {
                PetDef c = PetConfig.All[i];
                OwnedPet oc = a != null ? a.Pet(c.Id) : null;
                cells[i].color = i == selected ? Gold : PetTeam.Has(p.Team, c.Id) ? InTeam : Color.white;
                cellIcons[i].sprite = PetArt.Icon(c);
                cellIcons[i].enabled = cellIcons[i].sprite != null;
                cellIcons[i].color = oc != null ? PetArt.TintOf(c) : new Color(0.4f, 0.42f, 0.5f, 0.7f);
                cellStars[i].text = oc != null ? PetArt.Stars(oc.stars) : "";
            }
            for (int i = 0; i < slots.Length; i++)
            {
                PetDef t = PetConfig.Get(p.Team[i]);
                bool locked = p.Level < PetRules.SlotUnlockLevel[i];
                slotIcons[i].sprite = t != null ? PetArt.Icon(t) : null;
                slotIcons[i].enabled = t != null && slotIcons[i].sprite != null;
                slotIcons[i].color = t != null ? PetArt.TintOf(t) : Color.white;
                slotLock[i].text = t == null ? (locked ? "Lv." + PetRules.SlotUnlockLevel[i] : "") : "";
                slots[i].color = locked ? new Color(0.7f, 0.7f, 0.74f, 1f) : Color.white;
            }

            int shards = 0, gold = 0;
            bool starOpen = owned && PetGrowth.NextStarCost(a, d.Id, out shards, out gold);
            if (!starOpen) { shards = gold = 0; }
            teamBtn.Set(true, inTeam ? "Remove" : AstralJournalArt.MusicBox ? "Set Active" : "Set to team", !owned);
            levelBtn.Set(true, null, !owned || level >= PetRules.MaxLevel);
            starBtn.Set(true, null, !starOpen);
            teamCost.text = !owned ? "Not owned" : inTeam ? PetViewModel.SlotNames[System.Array.IndexOf(p.Team, d.Id)] : "";
            levelCost.text = !owned ? "" : level >= PetRules.MaxLevel ? "Top level" : PetRules.FoodForLevel(level) + " Pet Food (" + a.food + ")";
            starCost.text = !owned ? "" : !starOpen ? "Most stars" : o.shards + "/" + shards + " shards\n" + gold.ToString("N0", System.Globalization.CultureInfo.InvariantCulture) + " G";
            if (AstralJournalArt.MusicBox) RefreshMusic(d, a);
            shownState = State();
        }

        static int FirstOwned(AccountState a)
        {
            if (a != null) for (int i = 0; i < PetConfig.All.Length; i++) if (a.OwnsPet(PetConfig.All[i].Id)) return i;
            return PetConfig.All.Length - 1; // nothing owned yet: the top species shows as a goal
        }

        bool Owned(out PetDef d, out PlayerState p)
        {
            p = PetActions.Me;
            AccountState a = PetActions.Account;
            d = PetConfig.ByIndex(selected);
            if (p != null && d != null && a != null && a.OwnsPet(d.Id)) return true;
            Say(d == null ? "Pick a pet first." : "You do not own " + d.Name + " yet.");
            return false;
        }

        /// <summary>Not in the team: the first open empty slot (Combat, Support, Stat). In the team: leaves its slot.</summary>
        void SetToTeam()
        {
            PetDef d; PlayerState p;
            if (!Owned(out d, out p)) return;
            int at = System.Array.IndexOf(p.Team, d.Id);
            if (at >= 0) { PetActions.Send(InvOp.PetEquip, PetRules.EncodeSlot(at, -1)); Refresh(); return; }
            for (int slot = 0; slot < PetRules.TeamSize; slot++)
            {
                if (p.Team[slot] != "" || p.Level < PetRules.SlotUnlockLevel[slot]) continue;
                PetActions.Send(InvOp.PetEquip, PetRules.EncodeSlot(slot, PetConfig.IndexOf(d)));
                Refresh();
                return;
            }
            Say("Team full: tap a team pet, then Remove it first.");
        }

        void LevelUp()
        {
            PetDef d; PlayerState p;
            if (Owned(out d, out p)) { PetActions.Send(InvOp.PetLevelUp, (byte)selected); Refresh(); }
        }

        void StarUp()
        {
            PetDef d; PlayerState p;
            if (Owned(out d, out p)) { PetActions.Send(InvOp.PetStarUp, (byte)selected); Refresh(); }
        }

        void Say(string text) { msg.text = text; msgLeft = 3f; }
    }
}
