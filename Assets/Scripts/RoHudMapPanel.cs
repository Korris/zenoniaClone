using UnityEngine;
using UnityEngine.UI;

namespace ZenoniaProto
{
    /// <summary>
    /// Top-right of the RO Soft HUD (02-hud.png) above and on the round minimap: one white capsule tray holding the navy map-name pill
    /// (pin + the map's name) and the green connection pill (signal icon + the round trip "42ms" online, "Offline" offline; the game has
    /// no channels, so no "Ch.1"), the round zoom button (magnifier "+" / "-") on the ring's lower right, which steps the minimap zoom, and
    /// the labelled "World Map" button under the circle (folded-map icon, PC key cap; sheet M, ro-hud-m-map-button). The minimap itself (ground,
    /// dots, ring) is Minimap.RoRound.cs. Art: ChatGPT sheet J (ro-hud-j-minimap-thin, docs/reference/ui-hud-fix-261205/).
    /// Box model (docs/ui-layout-rules.md): tray = HorizontalLayoutGroup, padding 3, gap 2, pills centred, width from the pills but never
    /// narrower than the minimap; each pill padding 2 / 6-7, icon 11, gap 4, text 12 (ChatGPT reviews 05/12). Art: sheets J + K (pills).
    /// </summary>
    public sealed class RoHudMapPanel
    {
        const float ZoomSize = 36f, ZoomHit = 44f, MapIcon = 20f, TrayPad = 3f, TrayGap = 2f, InnerH = RoHud.PillH - TrayPad * 2f, Icon = 11f;
        readonly Text mapName, signal;
        readonly RectTransform tray;
        readonly Image zoomIcon;
        bool shownZoomIn = true;

        /// <summary>Width of the pill tray (the menu row keeps left of it).</summary>
        public float PillsWidth { get { return tray.rect.width; } }
        object shownMap;
        int shownRtt = int.MinValue;
        float wait;

        public RoHudMapPanel(RectTransform safe)
        {
            // The tray: centred over the minimap and overlapping the ring's top (ChatGPT review 05/12); a long map name widens it and
            // shifts it left only as far as needed to stay Margin inside the screen (CentreOver).
            tray = RoHud.Box(safe, "MapTray", RoHud.TopRight, -(RoHud.MinimapRight + RoHud.MinimapSize * 0.5f), -RoHud.PillTop, 40f, RoHud.PillH);
            tray.pivot = new Vector2(0.5f, 1f);
            tray.anchoredPosition = new Vector2(-(RoHud.MinimapRight + RoHud.MinimapSize * 0.5f), -RoHud.PillTop);
            tray.gameObject.AddComponent<CentreOver>();
            Image skin = RoHud.Art(tray, "hud-minimap-tray");
            if (skin.sprite != null) skin.pixelsPerUnitMultiplier = skin.sprite.rect.height / RoHud.PillH; // semicircle ends
            var row = tray.gameObject.AddComponent<HorizontalLayoutGroup>();
            int pad = (int)TrayPad;
            row.padding = new RectOffset(pad + 1, pad + 1, pad, pad);
            row.spacing = TrayGap;
            row.childAlignment = TextAnchor.MiddleCenter;
            row.childControlWidth = row.childControlHeight = true;
            row.childForceExpandWidth = row.childForceExpandHeight = false;
            tray.gameObject.AddComponent<ContentSizeFitter>().horizontalFit = ContentSizeFitter.FitMode.PreferredSize;
            tray.gameObject.AddComponent<LayoutElement>().minWidth = RoHud.MinimapSize; // 02-hud.png: the tray is as wide as the circle

            mapName = Pill("MapPill", "hud-minimap-name-pill", "hud-minimap-pin", "", 70f);
            signal = Pill("SignalPill", "hud-minimap-ch-pill", "hud-minimap-signal", "Offline", 0f);
            signal.transform.parent.Find("Icon").SetAsLastSibling(); // 02-hud.png: "Ch.1" then the wifi icon
            NameTags.Occlude(tray);

            // Zoom button centred on the ring's lower-right point (-45 deg), over the ring (the minimap panel is drawn first, Minimap.RoRound):
            // ChatGPT's magnifier with "+" while the next step zooms in, "-" while it zooms out (was a bare "+" the user could not read).
            // Art 36, touch target 44 (ChatGPT design 05/12).
            float c = RoHud.MinimapRight + RoHud.MinimapSize * 0.5f, off = RoHud.MinimapSize * 0.5f * 0.707f * 0.94f; // review: 3 % of D further in
            RectTransform zoomHit = RoHud.Box(safe, "MinimapZoom", RoHud.TopRight, -(c - off), -(RoHud.MinimapTop + RoHud.MinimapSize * 0.5f + off), ZoomHit, ZoomHit);
            TouchControls.Img(zoomHit, null, Color.clear, true);
            zoomIcon = RoHud.Art(RoHud.Box(zoomHit, "Icon", RoHud.Mid, 0f, 0f, ZoomSize, ZoomSize), "hud-minimap-zoom-in");
            PaperHudPress.Tap(zoomHit.gameObject, Minimap.CycleZoom);

            // "World Map" button under the minimap (replaces the cryptic "M" badge on the ring, user 05/12): folded-map icon + caption, and
            // on PC the same key cap as the menu buttons (B / T / P / N) inside its right end. A tap on the minimap still opens it too.
            RectTransform map;
            Text caption = RoHud.Pill(safe, "WorldMapButton", RoHud.TopRight, new Vector2(0.5f, 1f), -c, -RoHud.MapButtonTop, RoHud.MapButtonH,
                "hud-worldmap-button", "hud-worldmap-icon", MapIcon, "World Map", 13, Color.white, out map, RoHud.MinimapSize, true);
            Image skinMap = map.GetComponent<Image>();
            if (skinMap.sprite != null) skinMap.pixelsPerUnitMultiplier = skinMap.sprite.rect.height / RoHud.MapButtonH; // semicircle ends
            // ChatGPT review 05/12: padding 8 / 8, icon-text 6, text-key 8 (a 2-unit spacer on top of the gap), plain Nunito Bold (the
            // ExtraBold looked smeared at 13), the key cap 18 % darker so it stands out on the blue button.
            var mapRow = map.GetComponent<HorizontalLayoutGroup>();
            mapRow.padding = new RectOffset(8, 8, 3, 3);
            mapRow.spacing = 6f;
            RoHud.Heavy(caption, 0f);
            GameObject cap = RoHud.KeyCap(map, RoHud.Mid, 0f, 0f, InputAdapter.KeyLabel(GameKey.WorldMap));
            if (cap != null) // nested in the button's row: the row places and sizes it
            {
                Object.Destroy(cap.GetComponent<ContentSizeFitter>());
                LayoutElement le = cap.GetComponent<LayoutElement>();
                le.minHeight = le.preferredHeight = 18f;
                cap.GetComponent<Image>().color = new Color(0.82f, 0.82f, 0.82f, 1f);
                RectTransform spacer = UiKit.Rect(map, "KeyGap", 0f, 0f, 2f, 2f);
                spacer.gameObject.AddComponent<LayoutElement>().minWidth = 2f;
                spacer.SetSiblingIndex(cap.transform.GetSiblingIndex());
            }
            // Touch: the button is 28 high, so its touch target reaches 16 up into the minimap's lower edge (44 in all; a tap there would
            // open the big map anyway), kept under the zoom button.
            if (!RoHud.Pc)
            {
                RectTransform reach = UiKit.Fill(map, "TouchReach");
                reach.offsetMax = new Vector2(0f, 44f - RoHud.MapButtonH);
                TouchControls.Img(reach, null, Color.clear, true);
                reach.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
                reach.SetAsFirstSibling();
                zoomHit.SetAsLastSibling();
            }
            PaperHudPress.Tap(map.gameObject, WorldMapWindow.Toggle);
            NameTags.Occlude(map);
        }

        /// <summary>A pill inside the tray: RoHud.Pill box (icon gap text), sized by the tray's layout instead of its own fitter.</summary>
        Text Pill(string name, string skin, string icon, string text, float minWidth)
        {
            RectTransform rt;
            Text t = RoHud.Pill(tray, name, RoHud.TopLeft, RoHud.Mid, 0f, 0f, InnerH, skin, icon, Icon, text, 12, Color.white, out rt, minWidth);
            Object.Destroy(rt.GetComponent<ContentSizeFitter>()); // nested in the tray's layout group: the parent sizes it
            rt.GetComponent<HorizontalLayoutGroup>().padding = new RectOffset(6, 7, 2, 2); // review: ~3 % of D per side, tray ~ the circle's width
            Image i = rt.GetComponent<Image>();
            if (i.sprite != null) i.pixelsPerUnitMultiplier = i.sprite.rect.height / InnerH; // semicircle ends
            LayoutElement le = rt.GetComponent<LayoutElement>();
            if (le == null) le = rt.gameObject.AddComponent<LayoutElement>();
            le.minHeight = le.preferredHeight = InnerH;
            RoHud.Heavy(t, 0f); // plain Nunito Bold: the review found the thickened face too heavy here
            return t;
        }

        /// <summary>Keeps the tray centred over the minimap, or right-aligned Margin inside the screen when a long name makes it too wide.</summary>
        sealed class CentreOver : MonoBehaviour
        {
            void LateUpdate()
            {
                var rt = (RectTransform)transform;
                float x = -Mathf.Max(RoHud.MinimapRight + RoHud.MinimapSize * 0.5f, RoHud.Margin + rt.rect.width * 0.5f);
                if (Mathf.Abs(rt.anchoredPosition.x - x) > 0.1f) rt.anchoredPosition = new Vector2(x, rt.anchoredPosition.y);
            }
        }

        public void Tick(float dt)
        {
            bool zoomIn = Minimap.NextZoomIn;
            if (zoomIn != shownZoomIn) { shownZoomIn = zoomIn; zoomIcon.sprite = RoHud.Piece(zoomIn ? "hud-minimap-zoom-in" : "hud-minimap-zoom-out"); }
            IGameMap map = MapRegistry.Current;
            if (map != shownMap) { shownMap = map; mapName.text = map != null ? map.Name : ""; }
            wait -= dt;
            if (wait > 0f) return;
            wait = 1f; // the ping is measured once a second
            int rtt = NetMode.IsOffline ? -2 : NetClient.RttMs;
            if (rtt == shownRtt) return;
            shownRtt = rtt;
            signal.text = rtt == -2 ? "Offline" : rtt < 0 ? "..." : rtt + "ms";
        }
    }
}
