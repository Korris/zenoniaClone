using UnityEngine;
using UnityEngine.UI;

namespace ZenoniaProto
{
    /// <summary>
    /// Minimap: the round look of the RO Soft HUD (02-hud.png). While RoHud.Active the square panel becomes a circle under the map /
    /// connection pills: the same baked ground and dots, inside the ChatGPT ring's round mask, centred on the hero and zoomed (Zoom; the
    /// HUD's magnifier zoom button cycles it). The dots keep their map-space places, so only the ground's rect moves. Switching the look back
    /// restores the square panel.
    /// </summary>
    public sealed partial class Minimap
    {
        static readonly float[] Zooms = { 1.6f, 2.4f, 1f };
        static int zoomIndex;
        static readonly Color RoundBack = new Color(0.86f, 0.9f, 0.8f, 1f); // past the map's edge: a soft meadow plate, not a hole

        RectTransform roundMask;
        Image squareFrame;
        GameObject ringGo;
        bool round;

        /// <summary>Zoom of the round minimap (map units per minimap unit).</summary>
        public static float Zoom { get { return Zooms[zoomIndex]; } }

        /// <summary>The "+" button of the RO HUD: next zoom step (wraps).</summary>
        public static void CycleZoom() { zoomIndex = (zoomIndex + 1) % Zooms.Length; }

        /// <summary>Astral Compass "+" / "-" buttons: the next larger (dir &gt; 0) or smaller zoom of the set; stays put at either end.</summary>
        public static void StepZoom(int dir)
        {
            int best = -1;
            for (int i = 0; i < Zooms.Length; i++)
            {
                bool fits = dir > 0 ? Zooms[i] > Zoom : Zooms[i] < Zoom;
                if (!fits) continue;
                if (best < 0 || (dir > 0 ? Zooms[i] < Zooms[best] : Zooms[i] > Zooms[best])) best = i;
            }
            if (best >= 0) zoomIndex = best;
        }

        public static bool CanZoomIn { get { foreach (float z in Zooms) if (z > Zoom) return true; return false; } }
        public static bool CanZoomOut { get { foreach (float z in Zooms) if (z < Zoom) return true; return false; } }

        /// <summary>True when the next CycleZoom zooms in (the HUD's zoom button then shows a magnifier with "+", else with "-").</summary>
        public static bool NextZoomIn { get { return Zooms[(zoomIndex + 1) % Zooms.Length] > Zooms[zoomIndex]; } }

        void TickRoRound(HeroController hero)
        {
            bool want = RoHud.Active;
            if (want != round) SetRound(want);
            if (!round) return;
            RectTransform g = ground.rectTransform;
            float z = Zoom;
            if (g.localScale.x != z) g.localScale = new Vector3(z, z, 1f);
            // The hero at the centre of the circle, except near the map's edges: the view stops there so the map always fills the circle
            // (user 20/11: past the edge the circle showed a big empty plate) and the hero's dot moves off centre instead.
            Vector2 p = -MapPoint(hero.Position) * z;
            bool flat = AstralHudFlat.On; // flat PC kit: a rectangle, so the view stops at the map's edge by half-width / half-height (Minimap.FlatRect.cs)
            g.anchoredPosition = new Vector2(KeepInside(p.x, InnerW * z, flat ? FlatHalfW : DiscRadius), KeepInside(p.y, InnerH * z, flat ? FlatHalfH : DiscRadius));
            KeepDotSize(g, z);
        }

        // Radius of the visible disc: hud-minimap-ring-thin-mask's disc is 274 px of its 299x300 box, drawn over the whole MinimapSize
        // box (fits by its 300 px height; 1 unit under the ring). Sheet L (05/12): the ring band is ~3.7 % of the diameter (was ~9 %).
        // Astral Compass: the ring's hole is MapHole of the box (a hair less, so the ground always covers it).
        static float DiscRadius { get { return AstralHud.On ? RoHud.MinimapSize * 0.5f * AstralHud.MapHole : RoHud.MinimapSize * 0.5f * 274f / 300f + 1f; } }
        static float HeroArrowSize { get { return AstralHud.On ? 18f : 16.5f; } } // 02-hud.png: the arrow ~14 % of the circle
        Sprite roArrow;
        static readonly float[] ArrowAngle = { 180f, 0f, 90f, -90f }; // hero facing down, up, left, right -> the arrow art points up

        /// <summary>
        /// Round look: the hero is 02-hud.png's yellow arrow (ChatGPT hud-minimap-hero-arrow) turned to the hero's facing, untinted.
        /// False on the square look (the blinking dot stays).
        /// </summary>
        bool RoundHero(HeroController hero)
        {
            if (!round || heroImage.sprite == null || heroImage.sprite != roArrow) return false; // cached piece
            if (heroImage.color != Color.white) heroImage.color = Color.white;
            float a = ArrowAngle[Mathf.Clamp(hero.Facing, 0, 3)];
            if (Mathf.Abs(heroDot.localEulerAngles.z - Mathf.Repeat(a, 360f)) > 0.5f) heroDot.localRotation = Quaternion.Euler(0f, 0f, a);
            return true;
        }

        const float RoIconSize = 18f; // 02-hud.png: the shop / house / warp icons are ~14 % of the circle

        /// <summary>Painted icons of the round look (ChatGPT sheet K): warp gate on portals, striped stall on potion sellers, house on the
        /// quest giver. Hidden until SetRound(true); a missing piece builds no pool (the plain dots stay).</summary>
        void BuildRoIcons(Transform map)
        {
            bool a = AstralHud.On;
            roWarpIcons = RoIconPool(map, "RoWarpIcons", a ? AstralHudArt.MapIconWarp : "hud-minimap-icon-warp");
            roShopIcons = RoIconPool(map, "RoShopIcons", a ? AstralHudArt.MapIconShop : "hud-minimap-icon-shop");
            roHouseIcons = RoIconPool(map, "RoHouseIcons", a ? AstralHudArt.MapIconQuest : "hud-minimap-icon-house");
        }

        static DotPool RoIconPool(Transform map, string name, string piece)
        {
            Sprite s = AstralHud.On ? AstralCompassArt.Get(piece) : RoHud.Piece(piece);
            if (s == null) return null;
            var pool = new DotPool(map, name, s, RoIconSize, Color.white);
            pool.SetVisible(false);
            return pool;
        }

        void RoIconsBegin() { if (roWarpIcons != null) roWarpIcons.Begin(); if (roShopIcons != null) roShopIcons.Begin(); if (roHouseIcons != null) roHouseIcons.Begin(); }
        void RoIconsEnd() { if (roWarpIcons != null) roWarpIcons.End(); if (roShopIcons != null) roShopIcons.End(); if (roHouseIcons != null) roHouseIcons.End(); }
        static void RoIconPut(DotPool pool, Vector2 world) { if (pool != null) pool.Put(world); }

        void ShowRoIcons(bool on)
        {
            if (roWarpIcons != null) roWarpIcons.SetVisible(on);
            if (roShopIcons != null) roShopIcons.SetVisible(on);
            if (roHouseIcons != null) roHouseIcons.SetVisible(on);
        }

        /// <summary>Ground offset (its left / bottom edge from the circle's centre) clamped so the ground of length `len` covers the disc.</summary>
        static float KeepInside(float offset, float len, float radius)
        {
            if (len < radius * 2f) return -len * 0.5f; // smaller than the view (cannot happen at zoom >= 1): centred on the plate
            return Mathf.Clamp(offset, radius - len, -radius);
        }

        readonly System.Collections.Generic.List<Image> dotImages = new System.Collections.Generic.List<Image>();
        float dotScanLeft;

        /// <summary>The zoom scales the ground and its dots alike: dots are scaled back so they keep their normal size (pools grow, so rescanned twice a second).</summary>
        void KeepDotSize(RectTransform g, float z)
        {
            dotScanLeft -= Time.unscaledDeltaTime;
            if (dotScanLeft <= 0f) { dotScanLeft = 0.5f; g.GetComponentsInChildren(true, dotImages); }
            Vector3 s = new Vector3(1f / z, 1f / z, 1f);
            for (int i = 0; i < dotImages.Count; i++)
            {
                Image d = dotImages[i];
                if (d != null && d.transform.localScale != s) d.transform.localScale = s;
            }
        }

        void SetRound(bool on)
        {
            round = on;
            RectTransform g = ground.rectTransform;
            if (squareFrame == null) squareFrame = root.GetComponent<Image>();
            if (on)
            {
                if (roundMask == null)
                {
                    // The mask disc fills the box exactly like the ring art (same sprite size, both preserveAspect): its edge sits under the ring's
                    // band. An inset of 9 left a 6 px band between the disc and the ring where the world showed through (user 20/11).
                    roundMask = UiKit.Fill(root, "RoundMask");
                    RectTransform ring = UiKit.Fill(root, "Ring");
                    if (AstralHudFlat.On) BuildFlatRect(ring);
                    else if (AstralHud.On)
                    {
                        // Compass ring (s06-00) over a navy-disc clip a little wider than its hole, so no world shows between them.
                        roundMask.anchorMin = roundMask.anchorMax = new Vector2(0.5f, 0.5f);
                        roundMask.sizeDelta = new Vector2(1f, 1f) * (AstralHud.MapBox * AstralHud.MapMaskFrac);
                        roundMask.anchoredPosition = Vector2.zero;
                        Image am = roundMask.gameObject.AddComponent<Image>();
                        am.sprite = AstralCompassArt.Get(AstralHudArt.PortraitDisc);
                        am.enabled = am.sprite != null;
                        am.color = RoundBack;
                        roundMask.gameObject.AddComponent<Mask>().showMaskGraphic = true;
                        Image ri = ring.gameObject.AddComponent<Image>();
                        ri.sprite = AstralCompassArt.Get(AstralHudArt.MapRing);
                        ri.preserveAspect = true; ri.raycastTarget = false; ri.enabled = ri.sprite != null;
                        NameTags.Occlude(root);
                    }
                    else
                    {
                        Image m = RoHud.Art(roundMask, "hud-minimap-ring-thin-mask");
                        m.color = RoundBack;
                        roundMask.gameObject.AddComponent<Mask>().showMaskGraphic = true;
                        RoHud.Art(ring, "hud-minimap-ring-thin");
                        NameTags.Occlude(roundMask); // IMGUI name tags never draw over the round minimap
                    }
                    ringGo = ring.gameObject;
                }
                roundMask.gameObject.SetActive(true);
                ringGo.SetActive(true);
                g.SetParent(roundMask, false);
                g.anchorMin = g.anchorMax = new Vector2(0.5f, 0.5f);
                g.pivot = Vector2.zero;
                g.sizeDelta = new Vector2(InnerW, InnerH);
                if (AstralHudFlat.On) PlaceFlatRect();
                else
                {
                    root.sizeDelta = new Vector2(RoHud.MinimapSize, RoHud.MinimapSize);
                    root.anchoredPosition = new Vector2(-(RoHud.MinimapRight + RoHud.MinimapSize * 0.5f), -(RoHud.MinimapTop + RoHud.MinimapSize * 0.5f));
                }
                if (squareFrame != null) squareFrame.enabled = false;
                ringGo.transform.SetAsLastSibling();
                ShowRoIcons(true);
                root.SetAsFirstSibling(); // drawn before the HUD: the pill tray and the "+" (RoHudMapPanel) sit over the ring like 02-hud.png
                Sprite arrow = AstralHud.On ? AstralCompassArt.Get(AstralHudArt.MapHeroArrow) : RoHud.Piece("hud-minimap-hero-arrow");
                roArrow = arrow;
                if (arrow != null) { heroImage.sprite = arrow; heroImage.preserveAspect = true; heroDot.sizeDelta = new Vector2(HeroArrowSize, HeroArrowSize); }
            }
            else
            {
                g.SetParent(root, false);
                g.SetSiblingIndex(0);
                g.anchorMin = Vector2.zero; g.anchorMax = Vector2.one; g.pivot = new Vector2(0.5f, 0.5f);
                g.offsetMin = new Vector2(FrameInset, FrameInset); g.offsetMax = new Vector2(-FrameInset, -FrameInset);
                g.localScale = Vector3.one;
                foreach (Image d in dotImages) if (d != null) d.transform.localScale = Vector3.one;
                root.sizeDelta = new Vector2(OuterW, OuterH);
                root.anchoredPosition = new Vector2(-(RightMargin + OuterW * 0.5f), -(TopOffset + OuterH * 0.5f));
                if (squareFrame != null) squareFrame.enabled = true;
                ShowRoIcons(false);
                heroImage.sprite = UiSprites.Circle(); heroImage.preserveAspect = false;
                heroDot.sizeDelta = new Vector2(HeroSize, HeroSize); heroDot.localRotation = Quaternion.identity;
                if (roundMask != null) { roundMask.gameObject.SetActive(false); ringGo.SetActive(false); }
            }
        }
    }
}
