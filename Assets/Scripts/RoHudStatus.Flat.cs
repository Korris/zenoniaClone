using UnityEngine;
using UnityEngine.UI;

namespace ZenoniaProto
{
    /// <summary>
    /// RoHudStatus, flat PC kit (mockup docs/reference/ui/hud-redesign-261223/hud-mech/hud-flat-pc-r3-chatgpt.png, 1 px = 0.68 units): the round
    /// portrait in its thin ring with a small gear (e09-01) beside a flat cream status plate (e09-00): hero name left + "Lv. N" pill right on the top
    /// row, then HP / MP / EXP rows (icon, label, bar with "cur/max" or "0.0%" centred). Same data and refresh as the other looks (RoHudStatus.Refresh).
    /// Units are from the block's top-left (safe area corner + AstralHudFlat.StatusX/Y); every number below is the mockup measure x 0.68.
    /// </summary>
    public sealed partial class RoHudStatus
    {
        const float FlRingW = 100f, FlRingH = 102.5f, FlRingY = 1.4f, FlDisc = 0.84f; // e09-01 is 160x164; its hole ~82 %: the clip disc a hair larger
        const float FlPlateX = 72f, FlPlateW = 262f, FlPlateH = 103.4f;             // plate with its gears (e09-00 452x145); body = x 97..311
        const float FlNameX = 112f, FlNameW = 133f, FlRowY = 44.9f, FlRowPitch = 21.4f;
        const float FlLvX = 250f, FlLvY = 4.5f, FlLvW = 56f, FlLvH = 21f;
        const float FlIconX = 107f, FlIconSize = 17.7f, FlLabelX = 128f, FlLabelW = 36f, FlBarX = 165f, FlBarW = 138f, FlBarH = 15f;
        const float FlBuffX = 100f, FlBuffY = 108f;

        void BuildFlat(RectTransform safe)
        {
            Root = UiKit.Rect(safe, "RoHudStatus", AstralHudFlat.StatusX, AstralHudFlat.StatusY, FlPlateX + FlPlateW, AstralHudFlat.StatusHeight);
            // plate first (the ring overlaps its left gear). Slice: border 0.37 x short side keeps both gears whole in the end borders.
            RectTransform plate = RoHud.TopLeftBox(Root, "Plate", FlPlateX, 0f, FlPlateW, FlPlateH);
            AstralHud.Slice(plate, AstralHudArt.FlatStatusPlate, 0.37f, 37.8f);

            heroName = AstralHud.Txt(RoHud.TopLeftBox(Root, "Name", FlNameX, 4f, FlNameW, 22f), "", 17, AstralHudFlat.Ink, TextAnchor.MiddleLeft, true, false);
            RectTransform lv = RoHud.TopLeftBox(Root, "Level", FlLvX, FlLvY, FlLvW, FlLvH);
            AstralHud.Slice(lv, AstralHudArt.FlatLevelPill, 0.45f, FlLvH * 0.5f);
            level = AstralHud.Txt(UiKit.Fill(lv, "Text"), "Lv. 1", 12, AstralHudFlat.Ink, TextAnchor.MiddleCenter, true, false);

            // Portrait: clip disc + the class's animal head / live layered hero, the ring on top.
            RectTransform ring = RoHud.TopLeftBox(Root, "Portrait", 0f, FlRingY, FlRingW, FlRingH);
            float d = FlRingW * FlDisc;
            RectTransform maskBox = RoHud.TopLeftBox(ring, "MaskBox", (FlRingW - d) * 0.5f, (FlRingH - d) * 0.5f, d, d);
            RectTransform m = RoHudPortraits.Frame(maskBox, true);
            face = UiKit.Fill(m, "Face").gameObject.AddComponent<Image>();
            face.raycastTarget = false;
            face.rectTransform.localScale = new Vector3(0.88f, 0.88f, 1f);
            face.rectTransform.anchoredPosition = new Vector2(0f, -3f);
            portrait = new HeroAnimalPortrait(face);
            live = RoHudPortraits.Make(m, 0);
            AstralHud.Fill(ring, "Ring", AstralHudArt.FlatPortraitRing);
            NameTags.Occlude(ring); NameTags.Occlude(plate);

            string[] caption = { "HP", "MP", "EXP" };
            string[] fills = { AstralHudArt.FlatBarHp, AstralHudArt.FlatBarMp, AstralHudArt.FlatBarExp };
            string[] icons = { "paper/bag/icon-stat-hp", "paper/bag/icon-stat-mp", "paper/kit/star-full" }; // painted heart / drop / gold star
            var bars = new AstralHudBar[3];
            var values = new Text[3];
            for (int i = 0; i < 3; i++)
            {
                float cy = FlRowY + i * FlRowPitch;
                Image ic = UiKit.Icon(Root, caption[i] + "Icon", FlIconX, cy - FlIconSize * 0.5f, FlIconSize);
                ic.sprite = AstralHudFlat.Icon(icons[i]);
                if (ic.sprite == null && i == 2) ic.sprite = AstralCompassArt.Get(AstralHudArt.StarGem); // first capture: no paper star loaded -> the kit's star
                ic.enabled = ic.sprite != null;
                AstralHud.Txt(RoHud.TopLeftBox(Root, caption[i] + "Label", FlLabelX, cy - 8f, FlLabelW, 16f), caption[i], 13, AstralHudFlat.Ink, TextAnchor.MiddleLeft, true, false);
                bars[i] = new AstralHudBar(Root, caption[i] + "Bar", FlBarX, cy - FlBarH * 0.5f, FlBarW, FlBarH, AstralHudArt.FlatBarTrack, fills[i]);
                values[i] = AstralHud.Txt(UiKit.Fill(bars[i].Root, "Value"), "", 11, Color.white, TextAnchor.MiddleCenter);
            }
            hpText = values[0]; mpText = values[1]; expText = values[2];
            setHp = bars[0].Set; setMp = bars[1].Set; setExp = bars[2].Set;
            relayout = () => { };

            StatusIcons = RoHud.TopLeftBox(Root, "StatusIcons", FlBuffX, FlBuffY, FlBarX + FlBarW - FlBuffX, IconSize);
            buffs = new HudBuffRow(StatusIcons, 0f, 0f, IconSize, true);
        }
    }
}
