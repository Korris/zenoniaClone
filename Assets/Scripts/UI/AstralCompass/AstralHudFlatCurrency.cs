using UnityEngine;
using UnityEngine.UI;
using ZenoniaProto.Rpg;

namespace ZenoniaProto
{
    /// <summary>
    /// Top-right currency row of the flat PC HUD (mockup: gold 100,000 [+], star gem 0 [+]). ONE plate (e09-23, 450x73) that already has the coin
    /// painted at its left end and the star gem in its middle, so no separate icons: the gold amount sits right of the coin, the gem amount right
    /// of the gem, each followed by a square "+" button. Drawn at the art's own aspect (234 x 38 units), so it is narrower than the mockup's two
    /// long pills. Both "+" open the Star Gem Center (online only; offline they are dimmed and do nothing), as in AstralHudCurrency.
    /// </summary>
    public sealed class AstralHudFlatCurrency
    {
        const float W = AstralHudFlat.CurrencyW, H = AstralHudFlat.CurrencyH, PlusSize = 22f;
        readonly Text goldText, gemText;
        readonly Image goldPlus, gemPlus;
        int shownGold = -1, shownGems = -1, shownOnline = -1;

        public AstralHudFlatCurrency(RectTransform safe)
        {
            RectTransform root = RoHud.Box(safe, "FlatCurrency", RoHud.TopRight, -(AstralHudFlat.RightGap + W * 0.5f), -AstralHudFlat.CurrencyY, W, H);
            AstralHud.Fill(root, "Plate", AstralHudArt.FlatCurrencyPlate).raycastTarget = true; // a click on the plate never attacks
            NameTags.Occlude(root);
            // x measured on the art (coin ends at 13 %, the gem spans 52..64 % of the width): amounts between, "+" at the end of each half
            goldText = Amount(root, "Gold", 65f - W * 0.5f, 50f); // first capture: at 61 / 58 wide "100,000" touched the coin
            gemText = Amount(root, "Gem", 175f - W * 0.5f, 46f);
            goldPlus = Plus(root, "GoldPlus", 105f - W * 0.5f);
            gemPlus = Plus(root, "GemPlus", 214f - W * 0.5f);
        }

        static Text Amount(RectTransform root, string name, float x, float w)
        {
            Text t = AstralHud.Txt(RoHud.Box(root, name, RoHud.Mid, x, 0f, w, H - 8f), "0", 16, AstralHudFlat.Ink, TextAnchor.MiddleCenter, true, false);
            t.resizeTextForBestFit = true; t.resizeTextMinSize = 10; t.resizeTextMaxSize = 16;
            return t;
        }

        static Image Plus(RectTransform root, string name, float x)
        {
            return AstralHudFlat.SquareButton(root, name, RoHud.Mid, x, 0f, PlusSize, "+", 17, () => { if (StarGemUi.Online) StarGemUi.OpenCenter(); });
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
            Color c = on == 1 ? Color.white : new Color(0.7f, 0.7f, 0.7f, 0.7f);
            gemPlus.color = c; goldPlus.color = c;
        }
    }
}
