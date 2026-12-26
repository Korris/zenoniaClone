using UnityEngine;
using UnityEngine.UI;

namespace ZenoniaProto
{
    /// <summary>
    /// Furniture round the compass minimap (the ring + disc themselves are Minimap.RoRound.cs): "+" / "-" zoom buttons on its left
    /// (Minimap.StepZoom; dimmed at either end), the world-map button on the ring's lower right (WorldMapWindow.Toggle, PC key cap M), the
    /// region plaque under it (map name, connection dot, ping / "Offline" line below). Positions are units from the safe area's top-right,
    /// the ring box being AstralHud.MapBox at RoHud.MinimapRight / AstralHud.MapTop. Touch targets 44.
    /// </summary>
    public sealed class AstralHudMap
    {
        const float ButtonArt = 30f, ButtonHit = 44f, WorldArt = 36f, PlaqueMinW = 120f, PlaqueMaxW = 190f;
        readonly Image zoomIn, zoomOut, dot;
        readonly Text mapName, ping;
        readonly RectTransform plaque;
        object shownMap;
        int shownRtt = int.MinValue;
        bool shownIn = true, shownOut = true;
        float wait;

        public AstralHudMap(RectTransform safe)
        {
            float cx = RoHud.MinimapRight + AstralHud.MapBox * 0.5f, cy = AstralHud.MapTop + AstralHud.MapBox * 0.5f;
            // Zoom buttons: left of the ring, straddling the box's left edge, 44 apart.
            float bx = -(cx + AstralHud.MapBox * 0.5f - 4f);
            zoomIn = RoundButton(safe, "ZoomIn", bx, -(cy - 24f), AstralHudArt.Plus, () => Minimap.StepZoom(1));
            zoomOut = RoundButton(safe, "ZoomOut", bx, -(cy + 24f), AstralHudArt.Minus, () => Minimap.StepZoom(-1));

            // World map: on the ring's lower right at 45 degrees (the ring's circle is ~79 % of the box).
            float off = AstralHud.MapBox * 0.395f * 0.707f;
            RectTransform world = RoHud.Box(safe, "WorldMap", RoHud.TopRight, -(cx - off), -(cy + off), ButtonHit, ButtonHit);
            TouchControls.Img(world, null, Color.clear, true);
            AstralHud.Put(world, "Plate", AstralHudArt.SlotRing, RoHud.Mid, 0f, 0f, WorldArt + 6f, WorldArt + 6f);
            AstralHud.Put(world, "Icon", AstralHudArt.MapWorldIcon, RoHud.Mid, 0f, 0f, WorldArt * 0.62f, WorldArt * 0.62f);
            AstralHud.KeyCap(world, RoHud.Mid, 15f, 17f, InputAdapter.KeyLabel(GameKey.WorldMap), 16f); // PC: M, on the button that does it
            PaperHudPress.Tap(world.gameObject, WorldMapWindow.Toggle);
            NameTags.Occlude(world);

            // Plaque: cream, star on top; dot + name; the ping line under it.
            plaque = RoHud.Box(safe, "RegionPlaque", RoHud.TopRight, -cx, -(AstralHud.MapTop + AstralHud.PlaqueY), PlaqueMinW, AstralHud.PlaqueH);
            AstralHud.Slice(plaque, AstralHudArt.MapPlaque, 0.3f, 12f);
            dot = AstralHud.Put(plaque, "Dot", AstralHudArt.DotGrey, RoHud.Mid, 0f, -2f, 12f, 12f);
            dot.rectTransform.anchorMin = dot.rectTransform.anchorMax = new Vector2(0f, 0.5f);
            dot.rectTransform.anchoredPosition = new Vector2(16f, -2f);
            mapName = AstralHud.Txt(UiKit.Fill(plaque, "Name"), "", 14, AstralHud.Ink, TextAnchor.MiddleCenter, true, false);
            mapName.rectTransform.offsetMin = new Vector2(26f, 3f); mapName.rectTransform.offsetMax = new Vector2(-12f, -3f);
            mapName.resizeTextForBestFit = true; mapName.resizeTextMinSize = 9; mapName.resizeTextMaxSize = 14;
            mapName.horizontalOverflow = HorizontalWrapMode.Wrap;
            ping = AstralHud.Txt(RoHud.Box(safe, "Ping", RoHud.TopRight, -cx, -(AstralHud.MapTop + AstralHud.PlaqueY + AstralHud.PlaqueH * 0.5f + 9f), 120f, 14f), "", 11, Color.white, TextAnchor.MiddleCenter);
            NameTags.Occlude(plaque);
        }

        static Image RoundButton(RectTransform safe, string name, float x, float y, string icon, System.Action tap)
        {
            RectTransform hit = RoHud.Box(safe, name, RoHud.TopRight, x, y, ButtonHit, ButtonHit);
            TouchControls.Img(hit, null, Color.clear, true);
            Image art = AstralHud.Put(hit, "Art", icon, RoHud.Mid, 0f, 0f, ButtonArt, ButtonArt);
            PaperHudPress.Tap(hit.gameObject, tap);
            NameTags.Occlude(hit);
            return art;
        }

        public void Tick(float dt)
        {
            bool cin = Minimap.CanZoomIn, cout = Minimap.CanZoomOut;
            if (cin != shownIn) { shownIn = cin; zoomIn.color = cin ? Color.white : new Color(1f, 1f, 1f, 0.45f); }
            if (cout != shownOut) { shownOut = cout; zoomOut.color = cout ? Color.white : new Color(1f, 1f, 1f, 0.45f); }
            IGameMap map = MapRegistry.Current;
            if (map != shownMap)
            {
                shownMap = map;
                // the plaque shows the region only ("Sunshore Beach — Shipwreck Coast" -> "Sunshore Beach", as on the mockup): the full name
                // wrapped to 2 lines and spilled over the minimap ring
                string full = map != null ? map.Name : "";
                int dash = full.IndexOf(" — ", System.StringComparison.Ordinal);
                mapName.text = dash > 0 ? full.Substring(0, dash) : full;
                float w = Mathf.Clamp(mapName.preferredWidth + 46f, PlaqueMinW, PlaqueMaxW);
                plaque.sizeDelta = new Vector2(w, plaque.sizeDelta.y);
            }
            wait -= dt;
            if (wait > 0f) return;
            wait = 1f; // the ping is measured once a second
            int rtt = NetMode.IsOffline ? -2 : NetClient.RttMs;
            if (rtt == shownRtt) return;
            shownRtt = rtt;
            ping.text = rtt == -2 ? "Offline" : rtt < 0 ? "..." : rtt + "ms";
            dot.sprite = AstralCompassArt.Get(rtt == -2 ? AstralHudArt.DotGrey : rtt < 0 ? AstralHudArt.DotRed : AstralHudArt.DotGreen);
        }
    }
}
