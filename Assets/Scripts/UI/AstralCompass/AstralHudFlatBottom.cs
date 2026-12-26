using UnityEngine;
using UnityEngine.UI;
using ZenoniaProto.Rpg;

namespace ZenoniaProto
{
    /// <summary>
    /// Bottom cluster of the flat PC HUD (mockup hud-flat-pc-r3-chatgpt.png, 1 px = 0.68 units): Q / E potion slots with key caps above and the
    /// count inside, the long skill tray with 8 square slots (digit caps above), the AUTO button with its V cap, the Star Journal launcher.
    /// The chat panel at the left is RoHudChatPanelFlat (it sizes itself with the same AstralHudFlat.Row). Same logic as AstralHudBottom: potions
    /// hold GameKey.HpPotion / MpPotion, skills go through SkillMagazine.CastRequested (digit keys flash the slot like a click), AUTO through
    /// AutoBattle.Toggle, the journal through StarJournal. The cluster is anchored to the bottom-right and scales as one (AstralHudFlat.Row).
    /// All x positions are mockup px from the journal plate's right edge (x 1652), see X().
    /// </summary>
    public sealed class AstralHudFlatBottom
    {
        const float EdgePx = 1652f, SlotSize = 43.5f, SlotPitchPx = 74f, TrayCx = 970f, TrayCy = 42.8f;
        static readonly Color OnText = RoSoftTheme.Hex("#FFF6DF");

        readonly RectTransform safe, cluster;
        readonly AstralHudSkillSlot[] slots = new AstralHudSkillSlot[SkillLoadout.Slots];
        readonly AstralHudJournalButton journal;
        readonly Image hpIcon, mpIcon, autoBase;
        readonly Text hpCount, mpCount, autoState;
        int version = int.MinValue, shownHp = -1, shownMp = -1;
        bool shownAuto;
        float shownW = -1f;
        HeroClassDef cls;

        /// <summary>x (units, negative = left) of a mockup column centre `px`, from the cluster's right edge.</summary>
        static float X(float px) { return -(EdgePx - px) * AstralHudFlat.U; }

        public AstralHudFlatBottom(RectTransform safe)
        {
            this.safe = safe;
            cluster = RoHud.Box(safe, "FlatCluster", RoHud.BottomRight, 0f, 0f, 1f, 1f);
            cluster.pivot = RoHud.BottomRight;
            cluster.anchoredPosition = new Vector2(-AstralHudFlat.ClusterRight, 0f);
            hpCount = Potion(true, 519f, out hpIcon);
            mpCount = Potion(false, 607f, out mpIcon);
            BuildTray();
            autoState = Auto(out autoBase);
            journal = new AstralHudJournalButton(cluster, RoHud.BottomRight, -92f, AstralHudFlat.ChatBottom + 21.5f);
        }

        /// <summary>Potion slot 55 x 54 (cream square e09-16), flask in the middle, count at its bottom, Q / E cap on the top edge.</summary>
        Text Potion(bool hp, float cx, out Image icon)
        {
            RectTransform b = RoHud.Box(cluster, hp ? "HpPotion" : "MpPotion", RoHud.BottomRight, X(cx), 40f, 55f, 54f);
            AstralHud.Fill(b, "Plate", AstralHudArt.FlatPotionSlot).raycastTarget = true; // raycast: a tap never reaches the world
            icon = AstralHud.Put(b, "Flask", hp ? AstralHudArt.FlaskHp : AstralHudArt.FlaskMp, RoHud.Mid, 0f, 5f, 30f, 30f);
            Text count = AstralHud.Txt(RoHud.Box(b, "Count", new Vector2(0.5f, 0f), 0f, 9f, 48f, 14f), "0", 13, AstralHudFlat.Ink, TextAnchor.MiddleCenter, true, false);
            GameKey key = hp ? GameKey.HpPotion : GameKey.MpPotion;
            PaperHudPress.Hold(b.gameObject, key);
            AstralHudFlat.KeyCap(b, new Vector2(0.5f, 1f), 0f, 3f, InputAdapter.KeyLabel(key));
            NameTags.Occlude(b);
            return count;
        }

        /// <summary>The tray (e09-14, plain long panel) with 8 square slots; digit caps sit on the slots' top edge, poking over the tray.</summary>
        void BuildTray()
        {
            RectTransform tray = RoHud.Box(cluster, "SkillTray", RoHud.BottomRight, X(TrayCx), TrayCy, 410.7f, 54.4f);
            AstralHud.Slice(tray, AstralHudArt.FlatSkillTray, 0.2f, 10.6f, true); // raycast: a click on the tray is never an attack
            NameTags.Occlude(tray);
            for (int i = 0; i < slots.Length; i++)
            {
                float cx = TrayCx + (i - 3.5f) * SlotPitchPx;
                var s = slots[i] = new AstralHudSkillSlot(cluster, "Skill" + i, RoHud.BottomRight, X(cx), TrayCy, SlotSize, true);
                NameTags.Occlude(s.Root);
                PaperHudPress.Tap(s.Root.gameObject, () => { if (s.HasSkill) { s.PressedAt = Time.unscaledTime; SkillMagazine.CastRequested(s.SkillIndex); } });
                AstralHudFlat.KeyCap(s.Root, RoHud.Mid, 0f, SlotSize * 0.5f + 10f, (i + 1).ToString(), 16f);
            }
        }

        /// <summary>AUTO 56 x 44: cream (OFF e09-17) or olive (ON e09-18) 9-slice base, "AUTO" over the state word, V cap on top. Tap = AutoBattle.Toggle.</summary>
        Text Auto(out Image baseImage)
        {
            RectTransform b = RoHud.Box(cluster, "Auto", RoHud.BottomRight, X(1331f), 36.3f, 56f, 44f);
            baseImage = AstralHud.Slice(b, AstralHudArt.FlatAutoOff, 0.3f, 13f, true);
            AstralHud.Txt(RoHud.Box(b, "Caption", RoHud.Mid, 0f, 8f, 52f, 14f), "AUTO", 13, AstralHudFlat.Ink, TextAnchor.MiddleCenter, true, false);
            Text state = AstralHud.Txt(RoHud.Box(b, "State", RoHud.Mid, 0f, -7f, 52f, 14f), "OFF", 13, AstralHudFlat.Ink, TextAnchor.MiddleCenter, true, false);
            PaperHudPress.Tap(b.gameObject, () => AutoBattle.Toggle(GameSession.Hero));
            AstralHudFlat.KeyCap(b, new Vector2(0.5f, 1f), 0f, 3f, InputAdapter.KeyLabel(GameKey.AutoToggle));
            NameTags.Occlude(b);
            return state;
        }

        void ShowAuto(bool on)
        {
            autoBase.sprite = AstralCompassArt.Sliced(on ? AstralHudArt.FlatAutoOn : AstralHudArt.FlatAutoOff, 0.3f);
            autoState.text = on ? "ON" : "OFF";
            autoState.color = on ? OnText : AstralHudFlat.Ink; // olive base when ON: cream words
            autoBase.rectTransform.Find("Caption").GetComponent<Text>().color = autoState.color;
        }

        static void ShowPotion(PlayerState p, bool hp, Image icon, Text count, ref int shownCount)
        {
            int n = p.PotionCount(hp, p.QuickPotionSize(hp));
            if (n == shownCount) return;
            shownCount = n;
            count.text = n.ToString();
            icon.color = n > 0 ? Color.white : new Color(0.6f, 0.6f, 0.66f, 0.6f);
        }

        /// <summary>Scales the cluster for the safe-area width (AstralHudFlat.Row: the chat panel takes what it leaves).</summary>
        void Fit(float w)
        {
            float s;
            AstralHudFlat.Row(w, out s);
            cluster.localScale = new Vector3(s, s, 1f);
        }

        public void Tick(HeroController hero, PlayerState p, float dt)
        {
            float w = safe.rect.width;
            if (Mathf.Abs(w - shownW) > 0.5f) { shownW = w; Fit(w); }
            int v = SkillMagazine.Version();
            if (hero.Class != cls || v != version)
            {
                cls = hero.Class; version = v;
                for (int i = 0; i < slots.Length; i++) slots[i].Bind(p != null ? p.Loadout[i] : -1);
            }
            for (int i = 0; i < slots.Length; i++)
            {
                if (InputAdapter.RoDigitPressedAt[i] > slots[i].PressedAt) slots[i].PressedAt = InputAdapter.RoDigitPressedAt[i]; // digit key: same flash as a click
                slots[i].Live(hero);
            }
            if (AutoBattle.On != shownAuto) { shownAuto = AutoBattle.On; ShowAuto(shownAuto); }
            if (p == null) return;
            ShowPotion(p, true, hpIcon, hpCount, ref shownHp);
            ShowPotion(p, false, mpIcon, mpCount, ref shownMp);
        }

        /// <summary>Badge dot refresh: runs also while a window hides the HUD.</summary>
        public void TickBadges(PlayerState p, float dt) { journal.Tick(p, dt); }
    }
}
