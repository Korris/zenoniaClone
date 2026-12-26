using UnityEngine;
using UnityEngine.UI;

namespace ZenoniaProto
{
    /// <summary>
    /// Mobile half of AstralHudBottom ("Dual Arc Combat", mockup hud-final-mobile-chatgpt.png, 1 px = 0.75 units): joystick bottom-left,
    /// big Attack bottom-right with the 8 skills on two arcs round it (inner 4 = loadout 1-4, outer 4 = 5-8, bottom to top; all visible, no
    /// paging), the small dash under Attack, AUTO + the two potions left of the arcs. Positions are from the bottom-right corner (the
    /// `right` group, scaled on narrow screens); the Star Journal button sits between the joystick and AUTO (AstralHudBottom.Fit).
    /// Touch targets are 58 / 62 / 72 / 120 units (>= 44).
    /// </summary>
    public sealed partial class AstralHudBottom
    {
        /// <summary>Width from the right edge to the left end of AUTO (unscaled): the journal button keeps left of it.</summary>
        const float MobileRightW = 571f;
        const float SlotSize = 58f, InnerR = 96f, OuterR = 158f, AttackSize = 120f;
        static readonly Vector2 AttackAt = new Vector2(-169f, 199f);
        static readonly float[] InnerAngles = { 240f, 200f, 160f, 120f }, OuterAngles = { 152f, 122f, 92f, 62f }; // degrees round Attack (0 = right, 90 = up)

        void BuildMobile()
        {
            BuildJoystick();
            journal = new AstralHudJournalButton(safe, RoHud.BottomLeft);
            journal.Root.anchoredPosition = new Vector2(400f, Bottom); // Fit() places it between the joystick and AUTO

            RectTransform attack = RoHud.Box(right, "Attack", RoHud.BottomRight, AttackAt.x, AttackAt.y, AttackSize, AttackSize);
            bool ex = AstralHudArt.Explorer; // explorer kit: whole painted attack button + its pressed art (swords baked in)
            Image attackBase = AstralHud.Fill(attack, "Base", ex ? AstralHudArt.AttackButton : AstralHudArt.SlotRing);
            attackBase.raycastTarget = true;
            if (!ex) AstralHud.Put(attack, "Swords", AstralHudArt.SwordsIcon, RoHud.Mid, 0f, 0f, AttackSize * 0.52f, AttackSize * 0.52f);
            PaperHudPress.Hold(attack.gameObject, GameKey.Attack, down =>
            {
                if (ex) attackBase.sprite = AstralCompassArt.Get(down ? AstralHudArt.AttackPressed : AstralHudArt.AttackButton);
                else attackBase.color = down ? new Color(0.78f, 0.84f, 1f) : Color.white;
            });
            NameTags.Occlude(attack);

            for (int i = 0; i < slots.Length; i++)
            {
                float a = (i < 4 ? InnerAngles[i] : OuterAngles[i - 4]) * Mathf.Deg2Rad, r = i < 4 ? InnerR : OuterR;
                var s = slots[i] = new AstralHudSkillSlot(right, "Skill" + i, RoHud.BottomRight, AttackAt.x + Mathf.Cos(a) * r, AttackAt.y + Mathf.Sin(a) * r, SlotSize);
                NameTags.Occlude(s.Root);
                var sw = s.Root.gameObject.AddComponent<SwipeDetector>();
                sw.onTap = () => { if (s.HasSkill) SkillMagazine.CastRequested(s.SkillIndex); };
                // Ground skills: tap = smart cast, hold 150 ms + drag = aim, release = cast, drag back onto the button = cancel (as the old arc)
                sw.onAimStart = p => s.HasSkill && GroundAimInput.TouchBegin(s.SkillIndex, p);
                sw.onAimDrag = GroundAimInput.TouchDrag;
                sw.onAimEnd = GroundAimInput.TouchEnd;
                sw.onAimCancel = GroundAimInput.Cancel;
                sw.onPress = () => s.Root.localScale = new Vector3(0.92f, 0.92f, 1f);
                sw.onRelease = () => s.Root.localScale = Vector3.one;
            }

            // Dash: small, under Attack's lower right (the space above it is the arcs).
            RectTransform dash = RoHud.Box(right, "Dash", RoHud.BottomRight, AttackAt.x + 42f, AttackAt.y - 73f, 40f, 40f);
            AstralHud.Fill(dash, "Base", AstralHudArt.Explorer ? AstralHudArt.DashButton : AstralHudArt.SlotRing).raycastTarget = true;
            if (!AstralHudArt.Explorer) AstralHud.Put(dash, "Icon", AstralHudArt.DashIcon, RoHud.Mid, 1f, 0f, 16f, 16f);
            PaperHudPress.Tap(dash.gameObject, () => TouchControls.Press(GameKey.Dash));
            NameTags.Occlude(dash);

            autoState = AutoAt(right, RoHud.BottomRight, -535f, 99f, 72f, out autoBase);
            hpCount = PotionAt(right, RoHud.BottomRight, "HpPotion", -452f, 99f, true, out hpIcon);
            mpCount = PotionAt(right, RoHud.BottomRight, "MpPotion", -378f, 99f, false, out mpIcon);
        }

        /// <summary>Left joystick (TouchJoystick feeds the four direction GameKeys): painted base, four arrow heads, the knob.</summary>
        void BuildJoystick()
        {
            const float Size = 150f, KnobSize = 56f, Travel = 40f, CentreX = 131f, CentreY = 210f;
            RectTransform zone = UiKit.Fill(safe, "JoystickZone");
            zone.anchorMin = zone.anchorMax = zone.pivot = Vector2.zero;
            zone.anchoredPosition = Vector2.zero;
            zone.sizeDelta = new Vector2(CentreX * 2f + 20f, CentreY * 2f);
            TouchControls.Img(zone, null, Color.clear, true); // invisible, catches the touches around the base
            RectTransform b = RoHud.Box(zone, "Base", RoHud.BottomLeft, CentreX, CentreY, Size, Size);
            AstralHud.Fill(b, "Disc", AstralHudArt.JoyBase).color = new Color(1f, 1f, 1f, 0.8f);
            float o = Size * 0.33f;
            AstralHud.Put(b, "Up", AstralHudArt.JoyUp, RoHud.Mid, 0f, o, 20f, 20f);
            AstralHud.Put(b, "Down", AstralHudArt.JoyDown, RoHud.Mid, 0f, -o, 20f, 20f);
            AstralHud.Put(b, "Left", AstralHudArt.JoyLeft, RoHud.Mid, -o, 0f, 20f, 20f);
            AstralHud.Put(b, "Right", AstralHudArt.JoyRight, RoHud.Mid, o, 0f, 20f, 20f);
            NameTags.Occlude(b); // see-through: a label under it would show through
            RectTransform knob = RoHud.Box(b, "Knob", RoHud.Mid, 0f, 0f, KnobSize, KnobSize);
            Image k = knob.gameObject.AddComponent<Image>();
            k.sprite = AstralCompassArt.Get(AstralHudArt.JoyKnob);
            k.preserveAspect = true; k.raycastTarget = false; k.enabled = k.sprite != null;
            zone.gameObject.AddComponent<TouchJoystick>().Init(b, knob, Travel, (u, r, d, l) =>
            {
                TouchControls.SetHeld(GameKey.Up, u); TouchControls.SetHeld(GameKey.Right, r);
                TouchControls.SetHeld(GameKey.Down, d); TouchControls.SetHeld(GameKey.Left, l);
            });
        }
    }
}
