using UnityEngine;
using UnityEngine.UI;

namespace ZenoniaProto
{
    /// <summary>
    /// Furniture round the rectangular minimap of the flat PC HUD (the minimap itself: Minimap.FlatRect.cs): square "+" / "-" zoom buttons on
    /// its left (Minimap.StepZoom, dimmed at either end), the world-map button inside its bottom-right corner with the key cap M
    /// (WorldMapWindow.Toggle), the map-name plaque under it, the dark connection pill under that (grey dot painted in the art; a green / red
    /// dot is laid over it while connected / lost, text = "Offline" / ping). Mockup: hud-flat-pc-r3-chatgpt.png, 1 px = 0.68 units.
    /// Positions are units from the safe area's top-right.
    /// </summary>
    public sealed class AstralHudFlatMap
    {
        const float ZoomSize = 27f, WorldSize = 28f;
        static readonly Color PillInk = RoSoftTheme.Hex("#FFF1D3");
        readonly Image zoomIn, zoomOut, dot;
        readonly Text mapName, ping;
        object shownMap;
        int shownRtt = int.MinValue;
        bool shownIn = true, shownOut = true;
        float wait;

        public AstralHudFlatMap(RectTransform safe)
        {
            float cx = AstralHudFlat.RightGap + AstralHudFlat.MapW * 0.5f;   // centre of the frame column from the right edge
            float zx = -(AstralHudFlat.RightGap + AstralHudFlat.MapW + 3f + ZoomSize * 0.5f); // left of the frame, 3 apart
            zoomIn = AstralHudFlat.SquareButton(safe, "ZoomIn", RoHud.TopRight, zx, -83f, ZoomSize, "+", 20, () => Minimap.StepZoom(1));
            zoomOut = AstralHudFlat.SquareButton(safe, "ZoomOut", RoHud.TopRight, zx, -115.6f, ZoomSize, "–", 20, () => Minimap.StepZoom(-1));

            // world map: the teal map button (e02-10, a whole painted button) in the frame's lower-right corner, the key cap M on its right edge
            Image world = AstralHud.Put(safe, "WorldMap", AstralHudArt.MapWorldIcon, RoHud.TopRight, -50.3f, -144.8f, WorldSize, WorldSize, true);
            PaperHudPress.Tap(world.gameObject, WorldMapWindow.Toggle);
            AstralHudFlat.KeyCap(world.transform, RoHud.Mid, 19.5f, 0f, InputAdapter.KeyLabel(GameKey.WorldMap), 17f);
            NameTags.Occlude(world.rectTransform);

            // plaque: the whole painted piece (diamond ends), 170 wide at its own aspect
            RectTransform plaque = RoHud.Box(safe, "RegionPlaque", RoHud.TopRight, -cx, -AstralHudFlat.PlaqueY, AstralHudFlat.MapW, AstralHudFlat.PlaqueH);
            AstralHud.Fill(plaque, "Art", AstralHudArt.FlatMapPlaque);
            mapName = AstralHud.Txt(AstralHudFlat.Edge(plaque, "Name", Vector2.zero, Vector2.one, new Vector2(20f, 3f), new Vector2(-20f, -3f)), "", 16, AstralHudFlat.Ink, TextAnchor.MiddleCenter, true, false);
            mapName.resizeTextForBestFit = true; mapName.resizeTextMinSize = 9; mapName.resizeTextMaxSize = 16;
            mapName.horizontalOverflow = HorizontalWrapMode.Wrap;
            NameTags.Occlude(plaque);

            // connection pill: border 0.3 x art width at 22 units keeps the painted dot end whole
            RectTransform pill = RoHud.Box(safe, "OfflinePill", RoHud.TopRight, -cx, -AstralHudFlat.OfflineY, AstralHudFlat.OfflineW, AstralHudFlat.OfflineH);
            AstralHudFlat.SliceXY(pill, AstralHudArt.FlatOfflinePill, 0.3f, 0.45f, AstralHudFlat.OfflineH);
            dot = AstralHud.Put(pill, "Dot", AstralHudArt.DotGreen, new Vector2(0f, 0.5f), 13.5f, 0f, 12f, 12f);
            ping = AstralHud.Txt(AstralHudFlat.Edge(pill, "Ping", Vector2.zero, Vector2.one, new Vector2(26f, 0f), new Vector2(-8f, 0f)), "", 12, PillInk, TextAnchor.MiddleCenter, true, false);
            NameTags.Occlude(pill);
        }

        public void Tick(float dt)
        {
            bool cin = Minimap.CanZoomIn, cout = Minimap.CanZoomOut;
            if (cin != shownIn) { shownIn = cin; zoomIn.color = cin ? Color.white : new Color(1f, 1f, 1f, 0.5f); }
            if (cout != shownOut) { shownOut = cout; zoomOut.color = cout ? Color.white : new Color(1f, 1f, 1f, 0.5f); }
            IGameMap map = MapRegistry.Current;
            if (map != shownMap)
            {
                shownMap = map;
                string full = map != null ? map.Name : ""; // the region only: "Sunshore Beach — Shipwreck Coast" -> "Sunshore Beach"
                int dash = full.IndexOf(" — ", System.StringComparison.Ordinal);
                mapName.text = dash > 0 ? full.Substring(0, dash) : full;
            }
            wait -= dt;
            if (wait > 0f) return;
            wait = 1f;
            int rtt = NetMode.IsOffline ? -2 : NetClient.RttMs;
            if (rtt == shownRtt) return;
            shownRtt = rtt;
            ping.text = rtt == -2 ? "Offline" : rtt < 0 ? "..." : rtt + "ms";
            dot.enabled = rtt != -2; // offline: the grey dot painted in the pill shows
            if (rtt != -2) dot.sprite = AstralCompassArt.Get(rtt < 0 ? AstralHudArt.DotRed : AstralHudArt.DotGreen);
        }
    }
}
