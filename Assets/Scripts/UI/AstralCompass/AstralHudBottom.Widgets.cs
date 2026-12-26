using UnityEngine;
using UnityEngine.UI;
using ZenoniaProto.Rpg;

namespace ZenoniaProto
{
    /// <summary>Potion slots and the AUTO button of AstralHudBottom (both screens use the same builders; only the anchor differs).</summary>
    public sealed partial class AstralHudBottom
    {
        static readonly Color AutoOnTint = new Color(0.62f, 1f, 0.66f, 1f);
        static readonly Color OnText = AstralHudArt.Explorer ? RoSoftTheme.Hex("#FFF1D3") : new Color(0.62f, 1f, 0.55f), OffText = AstralHudArt.Explorer ? RoSoftTheme.Hex("#FFF1D3") : new Color(0.85f, 0.88f, 0.95f);

        Text Potion(RectTransform parent, string name, float x, bool hp, out Image icon)
        {
            return PotionAt(parent, BottomCentre, name, x, Bottom + 32f, hp, out icon);
        }

        Text Auto(RectTransform parent, float x, float size, out Image baseImage)
        {
            return AutoAt(parent, BottomCentre, x, Bottom + size * 0.5f, size, out baseImage);
        }

        /// <summary>
        /// Potion slot 62 x 64 (s09-01 plate, red / blue flask s08-07 / 08, count on its lower edge); holds GameKey.HpPotion / MpPotion like
        /// the old buttons. PC adds the Q / E key cap on the top edge. Returns the count text.
        /// </summary>
        Text PotionAt(RectTransform parent, Vector2 corner, string name, float x, float y, bool hp, out Image icon)
        {
            RectTransform b = RoHud.Box(parent, name, corner, x, y, 62f, 64f);
            AstralHud.Fill(b, "Plate", AstralHudArt.PotionSlot).raycastTarget = true; // raycast: a tap never reaches the world
            icon = AstralHud.Put(b, "Flask", hp ? AstralHudArt.FlaskHp : AstralHudArt.FlaskMp, RoHud.Mid, 0f, 6f, 36f, 36f);
            Text count = AstralHud.Txt(RoHud.Box(b, "Count", BottomCentre, 0f, 11f, 56f, 16f), "0", 13, AstralHud.PlateText, TextAnchor.MiddleCenter, true, AstralHud.PlateOutline);
            GameKey key = hp ? GameKey.HpPotion : GameKey.MpPotion;
            PaperHudPress.Hold(b.gameObject, key);
            AstralHud.KeyCap(b, new Vector2(0.5f, 1f), 0f, 3f, InputAdapter.KeyLabel(key));
            NameTags.Occlude(b);
            return count;
        }

        /// <summary>AUTO: round navy base (s08-06) with the AUTO swords (s08-12), "AUTO" and the ON / OFF state; PC key cap V on top. Tap = AutoBattle.Toggle.</summary>
        Text AutoAt(RectTransform parent, Vector2 corner, float x, float y, float size, out Image baseImage)
        {
            RectTransform b = RoHud.Box(parent, "Auto", corner, x, y, size, size);
            bool ex = AstralHudArt.Explorer;
            // Explorer kit: two whole painted buttons (teal = ON, grey-brown = OFF, swords baked in), swapped by ShowAuto; the words sit on the lower half
            baseImage = AstralHud.Fill(b, "Base", ex ? AstralHudArt.AutoOff : AstralHudArt.AutoBase);
            baseImage.raycastTarget = true;
            if (!ex) AstralHud.Put(b, "Icon", AstralHudArt.AutoIcon, RoHud.Mid, 0f, size * 0.2f, size * 0.36f, size * 0.36f);
            AstralHud.Txt(RoHud.Box(b, "Caption", RoHud.Mid, 0f, ex ? -size * 0.1f : -size * 0.06f, size * 0.8f, 14f), "AUTO", Mathf.RoundToInt(size * 0.17f), Color.white, TextAnchor.MiddleCenter);
            Text state = AstralHud.Txt(RoHud.Box(b, "State", RoHud.Mid, 0f, ex ? -size * 0.26f : -size * 0.23f, size * 0.8f, 14f), "OFF", Mathf.RoundToInt(size * 0.17f), OffText, TextAnchor.MiddleCenter);
            PaperHudPress.Tap(b.gameObject, () => AutoBattle.Toggle(GameSession.Hero));
            AstralHud.KeyCap(b, new Vector2(0.5f, 1f), 0f, 3f, InputAdapter.KeyLabel(GameKey.AutoToggle));
            NameTags.Occlude(b);
            return state;
        }

        void ShowAuto(bool on)
        {
            if (AstralHudArt.Explorer) autoBase.sprite = AstralCompassArt.Get(on ? AstralHudArt.AutoOn : AstralHudArt.AutoOff);
            else autoBase.color = on ? AutoOnTint : Color.white;
            autoState.text = on ? "ON" : "OFF";
            autoState.color = on ? OnText : OffText;
        }

        /// <summary>Count of the potion size the quick key would drink; the flask dims at 0.</summary>
        static void ShowPotion(PlayerState p, bool hp, Image icon, Text count, ref int shownCount)
        {
            int n = p.PotionCount(hp, p.QuickPotionSize(hp));
            if (n == shownCount) return;
            shownCount = n;
            count.text = n.ToString();
            icon.color = n > 0 ? Color.white : new Color(0.6f, 0.6f, 0.66f, 0.6f);
        }
    }
}
