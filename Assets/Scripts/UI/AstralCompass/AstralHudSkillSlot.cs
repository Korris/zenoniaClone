using UnityEngine;
using UnityEngine.UI;
using ZenoniaProto.Rpg;

namespace ZenoniaProto
{
    /// <summary>
    /// One skill slot of the Astral Compass HUD: the skill icon clipped to a disc inside the painted slot ring (s07-04). Same states and
    /// data as RoHudSkillSlot's hotbar look: ready, cooldown (radial sweep + seconds), short of MP (dimmed icon + "MP"), not learned
    /// (dimmed), empty (faint ring). Bind(loadout index) on a loadout change, Live(hero) every frame. The press flash (PressedAt) grows the ring.
    /// </summary>
    public sealed class AstralHudSkillSlot
    {
        const float DiscFrac = 0.70f; // the ring's navy disc is ~70 % of the art box
        static readonly Color SweepColor = new Color(0.1f, 0.05f, 0.25f, 0.62f), NoMpIcon = new Color(0.62f, 0.7f, 0.85f, 0.9f), LockedIcon = new Color(0.6f, 0.6f, 0.65f, 1f);

        public readonly RectTransform Root;
        public float PressedAt = -1f;
        readonly Image icon, sweep, ring;
        readonly Text cdText, mpText;
        SkillDef def;
        bool locked, shownPressed;
        int mpCost, shownTenths = -1, shownLook = -1;

        public bool HasSkill { get { return def != null; } }
        public int SkillIndex { get { return def != null ? def.Index : -1; } }

        /// <summary>`flat` = the flat PC kit's square slot (e09-13 drawn UNDER the icon, square clip, square cooldown sweep); false = the round ring look.</summary>
        public AstralHudSkillSlot(Transform parent, string name, Vector2 corner, float x, float y, float size, bool flat = false)
        {
            Root = RoHud.Box(parent, name, corner, x, y, size, size);
            TouchControls.Img(Root, null, Color.clear, true); // the touch target
            RectTransform disc;
            if (flat)
            {
                ring = AstralHud.Fill(Root, "Slot", AstralHudArt.FlatSkillSlot); // here "ring" = the slot base: it flashes on a press and fades when empty
                ring.preserveAspect = false;
                disc = UiKit.Fill(Root, "Disc", size * 0.1f); // the cream rim of the art is ~8 % of the box
                disc.gameObject.AddComponent<RectMask2D>();
            }
            else
            {
                disc = UiKit.Fill(Root, "Disc", size * (1f - DiscFrac) * 0.5f);
                Image back = disc.gameObject.AddComponent<Image>();
                back.sprite = AstralCompassArt.Get(AstralHudArt.Explorer ? AstralHudArt.SkillBack : AstralHudArt.PortraitDisc); // explorer: stitched leather disc
                back.color = AstralHudArt.Explorer ? Color.white : new Color(0.1f, 0.16f, 0.34f, 1f);
                back.raycastTarget = false;
                disc.gameObject.AddComponent<Mask>().showMaskGraphic = true;
            }
            icon = UiKit.Fill(disc, "Icon").gameObject.AddComponent<Image>();
            icon.preserveAspect = true; icon.raycastTarget = false;
            sweep = UiKit.Fill(disc, "Sweep").gameObject.AddComponent<Image>();
            sweep.sprite = flat ? ProceduralSprites.White(false) : AstralCompassArt.Get(AstralHudArt.PortraitDisc); // flat: a square sweep
            sweep.type = Image.Type.Filled; sweep.fillMethod = Image.FillMethod.Radial360; sweep.fillOrigin = (int)Image.Origin360.Top; sweep.fillClockwise = false;
            sweep.color = SweepColor; sweep.raycastTarget = false; sweep.enabled = false;
            if (!flat) ring = AstralHud.Fill(Root, "Ring", AstralHudArt.SkillRing);
            cdText = AstralHud.Txt(UiKit.Fill(Root, "Cd"), "", Mathf.RoundToInt(size * 0.26f), Color.white, TextAnchor.MiddleCenter);
            mpText = AstralHud.Txt(RoHud.Box(Root, "NoMp", new Vector2(0.5f, 0f), 0f, size * 0.2f, size, 14f), "MP", 10, new Color(0.65f, 0.85f, 1f), TextAnchor.MiddleCenter);
            mpText.gameObject.SetActive(false);
        }

        /// <summary>Shows loadout entry `index` (a tree skill index, or -1 for an empty slot).</summary>
        public void Bind(int index)
        {
            PlayerState p = RpgSession.Player;
            SkillDef d = p != null && index >= 0 ? SkillTable.Get(p.ClassId, index) : null;
            locked = d != null && index != FortuneMachine.Slot && p.Skills[index] <= 0;
            def = locked ? null : d;
            shownTenths = -1; shownLook = -1; shownPressed = false;
            cdText.text = "";
            sweep.enabled = false;
            mpText.gameObject.SetActive(false);
            icon.sprite = d != null ? SkillIcons.Get(d) : null;
            icon.enabled = icon.sprite != null;
            icon.color = locked ? LockedIcon : Color.white;
            ring.color = d != null ? Color.white : new Color(1f, 1f, 1f, 0.5f);
            if (def != null) mpCost = SkillCooldowns.DevFreeMp ? 0 : def.MpAt(def.Index == FortuneMachine.Slot ? 1 : p.Skills[def.Index]); // same cost as the cast
        }

        public void Live(HeroController hero)
        {
            bool pressed = Time.unscaledTime - PressedAt < 0.15f;
            if (pressed != shownPressed) { shownPressed = pressed; ring.rectTransform.localScale = pressed ? new Vector3(1.1f, 1.1f, 1f) : Vector3.one; }
            if (def == null) return;
            float left = hero.SkillCdLeftMs(def.Index);
            bool enoughMp = hero.Mp >= mpCost, cooling = left > 0f;
            int look = (cooling ? 1 : 0) + (enoughMp ? 0 : 2);
            if (look != shownLook)
            {
                shownLook = look;
                icon.color = enoughMp ? Color.white : NoMpIcon;
                sweep.enabled = cooling;
                mpText.gameObject.SetActive(!enoughMp);
            }
            if (cooling) sweep.fillAmount = Mathf.Clamp01(left / Mathf.Max(1f, def.CooldownMs));
            int tenths = cooling ? Mathf.CeilToInt(left / 100f) : 0;
            if (tenths == shownTenths) return;
            shownTenths = tenths;
            cdText.text = tenths > 0 ? PaperSkillSlot.Seconds(tenths) : "";
        }
    }
}
