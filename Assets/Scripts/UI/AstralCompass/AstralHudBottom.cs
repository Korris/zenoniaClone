using UnityEngine;
using UnityEngine.UI;
using ZenoniaProto.Rpg;

namespace ZenoniaProto
{
    /// <summary>
    /// Bottom of the Astral Compass HUD (mockups hud-final-pc / hud-final-mobile, docs/reference/ui/hud-redesign-261223/).
    /// PC (RoHud.Pc): [HP Q][MP E] [Star Journal] [AUTO V] in a centre cluster, the 2 x 4 skill block (keys 1-8, no attack button, no
    /// joystick, no skill 9 slot) bottom-right. Mobile: joystick left, big Attack with the 8 skills on two arcs round it (no paging),
    /// small dash, AUTO + potions beside, the Star Journal button left of them (no key labels). All logic is the old HUD's: potions hold
    /// GameKey.HpPotion / MpPotion, skills go through SkillMagazine.CastRequested, AUTO through AutoBattle, the journal through StarJournal.
    /// Partial: .Widgets (potion, AUTO), .Mobile (joystick, attack, arcs).
    /// Units: canvas 640 high; the centre cluster / right block scale together on narrow screens (Fit).
    /// </summary>
    public sealed partial class AstralHudBottom
    {
        static readonly Vector2 BottomCentre = new Vector2(0.5f, 0f);
        const float Bottom = 8f;

        readonly RectTransform safe, centre, right;
        readonly bool pc;
        readonly AstralHudSkillSlot[] slots = new AstralHudSkillSlot[SkillLoadout.Slots];
        AstralHudJournalButton journal;
        Image hpIcon, mpIcon, autoBase;
        Text hpCount, mpCount, autoState;
        int version = int.MinValue, shownHp = -1, shownMp = -1;
        bool shownAuto;
        float shownW = -1f;
        HeroClassDef cls;

        public AstralHudBottom(RectTransform safe)
        {
            this.safe = safe;
            pc = RoHud.Pc;
            right = RoHud.Box(safe, "AstralRight", RoHud.BottomRight, 0f, 0f, 1f, 1f);
            right.pivot = RoHud.BottomRight;
            if (pc)
            {
                centre = RoHud.Box(safe, "AstralCentre", BottomCentre, 0f, 0f, 1f, 1f);
                centre.pivot = BottomCentre;
                hpCount = Potion(centre, "HpPotion", -219f, true, out hpIcon);
                mpCount = Potion(centre, "MpPotion", -153f, false, out mpIcon);
                journal = new AstralHudJournalButton(centre, BottomCentre);
                journal.Root.anchoredPosition = new Vector2(0f, Bottom);
                autoState = Auto(centre, 156f, 70f, out autoBase);
                BuildPcSkills();
            }
            else BuildMobile();
        }

        /// <summary>PC: plate + 2 rows x 4 slots (1-4 above 5-8) at the bottom-right, key caps on the slots' lower edge.</summary>
        void BuildPcSkills()
        {
            const float PlateW = 258f, PlateH = 120f, Right = 18f, Size = 56f, PitchX = 62f, PitchY = 56f;
            RectTransform plate = RoHud.Box(right, "SkillPlate", RoHud.BottomRight, -(Right + PlateW * 0.5f), Bottom + PlateH * 0.5f, PlateW, PlateH);
            AstralHud.Slice(plate, AstralHudArt.SkillPlate, 0.45f, PlateH * 0.5f, true); // raycast: a click on the plate is never an attack
            NameTags.Occlude(plate);
            for (int i = 0; i < slots.Length; i++)
            {
                int col = i % 4, row = i / 4;
                float x = -(Right + PlateW * 0.5f) + (col - 1.5f) * PitchX, y = Bottom + PlateH * 0.5f + (row == 0 ? 1f : -1f) * PitchY * 0.5f;
                var s = slots[i] = new AstralHudSkillSlot(right, "Skill" + i, RoHud.BottomRight, x, y, Size);
                NameTags.Occlude(s.Root);
                PaperHudPress.Tap(s.Root.gameObject, () => { if (s.HasSkill) { s.PressedAt = Time.unscaledTime; SkillMagazine.CastRequested(s.SkillIndex); } });
                AstralHud.KeyCap(s.Root, BottomCentre, 0f, 3f, (i + 1).ToString(), 16f);
            }
        }

        /// <summary>Scales the clusters for the safe-area width (PC: AstralHud.PcRow; mobile: the right cluster, then the journal button between).</summary>
        void Fit(float w)
        {
            if (pc)
            {
                float s;
                AstralHud.PcRow(w, out s);
                centre.localScale = new Vector3(s, s, 1f);
                right.localScale = new Vector3(s, s, 1f);
                return;
            }
            float k = Mathf.Clamp((w - 418f) / MobileRightW, 0.7f, 1f);
            right.localScale = new Vector3(k, k, 1f);
            float x = Mathf.Min(w * 0.5f - 40f, w - MobileRightW * k - 12f - 95f);
            journal.Root.anchoredPosition = new Vector2(Mathf.Max(x, 213f + 95f), Bottom);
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
                if (pc && InputAdapter.RoDigitPressedAt[i] > slots[i].PressedAt) slots[i].PressedAt = InputAdapter.RoDigitPressedAt[i]; // digit key: same flash as a click
                slots[i].Live(hero);
            }
            if (AutoBattle.On != shownAuto) { shownAuto = AutoBattle.On; ShowAuto(shownAuto); }
            if (p == null) return;
            ShowPotion(p, true, hpIcon, hpCount, ref shownHp);
            ShowPotion(p, false, mpIcon, mpCount, ref shownMp);
        }

        /// <summary>Badge dot refresh: runs also while a window hides the HUD (see AstralHudJournalButton.Tick).</summary>
        public void TickBadges(PlayerState p, float dt) { journal.Tick(p, dt); }
    }
}
