using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace ZenoniaProto
{
    /// <summary>
    /// Flat PC HUD ("HUD PC R3", ChatGPT design approved by the user 23/12/2026: flat design, thin borders, chat box with tabs bottom-left,
    /// horizontal skill bar 1-8 bottom, rectangular minimap): shared geometry + small builders. Mockup:
    /// docs/reference/ui/hud-redesign-261223/hud-mech/hud-flat-pc-r3-chatgpt.png (1671x941), 1 mockup px = U = 0.68 canvas units (canvas 640 high).
    /// On = the PC profile with the flat kit installed (AstralHudArt.Flat); the mobile layout never reads anything here.
    /// Art ids live in AstralHudArt (Flat* roles). Words on the cream plates are dark brown ink #594237 with no outline.
    /// </summary>
    public static class AstralHudFlat
    {
        public const float U = 0.68f;

        /// <summary>The flat layout is in use (Astral HUD on, flat kit installed and not switched off, PC profile).</summary>
        public static bool On { get { return AstralHud.On && AstralHudArt.Flat && RoHud.Pc; } }

        public static readonly Color Ink = RoSoftTheme.Hex("#594237");

        // ---- top-left status (units from the safe area's top-left) ----
        public const float StatusX = 20f * U, StatusY = 18f * U;
        /// <summary>Right edge of the status plate (gear tip included) from the safe area's left; menu / boss bar stay right of it.</summary>
        public const float StatusRight = StatusX + 336f;
        /// <summary>Height of the status block incl. the buff icon row (the party list starts under it).</summary>
        public const float StatusHeight = 138f;

        // ---- top-right column (units from the safe area's top-right) ----
        public const float RightGap = 12f;                    // = RoHud.MinimapRight
        public const float CurrencyW = 234f, CurrencyH = 38f, CurrencyY = 23f;
        public const float MapW = 170f, MapH = 114f, MapTop = 52f, MapInset = 7f;
        /// <summary>Space the + / - zoom buttons take left of the frame (RoHud.MinimapSize adds it so the boss bar keeps clear).</summary>
        public const float ZoomColumn = 34f;
        public const float PlaqueY = 178.5f, PlaqueH = 31f, OfflineY = 205f, OfflineW = 129f, OfflineH = 22f;
        public const float WantedTop = 223f, WantedW = 166f, WantedH = 32f;

        // ---- bottom row: the chat panel (left) and the cluster (potions, skill tray, AUTO, Star Journal; right) ----
        public const float ChatW = 304f, ChatH = 124.4f, ChatMinW = 200f, ChatLeft = 12.2f, ChatBottom = 15.6f;
        public const float ClusterW = 797f, ClusterRight = 13f, ClusterGap = 10f;

        /// <summary>
        /// Bottom row for a safe area `safeW` wide. The cluster (mockup x 480..1652) keeps the right edge; at 16:9 chat + cluster fill the
        /// width exactly as the mockup. Narrower: the chat panel gives up width first (never under ChatMinW), then the cluster scales down
        /// (never under 0.6) so chat, potions, tray, AUTO and journal never overlap. Returns the chat width; `scale` = the cluster's.
        /// </summary>
        public static float Row(float safeW, out float scale)
        {
            float chat = Mathf.Clamp(safeW - ChatLeft - ClusterGap - ClusterRight - ClusterW, ChatMinW, ChatW);
            scale = Mathf.Clamp((safeW - ChatLeft - chat - ClusterGap - ClusterRight) / ClusterW, 0.6f, 1f);
            return chat;
        }

        // ---- icons that exist outside the e-kit (paper set, painted) ----
        static readonly Dictionary<string, Sprite> icons = new Dictionary<string, Sprite>();

        /// <summary>Painted icon under Resources/Sprites/ui/ (e.g. "paper/bag/icon-stat-hp"); null when missing.</summary>
        public static Sprite Icon(string path)
        {
            Sprite s;
            if (icons.TryGetValue(path, out s)) return s;
            Texture2D t = Resources.Load<Texture2D>("Sprites/ui/" + path);
            if (t != null) { t.wrapMode = TextureWrapMode.Clamp; s = Sprite.Create(t, new Rect(0, 0, t.width, t.height), new Vector2(0.5f, 0.5f), 100f); }
            icons[path] = s;
            return s;
        }

        /// <summary>
        /// 9-slice with its own border per axis (left/right = fx x width, top/bottom = fy x height of the art), drawn so the horizontal border
        /// is `cornerUnits` wide. For long pieces with a painted end (Offline dot).
        /// </summary>
        public static Image SliceXY(RectTransform rt, string id, float fx, float fy, float cornerUnits, bool raycast = false)
        {
            Image i = rt.GetComponent<Image>();
            if (i == null) i = rt.gameObject.AddComponent<Image>();
            Sprite s = AstralCompassArt.SlicedXY(id, fx, fy);
            i.sprite = s;
            i.raycastTarget = raycast;
            i.enabled = s != null;
            if (s != null)
            {
                i.type = Image.Type.Sliced;
                i.pixelsPerUnitMultiplier = Mathf.Max(0.01f, s.border.x / Mathf.Max(1f, cornerUnits));
            }
            return i;
        }

        /// <summary>Small flat key cap ("Q", "B", "1") centred at (x, y) from `corner`; nothing for an unbound key. `parent` keeps its own scale.</summary>
        public static void KeyCap(Transform parent, Vector2 corner, float x, float y, string key, float w = 17f)
        {
            if (string.IsNullOrEmpty(key)) return;
            float h = w * 0.82f;
            Image cap = AstralHud.Put((RectTransform)parent, "Key", AstralHudArt.FlatKeyCap, corner, x, y, w, h);
            cap.preserveAspect = false;
            Text t = AstralHud.Txt(UiKit.Fill(cap.transform, "Label"), key, key.Length > 1 ? 8 : 11, Ink, TextAnchor.MiddleCenter, true, false);
            t.horizontalOverflow = HorizontalWrapMode.Overflow;
        }

        /// <summary>
        /// Square button of the flat kit (base e09-22 + a text symbol "+", "-", "M"), `size` units, centred at (x, y) from `corner`, with a tap action.
        /// Returns the base image (tint it to dim).
        /// </summary>
        public static Image SquareButton(Transform parent, string name, Vector2 corner, float x, float y, float size, string symbol, int fontSize, Action tap)
        {
            RectTransform rt = RoHud.Box(parent, name, corner, x, y, size, size);
            Image b = rt.gameObject.AddComponent<Image>();
            b.sprite = AstralCompassArt.Sliced(AstralHudArt.FlatSquareButton, 0.3f);
            b.type = Image.Type.Sliced;
            b.pixelsPerUnitMultiplier = b.sprite != null ? b.sprite.border.x / (size * 0.3f) : 1f;
            b.raycastTarget = true;
            b.enabled = b.sprite != null;
            if (!string.IsNullOrEmpty(symbol))
            {
                Text t = AstralHud.Txt(UiKit.Fill(rt, "Symbol"), symbol, fontSize, Ink, TextAnchor.MiddleCenter, true, false);
                t.horizontalOverflow = HorizontalWrapMode.Overflow;
            }
            if (tap != null) PaperHudPress.Tap(rt.gameObject, tap);
            NameTags.Occlude(rt);
            return b;
        }

        /// <summary>Child of `parent` stretched between two anchors with pixel-offset margins (so it follows a parent whose width changes).</summary>
        public static RectTransform Edge(Transform parent, string name, Vector2 anchorMin, Vector2 anchorMax, Vector2 offsetMin, Vector2 offsetMax)
        {
            RectTransform rt = UiKit.Fill(parent, name);
            rt.anchorMin = anchorMin; rt.anchorMax = anchorMax;
            rt.offsetMin = offsetMin; rt.offsetMax = offsetMax;
            return rt;
        }
    }
}
