using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using ZenoniaProto.Rpg;
using W = ZenoniaProto.InventoryRoWidgets;

namespace ZenoniaProto
{
    /// <summary>
    /// The 5 pack cards of the Star Gem Center (StarGemPacks.All). Card (mockup 306 x 478 px): glass frame, red "First Purchase x2" ribbon over its top,
    /// the pack art, the gem amount with the icon, the blue "Bonus: +N" plate, the cream "First purchase: +N" plate and the mint price button.
    /// The ribbon and the cream plate go once the server reports that pack's first purchase as used (StarGemPacks.FirstPurchaseUsed).
    /// Price = the store's localized string when phase 02 provides it, else the VND fallback; the button calls StarGemPacks.Purchase or says "coming soon".
    /// </summary>
    public sealed partial class StarGemCenterWindow
    {
        sealed class PackCard
        {
            public StarGemPack Pack;
            public GameObject Ribbon, FirstPlate;
            public Text Price, First;
            public Image Buy, Bonus;
        }

        readonly List<PackCard> packCards = new List<PackCard>();
        float buyLock; // Time.unscaledTime until which a second tap is ignored (a purchase is starting)

        void BuildPacks()
        {
            for (int i = 0; i < StarGemPacks.All.Length; i++) packCards.Add(BuildPack(StarGemPacks.All[i], X(42f + i * 321.5f), Y(290f)));
        }

        PackCard BuildPack(StarGemPack pack, float x, float y)
        {
            var c = new PackCard { Pack = pack };
            float w = D(306f), h = D(478f);
            RectTransform card = W.Img(window, "Pack-" + pack.Sku, x, y, w, h, "star-gem-card").rectTransform;
            W.Img(card, "Art", (w - 150f) * 0.5f, 54f, 150f, 104f, pack.Art);

            // amount: [icon] gap 6 [number], centred as one group
            Text amount = W.Txt(card, "Amount", 0f, 166f, w, 32f, StarGemPacks.Number(pack.BaseGems), 26, StarGemUi.Navy, TextAnchor.MiddleLeft);
            RoHud.Heavy(amount, 1f);
            float tw = amount.preferredWidth, ic = 30f, start = (w - ic - 6f - tw) * 0.5f;
            W.Img(card, "Gem", start, 167f, ic, ic, StarGemUi.Icon);
            amount.rectTransform.anchoredPosition = new Vector2(start + ic + 6f, -166f);
            amount.rectTransform.sizeDelta = new Vector2(tw + 6f, 32f);

            if (pack.Bonus > 0)
            {
                Image bonus = W.Img(card, "Bonus", (w - 150f) * 0.5f, 200f, 150f, 28f, "star-gem-bonus-plate");
                StarGemUi.Round(bonus, 28f);
                c.Bonus = bonus;
                Text bt = W.Txt(bonus.transform, "Text", 0f, 0f, 150f, 28f, "Bonus: +" + StarGemPacks.Number(pack.Bonus), 14, Color.white, TextAnchor.MiddleCenter);
                StarGemUi.ButtonRim(bt, new Color(0.1f, 0.3f, 0.6f, 0.6f));
            }

            Image first = W.Img(card, "FirstPlate", (w - 194f) * 0.5f, 233f, 194f, 34f, "star-gem-first-plate");
            StarGemUi.Round(first, 34f);
            c.First = W.Txt(first.transform, "Text", 0f, 0f, 194f, 34f, "First purchase:  +" + StarGemPacks.Number(pack.BaseGems), 15, RoSoftTheme.Hex("#6B3B12"), TextAnchor.MiddleCenter);
            c.FirstPlate = first.gameObject;

            Image buy;
            c.Price = StarGemUi.LabelButton(card, "Buy", (w - 188f) * 0.5f, 279f, 188f, 44f, "btn-mint", null, "", 19, Color.white, () => Buy(pack), out buy);
            StarGemUi.ButtonRim(c.Price, new Color(0.05f, 0.35f, 0.3f, 0.7f));
            c.Buy = buy;

            // ribbon last: it lies over the card's top edge
            Image ribbon = W.Img(card, "Ribbon", (w - 200f) * 0.5f, -10f, 200f, 64f, "star-gem-ribbon");
            Text rt = W.Txt(ribbon.transform, "Text", 0f, 4f, 200f, 30f, "First Purchase x2", 15, Color.white, TextAnchor.MiddleCenter);
            RoHud.Heavy(rt, 1f);
            StarGemUi.ButtonRim(rt, new Color(0.55f, 0.1f, 0.1f, 0.7f));
            c.Ribbon = ribbon.gameObject;
            return c;
        }

        void RefreshPacks()
        {
            foreach (PackCard c in packCards)
            {
                bool x2 = StarGemPacks.FirstBonusAvailable(c.Pack);
                c.Ribbon.SetActive(x2);
                c.FirstPlate.SetActive(x2);
                if (c.Bonus != null) // ChatGPT review P1: the regular bonus does not stack with x2, so it is muted while x2 applies
                {
                    c.Bonus.color = new Color(1f, 1f, 1f, x2 ? 0.5f : 1f);
                    foreach (Outline o in c.Bonus.GetComponentsInChildren<Outline>()) o.enabled = !x2; // a faded rim smudges the small text
                    foreach (Text t in c.Bonus.GetComponentsInChildren<Text>()) t.color = x2 ? StarGemUi.Navy * new Color(1f, 1f, 1f, 0.55f) : Color.white;
                }
                c.Price.text = StarGemPacks.PriceLabel(c.Pack);
            }
        }

        /// <summary>A pack's price button. No payment path yet (phase 02): says so. Otherwise starts the store purchase once (double taps ignored for 2 s).</summary>
        void Buy(StarGemPack pack)
        {
            if (Time.unscaledTime < buyLock) return;
            if (!StarGemUi.Online) { RpgHud.Toast("Star Gem: online only", new Color(1f, 0.7f, 0.5f)); return; }
            if (!StarGemPacks.CanPurchase) { RpgHud.Toast("Top-up coming soon", new Color(0.7f, 0.85f, 1f)); return; }
            buyLock = Time.unscaledTime + 2f;
            StarGemPacks.Purchase(pack.Sku);
        }

        /// <summary>Capture hook: presses a pack's buy button as a tap does.</summary>
        internal static void TestBuy(int index) { if (IsOpen && index >= 0 && index < StarGemPacks.All.Length) instance.Buy(StarGemPacks.All[index]); }
    }
}
