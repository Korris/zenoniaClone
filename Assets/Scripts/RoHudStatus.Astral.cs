using UnityEngine;
using UnityEngine.UI;
using ZenoniaProto.Rpg;

namespace ZenoniaProto
{
    /// <summary>
    /// RoHudStatus, Astral Compass look (mockup docs/reference/ui/hud-redesign-261223/hud-final-pc-chatgpt.png, 1 mockup px = 0.68 units):
    /// the winged portrait ring (s04-00) over the navy status plate (s01-00), the Lv pill (s02-01) beside the ring, HP / MP / EXP rows
    /// (label + painted track / fill + "cur / max" or "68.3%"). Same data and refresh as the classic block (RoHudStatus.Refresh).
    /// Layout in units from the block's top-left (safe area corner + 6, 2): ring 128 x 120, plate 258 x 78 from x 100 (the ring
    /// overlaps its left end), rows 17 high at pitch 20.
    /// </summary>
    public sealed partial class RoHudStatus
    {
        const float AsRingW = 128f, AsRingH = 120f, AsDisc = 84f; // the ring's hole is ~61 % of its width: the disc sits a little under its band
        const float AsPlateX = 100f, AsPlateY = 36f, AsPlateW = 258f, AsPlateH = 78f;
        const float AsLabelX = 138f, AsLabelW = 40f, AsBarX = 180f, AsBarW = 162f, AsBarH = 17f, AsRowTop = 50f, AsRowPitch = 20f;
        const float AsLvX = 124f, AsLvY = 10f, AsLvW = 72f, AsLvH = 26f, AsIconsX = 140f, AsIconsY = 116f;

        static string Num(int n) { return StarGemPacks.Number(n); }

        void BuildAstral(RectTransform safe)
        {
            if (AstralHudFlat.On) { BuildFlat(safe); return; } // flat PC kit: RoHudStatus.Flat.cs
            Root = UiKit.Rect(safe, "RoHudStatus", AstralHud.Margin, 2f, AstralHud.StatusRight - AstralHud.Margin, AstralHud.StatusHeight);
            RectTransform plate = RoHud.TopLeftBox(Root, "Plate", AsPlateX, AsPlateY, AsPlateW, AsPlateH);
            AstralHud.Slice(plate, AstralHudArt.StatusPlate, 0.3f, 18f);

            RectTransform lv = RoHud.TopLeftBox(Root, "Level", AsLvX, AsLvY, AsLvW, AsLvH);
            AstralHud.Slice(lv, AstralHudArt.LevelPill, 0.45f, AsLvH * 0.5f);
            level = AstralHud.Txt(UiKit.Fill(lv, "Text"), "Lv. 1", 15, AstralHud.PlateText, TextAnchor.MiddleCenter, true, AstralHud.PlateOutline);

            // Portrait: navy disc as the clip, the class's animal head (RoHudPortraits), the ring on top.
            RectTransform ring = RoHud.TopLeftBox(Root, "Portrait", 0f, 2f, AsRingW, AsRingH);
            RectTransform maskBox = RoHud.TopLeftBox(ring, "MaskBox", (AsRingW - AsDisc) * 0.5f, (AsRingH - AsDisc) * 0.5f, AsDisc, AsDisc);
            RectTransform m = RoHudPortraits.Frame(maskBox, true);
            face = UiKit.Fill(m, "Face").gameObject.AddComponent<Image>();
            face.raycastTarget = false;
            face.rectTransform.localScale = new Vector3(0.88f, 0.88f, 1f); // a bust, not a face crop
            face.rectTransform.anchoredPosition = new Vector2(0f, -4f);
            portrait = new HeroAnimalPortrait(face);
            live = RoHudPortraits.Make(m, 0);
            AstralHud.Fill(ring, "Ring", AstralHudArt.PortraitRing);
            NameTags.Occlude(ring); NameTags.Occlude(plate); // a hero walking under the HUD: its IMGUI name tag stays off the portrait

            string[] caption = { "HP", "MP", "EXP" };
            string[] fills = { AstralHudArt.BarHp, AstralHudArt.BarMp, AstralHudArt.BarExp };
            var bars = new AstralHudBar[3];
            var values = new Text[3];
            for (int i = 0; i < 3; i++)
            {
                float y = AsRowTop + i * AsRowPitch;
                AstralHud.Txt(RoHud.TopLeftBox(Root, caption[i] + "Label", AsLabelX, y - 2f, AsLabelW, AsBarH + 4f), caption[i], 14, AstralHud.Cream, TextAnchor.MiddleLeft, true, AstralHud.PlateOutline);
                bars[i] = new AstralHudBar(Root, caption[i] + "Bar", AsBarX, y, AsBarW, AsBarH, AstralHudArt.BarTrack, fills[i]);
                values[i] = AstralHud.Txt(UiKit.Fill(bars[i].Root, "Value"), "", 12, Color.white, TextAnchor.MiddleCenter);
            }
            hpText = values[0]; mpText = values[1]; expText = values[2];
            setHp = bars[0].Set; setMp = bars[1].Set; setExp = bars[2].Set;
            relayout = () => { };

            StatusIcons = RoHud.TopLeftBox(Root, "StatusIcons", AsIconsX, AsIconsY, AsBarX + AsBarW - AsIconsX, IconSize);
            buffs = new HudBuffRow(StatusIcons, 0f, 0f, IconSize, true); // RO cells, seconds in a corner badge (poison first)
        }
    }
}
