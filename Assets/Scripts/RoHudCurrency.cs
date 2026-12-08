using UnityEngine;
using UnityEngine.UI;
using ZenoniaProto.Rpg;
using W = ZenoniaProto.InventoryRoWidgets;

namespace ZenoniaProto
{
    /// <summary>
    /// The currency group of the RO Soft HUD (Star Gem phase 03, mockup docs/reference/ui/star-gem-shop/fantasy/star-gem-fantasy-1-hud-currency-pills-online-offline.png):
    /// the gold pill (no "+") and the Star Gem pill with the mint "+". Tapping "+" or the gem balance opens the Star Gem Center (online);
    /// offline both are disabled (grey "+") and the "Online only" tag shows under the gem pill. The rest of the HUD is unchanged: the group sits in the free
    /// strip between the status plate and the menu row, centred in it; when the strip is too narrow (4:3, a long map name) it moves under the menu row,
    /// right-aligned to it, and the boss bar moves down under it (BelowMenuBottom).
    /// Sizes: spec 1280x720 (gold 148x34, gem 168x34, gap 10) x 0.889 = canvas units, x RoHud.PcScale on PC.
    /// </summary>
    public sealed class RoHudCurrency
    {
        const float GoldW = 132f, GemW = 149f, H = 30f, Gap = 9f, Top = 14f, StripPad = 10f, HintH = 20f, HintW = 92f;

        /// <summary>Bottom of the group (units under the safe area top) while it sits under the menu row, 0 while it is in the top strip.</summary>
        public static float BelowMenuBottom { get; private set; }

        readonly RectTransform root;
        readonly StarGemUi.Pill gold, gem;
        readonly GameObject hint;
        int shownGold = -1, shownGems = -1;
        int shownOnline = -1;

        public RoHudCurrency(RectTransform safe)
        {
            root = UiKit.Rect(safe, "RoHudCurrency", 0f, Top, GoldW + Gap + GemW, H + 4f + HintH);
            gold = StarGemUi.CurrencyPill(root, "GoldPill", 0f, 0f, GoldW, H, false, false, null, 16);
            gem = StarGemUi.CurrencyPill(root, "GemPill", GoldW + Gap, 0f, GemW, H, true, true, StarGemUi.OpenCenter, 16);
            NameTags.Occlude(gold.Root);
            NameTags.Occlude(gem.Root);
            Image tag = W.Img(root, "OnlineOnly", GoldW + Gap + (GemW - HintW) * 0.5f, H + 4f, HintW, HintH, "bag-pill-white");
            StarGemUi.Round(tag, HintH);
            W.Txt(tag.transform, "Text", 0f, 0f, HintW, HintH, "Online only", 12, W.InkSoft, TextAnchor.MiddleCenter);
            hint = tag.gameObject;
        }

        /// <summary>The pill rects (capture / tests).</summary>
        internal RectTransform GemPill { get { return gem.Root; } }

        /// <summary>
        /// Per frame. `menuLeft` = the menu row's left edge from the safe area's left, `menuRight` = its right edge, `menuBottom` = its bottom
        /// (units under the safe top); `safeW` = safe area width.
        /// </summary>
        public void Tick(PlayerState p, float menuLeft, float menuRight, float menuBottom)
        {
            Place(menuLeft, menuRight, menuBottom);
            if (p == null) return;
            if (p.Gold != shownGold) { shownGold = p.Gold; gold.Value.text = StarGemPacks.Number(p.Gold) + " G"; }
            int g = StarGemUi.Gems(p);
            if (g != shownGems) { shownGems = g; gem.Value.text = StarGemPacks.Number(g); }
            int on = StarGemUi.Online ? 1 : 0;
            if (on != shownOnline)
            {
                shownOnline = on;
                gem.SetOnline(on == 1);
                hint.SetActive(on == 0);
                BelowMenuBottom = BelowMenuBottom > 0f ? Bottom() : 0f;
            }
        }

        float Scale { get { return RoHud.PcScale; } }

        float Bottom() { return root.anchoredPosition.y * -1f + (H + (hint.activeSelf ? 4f + HintH : 0f)) * Scale; }

        void Place(float menuLeft, float menuRight, float menuBottom)
        {
            float s = Scale, w = (GoldW + Gap + GemW) * s, left = RoHud.StatusRight * RoHud.PcScale + StripPad, room = menuLeft - StripPad - left;
            Vector2 pos;
            if (room >= w) { pos = new Vector2(left + (room - w) * 0.5f, -Top); BelowMenuBottom = 0f; }
            else
            {
                pos = new Vector2(menuRight - w, -(menuBottom + 6f));
                root.anchoredPosition = pos;
                BelowMenuBottom = Bottom();
            }
            if ((root.anchoredPosition - pos).sqrMagnitude > 0.25f) root.anchoredPosition = pos;
            if (Mathf.Abs(root.localScale.x - s) > 0.005f) root.localScale = new Vector3(s, s, 1f);
        }
    }
}
