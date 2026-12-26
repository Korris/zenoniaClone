using UnityEngine;
using UnityEngine.UI;
using ZenoniaProto.Rpg;

namespace ZenoniaProto
{
    /// <summary>
    /// Top-right currency row of the Astral Compass HUD (mockup: gold pill, Star Gem pill, each with a "+"): navy capsule (s05-02) with the
    /// coin / gem icon overlapping its left end, the amount centred, the cream "+" (s05-03) in its right end. The gem pill + its "+" open
    /// the Star Gem Center (online only; offline the "+" is dimmed and does nothing). The gold "+" also opens the Star Gem Center (the
    /// game has no separate gold shop; ask if it should do something else). Row right edge = 30 left of the minimap's centre.
    /// </summary>
    public sealed class AstralHudCurrency
    {
        const float PillW = 142f, PillH = 32f, Gap = 10f, Top = 7f, PlusSize = 28f, IconSize = 40f;
        readonly Text goldText, gemText;
        readonly Image gemPlus, goldPlus;
        int shownGold = -1, shownGems = -1, shownOnline = -1;

        public AstralHudCurrency(RectTransform safe)
        {
            float right = RoHud.MinimapRight + AstralHud.MapBox * 0.5f - 30f; // pills end here, units from the right edge
            RectTransform root = RoHud.Box(safe, "AstralCurrency", RoHud.TopRight, -(right + PillW + Gap * 0.5f), -(Top + PillH * 0.5f), PillW * 2f + Gap, PillH);
            goldText = Pill(root, "Gold", -(PillW + Gap) * 0.5f, AstralHudArt.Coin, out goldPlus);
            gemText = Pill(root, "Gem", (PillW + Gap) * 0.5f, AstralHudArt.StarGem, out gemPlus);
        }

        /// <summary>One pill centred at x of `root`: plate, icon (left, overlapping), amount, "+" button (right). Returns the amount text.</summary>
        static Text Pill(RectTransform root, string name, float x, string icon, out Image plus)
        {
            RectTransform pill = RoHud.Box(root, name, RoHud.Mid, x, 0f, PillW, PillH);
            AstralHud.Slice(pill, AstralHudArt.CurrencyPlate, 0.45f, PillH * 0.5f, true);
            AstralHud.Put(pill, "Icon", icon, RoHud.Mid, -PillW * 0.5f + 12f, 1f, IconSize, IconSize);
            RectTransform amount = RoHud.Box(pill, "Amount", RoHud.Mid, 2f, 0f, PillW - IconSize - PlusSize - 16f, PillH);
            Text t = AstralHud.Txt(amount, "0", 16, AstralHud.PlateText, TextAnchor.MiddleCenter, true, AstralHud.PlateOutline);
            RectTransform hit = RoHud.Box(pill, "PlusHit", RoHud.Mid, PillW * 0.5f - 22f, 0f, 44f, 44f); // 44 touch target, 28 art
            TouchControls.Img(hit, null, Color.clear, true);
            plus = AstralHud.Put(hit, "Plus", AstralHudArt.Plus, RoHud.Mid, 0f, 0f, PlusSize, PlusSize);
            PaperHudPress.Tap(hit.gameObject, () => { if (StarGemUi.Online) StarGemUi.OpenCenter(); });
            NameTags.Occlude(pill);
            return t;
        }

        public void Tick(PlayerState p)
        {
            if (p == null) return;
            if (p.Gold != shownGold) { shownGold = p.Gold; goldText.text = StarGemPacks.Number(p.Gold); }
            int g = StarGemUi.Gems(p);
            if (g != shownGems) { shownGems = g; gemText.text = StarGemPacks.Number(g); }
            int on = StarGemUi.Online ? 1 : 0;
            if (on == shownOnline) return;
            shownOnline = on;
            Color c = on == 1 ? Color.white : new Color(0.55f, 0.55f, 0.6f, 0.8f);
            gemPlus.color = c; goldPlus.color = c;
        }
    }
}
