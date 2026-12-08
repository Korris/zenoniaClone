using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using ZenoniaProto.Rpg;
using W = ZenoniaProto.InventoryRoWidgets;

namespace ZenoniaProto
{
    /// <summary>
    /// Mount Shop centre panel: one card per mount. "Mount Shop" page = the 4 Legendary cards on the first row, the 3 free ones under them (Boar, Galebeak, Stag: free / gold)
    /// (mockup layout); "My Mounts" = only the owned ones, 4 per row. Card = ChatGPT frame (mount-card-legendary / -free) + the mount's
    /// portrait + name + element badge, and under it a white pill with the price, "Owned" or "Equipped". The selected card sits on a gold glow.
    /// </summary>
    public sealed partial class MountShopWindow
    {
        const float CardW = 112f, CardH = 162f, PillH = 30f, ColPitch = 117f, RowPitch = 214f, PadX = 9f, PadY = 16f; // Star Gem phase 03 mockup 2: 4 cards across the 472-wide panel under the filter tabs

        sealed class Card
        {
            public MountDef Mount;
            public RectTransform Root;
            public Image Glow, Frame, Portrait, Badge, PillCoin, PillGem, PillTick;
            public Text Ribbon, Name, PillText, Speed;
        }

        readonly List<Card> cards = new List<Card>();
        RectTransform gridPanel;

        void BuildGrid()
        {
            gridPanel = W.Img(window, "GridPanel", X(283f), Y(195f), D(682f), D(685f), "panel").rectTransform;
            foreach (MountDef m in MountRules.All) cards.Add(BuildCard(m));
        }

        Card BuildCard(MountDef m)
        {
            var c = new Card { Mount = m };
            c.Root = UiKit.Rect(gridPanel, "Card-" + m.Id, 0f, 0f, CardW, CardH + 6f + PillH);
            c.Glow = W.Img(c.Root, "Glow", -7f, -7f, CardW + 14f, CardH + 14f, "bag-slot-selected");
            c.Glow.color = new Color(1f, 1f, 1f, 0.75f); // ChatGPT review: the selected glow 25 % softer
            bool legend = m.IsPremium;
            c.Frame = W.Img(c.Root, "Frame", 0f, 0f, CardW, CardH, legend ? "mount-card-legendary" : "mount-card-free", true);
            c.Frame.preserveAspect = false;
            c.Portrait = W.Img(c.Root, "Portrait", 8f, legend ? 34f : 24f, CardW - 16f, legend ? 78f : 90f, null);
            c.Portrait.sprite = MountShopArt.Portrait(m);
            c.Portrait.preserveAspect = true;
            c.Portrait.enabled = c.Portrait.sprite != null;
            string badge = MountShopArt.Of(m).Badge;
            if (badge != null) c.Badge = W.Img(c.Root, "Badge", CardW - 36f, 88f, 28f, 28f, badge);
            // ribbon: Legendary on the gold-crowned wine ribbon, Free / Gold on the blue tab (text by the game, never painted in)
            c.Ribbon = W.Txt(c.Root, "Ribbon", 0f, legend ? 16f : 2f, CardW, 16f, legend ? "Legendary" : m.Currency == MountCurrency.Gold ? "Gold" : "Free", legend ? 12 : 13, Color.white, TextAnchor.MiddleCenter);
            W.Rim(c.Ribbon);
            // speed at a glance (ChatGPT review P1): "+40%" / "+30%" in the card's upper left, under the ribbon
            c.Speed = W.Txt(c.Root, "Speed", 8f, legend ? 34f : 24f, 60f, 16f, MountShopArt.Speed(m), 13, legend ? Color.white : W.Good, TextAnchor.MiddleLeft);
            if (legend) W.Rim(c.Speed);
            c.Name = W.Txt(c.Root, "Name", 4f, CardH - 46f, CardW - 8f, 40f, m.Name, 15, legend ? Color.white : W.Ink, TextAnchor.MiddleCenter);
            c.Name.horizontalOverflow = HorizontalWrapMode.Wrap;
            c.Name.lineSpacing = 0.85f;
            if (legend) W.Rim(c.Name);
            // price / owned pill (box: padding 6, coin 22, gap 4, text)
            Image pill = W.Img(c.Root, "Pill", 2f, CardH + 6f, CardW - 4f, PillH, "bag-pill-white");
            pill.pixelsPerUnitMultiplier = pill.sprite != null ? pill.sprite.rect.height / (2f * PillH) : 1f;
            c.PillCoin = Coin(W.Img(pill.transform, "Coin", 8f, 5f, 20f, 20f, null));
            c.PillGem = W.Img(pill.transform, "Gem", 8f, 5f, 20f, 20f, MountShopArt.GemIcon);
            c.PillGem.preserveAspect = true;
            c.PillTick = W.Img(pill.transform, "Tick", 8f, 6f, 26f, 18f, "mount-owned-tick");
            c.PillText = W.Txt(pill.transform, "Text", 30f, 0f, CardW - 40f, PillH, "", 14, W.Ink, TextAnchor.MiddleCenter);
            MountDef pick = m;
            W.Clickable(c.Frame, () => Select(pick));
            return c;
        }

        void RefreshGrid(PlayerState p)
        {
            int legendaryCol = 0, freeCol = 0, mineIndex = 0;
            foreach (Card c in cards)
            {
                bool owned = p.OwnsMount(c.Mount.Id), show = (!minePage || owned) && Passes(c.Mount);
                c.Root.gameObject.SetActive(show);
                if (!show) continue;
                int col, row;
                if (minePage) { col = mineIndex % 4; row = mineIndex / 4; mineIndex++; }
                else if (c.Mount.IsPremium) { col = legendaryCol++; row = 0; }
                else { col = freeCol++; row = filter == FilterAll ? 1 : 0; } // Standard alone: its cards take the first row
                c.Root.anchoredPosition = new Vector2(PadX + col * ColPitch, -(PadY + row * RowPitch));
                c.Glow.enabled = c.Mount == selected;
                bool equipped = p.MountPick == c.Mount.Id;
                bool gem = c.Mount.Currency == MountCurrency.StarGem;
                c.PillCoin.enabled = !owned && !gem && c.PillCoin.sprite != null;
                c.PillGem.enabled = !owned && gem && c.PillGem.sprite != null;
                c.PillTick.enabled = owned;
                c.PillText.text = !owned ? MountShopArt.Price(c.Mount) : equipped ? "Equipped" : "Owned";
                c.PillText.color = !owned ? (Affordable(p, c.Mount) ? W.Ink : W.Bad) : W.Good;
            }
        }
    }
}
