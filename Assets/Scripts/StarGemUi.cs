using UnityEngine;
using UnityEngine.UI;
using ZenoniaProto.Net;
using ZenoniaProto.Rpg;
using W = ZenoniaProto.InventoryRoWidgets;

namespace ZenoniaProto
{
    /// <summary>
    /// Shared pieces of the Star Gem UI (plan 261206-1545 phase 03, RO Soft Fantasy mockups docs/reference/ui/star-gem-shop/fantasy/):
    /// the currency pill (gold / Star Gem, the gem one with the mint "+"), the blue window header with its round badge, and the
    /// "Account Bound / Cannot be Traded / Cannot be Converted to Gold / Online Only" box. All art = ChatGPT sheets star-gem-a/b/c
    /// (Tools/ui-ro-soft-sheets/star-gem-*.json, Assets/ArtLibrary/ui/star-gem/src); text and numbers are drawn by the game.
    /// Star Gem is online only (user 06/12): offline the "+" and the balance tap are disabled and say "Online only".
    /// </summary>
    public static class StarGemUi
    {
        /// <summary>The ONE Star Gem icon (master design, every size scales this piece).</summary>
        public const string Icon = "star-gem-icon";
        public static readonly Color Mint = RoSoftTheme.Hex("#2E9E8A"), Coral = RoSoftTheme.Hex("#B94350"), Navy = RoSoftTheme.Hex("#1E3562");
        public static readonly string[] Restrictions = { "Account Bound.", "Cannot be Traded.", "Cannot be Converted to Gold.", "Online Only." };

        /// <summary>Star Gem can be topped up / spent only with the online server.</summary>
        public static bool Online { get { return ForceOnline || !NetMode.IsOffline; } }

        /// <summary>Capture only (--star-gem-online): draws the online look in an offline capture run. Purchases still go through the real (offline = refused) path.</summary>
        internal static bool ForceOnline;

        public static int Gems(PlayerState p) { return p != null && p.Account != null ? p.Account.Gems : 0; }

        /// <summary>HUD "+" / balance tap and the shop pills: opens the Star Gem Center online, else says why not.</summary>
        public static void OpenCenter()
        {
            if (!Online) { RpgHud.Toast("Star Gem: online only", new Color(1f, 0.7f, 0.5f)); return; }
            StarGemCenterWindow.Open();
        }

        /// <summary>Sliced pill art drawn `h` high keeps half-circle ends (its caps scaled to the art height).</summary>
        public static void Round(Image i, float h)
        {
            if (i != null && i.sprite != null && i.type == Image.Type.Sliced && h > 0f) i.pixelsPerUnitMultiplier = i.sprite.rect.height / h;
        }

        public sealed class Pill
        {
            public RectTransform Root;
            public Image Back, Icon, Plus;
            public Text Value;
            public Button PlusButton, Tap;

            /// <summary>Online: mint "+", tappable; offline: grey "+", taps only explain.</summary>
            public void SetOnline(bool on)
            {
                if (Plus != null) W.SetArt(Plus, on ? "star-gem-plus" : "star-gem-plus-off");
            }
        }

        /// <summary>
        /// A currency pill at (x, y) (UiKit top-left coordinates), w x h: white glass capsule, the coin / gem icon at its left end, the number right-aligned
        /// (box: padding h*0.12, icon h-4, gap 6), and for the gem pill the round "+" at its right end. `onTap` = tapping the pill or the "+" (null = not tappable).
        /// </summary>
        public static Pill CurrencyPill(Transform parent, string name, float x, float y, float w, float h, bool gem, bool plus, System.Action onTap, int fontSize)
        {
            var p = new Pill();
            p.Back = W.Img(parent, name, x, y, w, h, "star-gem-pill", onTap != null);
            Round(p.Back, h);
            p.Root = p.Back.rectTransform;
            float ic = h - 2f, pad = 4f; // ChatGPT review 1: the gem sits inside the pill
            p.Icon = W.Img(p.Root, "Icon", 2f, 1f, ic, ic, gem ? Icon : null);
            if (!gem) { LootSprites.CoinOn(p.Icon); p.Icon.rectTransform.sizeDelta = new Vector2(h - 4f, h - 4f); p.Icon.rectTransform.anchoredPosition = new Vector2(5f, -2f); } // 2 px in from the left end (ChatGPT review 2)
            float plusS = plus ? h - 4f : 0f, right = plus ? plusS + pad + 6f : h * 0.45f;
            p.Value = W.Txt(p.Root, "Value", ic + 4f, 0f, w - ic - 4f - right, h, "0", fontSize, W.Ink, TextAnchor.MiddleCenter);
            RoHud.Heavy(p.Value, 1f);
            if (plus)
            {
                p.Plus = W.Img(p.Root, "Plus", w - plusS - 3f, 2f, plusS, plusS, "star-gem-plus", true);
                if (onTap != null) p.PlusButton = W.Clickable(p.Plus, () => onTap());
            }
            if (onTap != null) p.Tap = W.Clickable(p.Back, () => onTap());
            return p;
        }

        /// <summary>Window header (mockup): the blue capsule with the white title, the round badge overlapping its left end. Returns the title.</summary>
        public static Text Header(Transform parent, float x, float y, float w, float h, string badge, string title, int size)
        {
            Image cap = W.Img(parent, "HeaderCapsule", x + h * 0.55f, y + h * 0.12f, w - h * 0.55f, h * 0.76f, "star-gem-header");
            Round(cap, h * 0.76f);
            W.Img(parent, "HeaderBadge", x, y, h, h, badge);
            Text t = W.Txt(cap.transform, "Title", h * 0.55f, 0f, w - h * 1.3f, h * 0.76f, title, size, Color.white, TextAnchor.MiddleLeft);
            RoHud.Heavy(t, 1f);
            Outline o = t.gameObject.AddComponent<Outline>();
            o.effectColor = new Color(0.07f, 0.2f, 0.45f, 0.6f);
            o.effectDistance = new Vector2(1f, -1.2f);
            return t;
        }

        /// <summary>
        /// The restriction box: white section, the round "i", then the 4 lines with green ticks, in `cols` columns (1 = list, 2 = the Center's two pairs).
        /// Box model: padding 12, icon 34, gap 14, line height `lineH`, tick 18 + gap 8.
        /// </summary>
        public static RectTransform RestrictionBox(Transform parent, float x, float y, float w, float h, int cols, float lineH, int fontSize, string heading = null)
        {
            RectTransform box = W.Img(parent, "Restrictions", x, y, w, h, "bag-section").rectTransform;
            const float pad = 12f, icon = 34f, gap = 14f, tick = 18f;
            W.Img(box, "Info", pad, (h - icon) * 0.5f, icon, icon, "wanted-icon-info");
            int rows = (Restrictions.Length + cols - 1) / cols;
            float headH = heading != null ? lineH + 2f : 0f;
            float left = pad + icon + gap, colW = (w - left - pad) / cols, top = (h - rows * lineH - headH) * 0.5f + headH;
            if (heading != null) RoHud.Heavy(W.Txt(box, "Heading", left, top - headH, w - left - pad, headH, heading, fontSize + 1, Navy), 1f); // ChatGPT review: say whose rules these are
            for (int i = 0; i < Restrictions.Length; i++)
            {
                int c = i / rows, r = i % rows;
                float lx = left + c * colW, ly = top + r * lineH;
                W.Img(box, "Tick" + i, lx, ly + (lineH - tick) * 0.5f, tick, tick, "star-gem-check");
                W.Txt(box, "Line" + i, lx + tick + 8f, ly, colW - tick - 8f, lineH, Restrictions[i], fontSize, W.Ink);
            }
            return box;
        }

        /// <summary>A labelled button on a kit button piece (btn-mint, btn-sky, btn-ivory ...), optional icon left of the caption, both centred as one group.</summary>
        public static Text LabelButton(Transform parent, string name, float x, float y, float w, float h, string piece, string icon, string caption, int size, Color color, System.Action onTap, out Image img)
        {
            img = W.Img(parent, name, x, y, w, h, piece, true);
            float ic = icon != null ? h * 0.52f : 0f, g = icon != null ? 8f : 0f;
            Text t = W.Txt(img.transform, "Caption", 0f, 0f, w, h, caption, size, color, TextAnchor.MiddleCenter);
            RoHud.Heavy(t, 1f);
            if (icon != null)
            {
                float tw = t.preferredWidth, startX = (w - ic - g - tw) * 0.5f;
                W.Img(img.transform, "Icon", startX, (h - ic) * 0.5f, ic, ic, icon);
                t.rectTransform.anchoredPosition = new Vector2(startX + ic + g, 0f);
                t.rectTransform.sizeDelta = new Vector2(tw + 4f, h);
                t.alignment = TextAnchor.MiddleLeft;
            }
            if (onTap != null) W.Clickable(img, () => onTap());
            return t;
        }

        /// <summary>White caption rim for text on mint / sky / coral buttons.</summary>
        public static void ButtonRim(Text t, Color rim)
        {
            Outline o = t.gameObject.AddComponent<Outline>();
            o.effectColor = rim;
            o.effectDistance = new Vector2(1f, -1.2f);
        }
    }
}
