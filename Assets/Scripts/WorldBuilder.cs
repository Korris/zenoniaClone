using UnityEngine;

namespace ZenoniaProto
{
    /// <summary>
    /// Ground of the current map: the painted backdrop (64 source px per 16-unit tile) as one sprite, or for a big map several chunk sprites (GroundTexture-r{row}c{col}), its scenery (props,
    /// portals, villagers: MapScenery) and an optional F9 debug overlay that tints the solid tiles so collision can be compared with the painting.
    /// Build() runs once at start-up, Rebuild() after MapRegistry.Current changed (MapTransfer); everything lives under one "Map_&lt;id&gt;" object.
    /// </summary>
    public static class WorldBuilder
    {
        static SpriteRenderer solidOverlay;
        static Transform parent, mapRoot;
        static bool overlayOn;
        static IGameMap builtMap;

        public static void Build(Transform root)
        {
            parent = root;
            Rebuild();
        }

        /// <summary>Destroys the previous map's ground / scenery / NPCs and builds the current map's.</summary>
        public static void Rebuild()
        {
            if (parent == null) return;
            if (mapRoot != null) Object.Destroy(mapRoot.gameObject);
            IGameMap map = MapRegistry.Current;
            if (builtMap != null && builtMap.Id != map.Id) UnloadGround(builtMap); // the big backdrops of the map left behind would stay cached forever
            builtMap = map;
            mapRoot = new GameObject("Map_" + map.Id).transform;
            mapRoot.SetParent(parent, false);
            if (Map3D.Active) Map3D.Build(mapRoot, map); // `--map3d`: terrain mesh, water, sun, border forest instead of the painted ground
            else BuildGround(map);
            MapScenery.Build(mapRoot, map);
            WinterFestival.Build(mapRoot, map);
            if (map.Id == ChristmasHarborMap.MapId || map is ChristmasHarbor2Map || map is ChristmasHarbor3Map) mapRoot.gameObject.AddComponent<HarborLife>();
            if (Map3D.Active) Map3D.Finish(mapRoot); // merge the generated props per cell
            DungeonLights.Build(mapRoot, map); // dark 2.5D dungeon: point lights from the props + floor light pools (no-op elsewhere)
            View25DGroundApron.Build(mapRoot, map); // 2.5D map: render-only forest border past every edge (no visible end of the ground)
            NullstarAmbience.Build(mapRoot, map);   // Nullstar Wastes (06/12/2026): void ash, abyssal breath, dead-star crater pulse, cliff veins (no-op elsewhere)
            SunshoreOutskirts.Build(mapRoot, map, Camera.main != null ? Camera.main.aspect : 16f / 9f); // Sunshore halves: render-only ground past the left / right edges (free zoom-out, 13/12)
            SweetCitadel2Outskirts.Build(mapRoot, map, Camera.main != null ? Camera.main.aspect : 16f / 9f); // Sweet Citadel 2 (48 wide): mirrored ground past the side edges (free zoom-out, 15/12)
            ChristmasHarborOutskirts.Build(mapRoot, map); // Christmas Harbor (36x24): mirrored ground on all sides (free zoom-out, 18/12)
            SunshoreAmbience.Build(mapRoot, map);   // Sunshore Beach (12/12/2026): palm / bush sway, shore wash, sparkles, waterfalls, bird shadows, god rays (no-op elsewhere)
            SweetCitadelAmbience.Build(mapRoot, map); // Sweet Citadel map 1 (14/12/2026): chocolate river flow, floating candies, candy-tree sway, tea steam (no-op elsewhere)
            SunshoreHarmony.Apply(map);             // Sunshore unit colour grade globals (cleared on every other map)
            UnderwaterAmbience.Build(mapRoot, map); // underwater map (Lunar Reef Temple, 05/12/2026): caustics, light shafts, bubbles, plankton, kelp, pearl glow (no-op elsewhere)
            BuildSolidOverlay(map);
            PerfToggles.Apply(mapRoot);             // test builds: --perf-off ... (measure layer costs)
        }

        /// <summary>Frees the backdrop textures (every chunk) and the minimap picture of a map that is no longer shown.</summary>
        static void UnloadGround(IGameMap map)
        {
            int cols = map.GroundChunkCols, rows = map.GroundChunkRows;
            if (cols * rows > 1)
                for (int r = 0; r < rows; r++)
                    for (int c = 0; c < cols; c++) SpriteSheet.Unload(ChunkPath(map, r, c));
            else SpriteSheet.Unload(map.GroundTexture);
            SpriteSheet.Unload(map.GroundTexture + "-minimap");
            GroundPatches.Unload(map);
            PaintedMapOccluders.Unload(map);
            if (SunshoreBeachMap.Is(map)) SunshoreOutskirts.Unload(); // the neighbour chunks drawn past the edges
            if (SweetCitadel2Map.Is(map)) SweetCitadel2Outskirts.Unload(); // mirrored chunks drawn past the side edges
        }

        static string ChunkPath(IGameMap map, int row, int col) { return map.GroundTexture + "-r" + row + "c" + col; }

        /// <summary>One "Ground" sprite for a 1x1 map, else a "Ground_r{row}c{col}" sprite per chunk laid out top-down (row 0 = top, y up).</summary>
        static void BuildGround(IGameMap map)
        {
            int cols = Mathf.Max(1, map.GroundChunkCols), rows = Mathf.Max(1, map.GroundChunkRows);
            float chunkW = GameConfig.MapW / cols, chunkH = GameConfig.MapH / rows;
            bool chunked = cols * rows > 1;
            for (int r = 0; r < rows; r++)
                for (int c = 0; c < cols; c++)
                {
                    Texture2D tex = SpriteSheet.Load(chunked ? ChunkPath(map, r, c) : map.GroundTexture);
                    Sprite sprite = tex != null
                        ? Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), Vector2.zero, tex.width / chunkW, 0, SpriteMeshType.FullRect)
                        : ProceduralSprites.White(false);
                    SpriteRenderer sr = ProceduralSprites.Child(mapRoot, chunked ? "Ground_r" + r + "c" + c : "Ground", sprite);
                    sr.sortingOrder = GameConfig.GroundOrder;
                    View25DLighting.ApplyGround(sr); // RO3 2.5D map: warm sun tint + distance fog
                    Vector2 origin = new Vector2(c * chunkW, GameConfig.MapH - (r + 1) * chunkH);
                    if (tex == null)
                    {
                        sr.color = new Color(0.82f, 0.9f, 0.95f);
                        sr.transform.localScale = new Vector3(chunkW, chunkH, 1f);
                        sr.transform.position = new Vector3(origin.x + chunkW * 0.5f, origin.y + chunkH * 0.5f, 0f);
                    }
                    else
                        sr.transform.position = new Vector3(origin.x, origin.y, 0f);
                }
            GroundPatches.Build(mapRoot, map); // higher-resolution repaints over parts of the ground (Sunshore pilot 13/12/2026)
        }

        /// <summary>F9: show / hide the collision tint (kept across map changes).</summary>
        public static void ToggleSolidOverlay()
        {
            overlayOn = !overlayOn;
            if (solidOverlay != null) solidOverlay.enabled = overlayOn;
            if (!overlayOn) CollisionEditor.OverlayHidden();
        }

        public static bool SolidOverlayOn { get { return overlayOn; } }

        /// <summary>Redraws the collision tint after the in-game CollisionEditor changed the current map's tiles.</summary>
        public static void RefreshSolidOverlay()
        {
            if (mapRoot == null || builtMap == null) return;
            if (solidOverlay != null)
            {
                Texture2D old = solidOverlay.sprite != null ? solidOverlay.sprite.texture : null;
                Object.Destroy(solidOverlay.gameObject);
                if (old != null) Object.Destroy(old);
            }
            BuildSolidOverlay(builtMap);
        }

        static int OverlayPx = 16; // overlay pixels per tile (16, or 8 on maps over 100 tiles): enough to see the prop ellipses / boxes and the rounded terrain corners

        /// <summary>The solid triangle of a half tile (TileMapBase.HalfTiles.cs) in the overlay, yellow with a brighter diagonal edge.</summary>
        static void PaintHalf(Color32[] px, int W, int mapH, int tx, int ty, int half)
        {
            int y0 = (mapH - 1 - ty) * OverlayPx;
            for (int y = 0; y < OverlayPx; y++)
                for (int x = 0; x < OverlayPx; x++)
                {
                    float u = (x + 0.5f) / OverlayPx, v = (y + 0.5f) / OverlayPx;
                    if (!TileMapBase.InHalf(half, u, v)) continue;
                    float d = half == CollisionEdits.HalfSW || half == CollisionEdits.HalfNE ? System.Math.Abs(u + v - 1f) : System.Math.Abs(u - v);
                    px[(y0 + y) * W + tx * OverlayPx + x] = d < 1.6f / OverlayPx ? new Color32(255, 250, 120, 230) : new Color32(255, 210, 40, 130);
                }
        }

        /// <summary>
        /// The F9 / `--solids` collision tint: terrain tiles red (rounded convex corners cut), prop collision shapes cyan (outline brighter), and tiles that only the shapes close to
        /// navigation (TileNav, click-to-move) a faint orange. Hand edits (Ctrl+F9 CollisionEditor): solid magenta, walkable faint green, half tiles a yellow triangle.
        /// </summary>
        static void BuildSolidOverlay(IGameMap map)
        {
            OverlayPx = Mathf.Max(map.Width, map.Height) > 100 ? 8 : 16;
            int W = map.Width * OverlayPx, H = map.Height * OverlayPx;
            var px = new Color32[W * H];
            var tm = map as TileMapBase;
            for (int ty = 0; ty < map.Height; ty++)
                for (int tx = 0; tx < map.Width; tx++)
                {
                    bool terrain = tm != null ? tm.IsTerrainSolid(tx, ty) : map.IsSolidTile(tx, ty);
                    bool? hand = tm != null ? CollisionEdits.Get(map.Id, tx, ty) : null; // hand edits (CollisionEditor): magenta solid, faint green walkable
                    Color32 c = terrain ? (hand == true ? new Color32(255, 40, 220, 120) : new Color32(255, 40, 40, 110)) : map.IsSolidTile(tx, ty) ? new Color32(255, 150, 40, 45)
                        : hand == false ? new Color32(60, 255, 90, 40) : new Color32(0, 0, 0, 0);
                    int half = tm != null && !terrain ? tm.HalfTileAt(tx, ty) : 0;
                    if (half != 0) { PaintHalf(px, W, map.Height, tx, ty, half); continue; } // hand half tile: its solid triangle in yellow
                    if (c.a == 0) continue;
                    int y0 = (map.Height - 1 - ty) * OverlayPx;
                    bool rounded = terrain && tm != null && tm.CornerCuts(tx, ty) != 0; // convex corners cut to quarter circles (TileMapBase.RoundedCorners)
                    float upx = GameConfig.TileUnits / (float)OverlayPx;
                    for (int y = y0; y < y0 + OverlayPx; y++)
                        for (int x = tx * OverlayPx; x < (tx + 1) * OverlayPx; x++)
                            if (!rounded || tm.TerrainPointSolid((x + 0.5f) * upx, (y + 0.5f) * upx)) px[y * W + x] = c;
                }
            if (tm != null)
            {
                float k = OverlayPx / (float)GameConfig.TileUnits; // overlay px per world unit
                for (int i = 0; i < tm.Shapes.Count; i++)
                {
                    MapShape sh = tm.Shapes[i];
                    int x0 = Mathf.Max(0, Mathf.FloorToInt((sh.Cx - sh.Rx) * k)), x1 = Mathf.Min(W - 1, Mathf.CeilToInt((sh.Cx + sh.Rx) * k));
                    int y0 = Mathf.Max(0, Mathf.FloorToInt((sh.Cy - sh.Ry) * k)), y1 = Mathf.Min(H - 1, Mathf.CeilToInt((sh.Cy + sh.Ry) * k));
                    for (int y = y0; y <= y1; y++)
                        for (int x = x0; x <= x1; x++)
                        {
                            float u = ((x + 0.5f) / k - sh.Cx) / sh.Rx, v = ((y + 0.5f) / k - sh.Cy) / sh.Ry;
                            float d = sh.IsEllipse ? u * u + v * v : Mathf.Max(u * u, v * v);
                            if (d > 1f) continue;
                            px[y * W + x] = d > 0.7f ? new Color32(120, 255, 255, 230) : new Color32(40, 220, 255, 130);
                        }
                }
            }
            var tex = new Texture2D(W, H, TextureFormat.RGBA32, false);
            tex.SetPixels32(px);
            tex.filterMode = FilterMode.Point;
            tex.wrapMode = TextureWrapMode.Clamp;
            tex.Apply(false, true);
            Sprite s = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), Vector2.zero, OverlayPx / (float)GameConfig.TileUnits, 0, SpriteMeshType.FullRect);
            solidOverlay = ProceduralSprites.Child(mapRoot, "SolidOverlay", s);
            solidOverlay.sortingOrder = FeelConfig.FxOrder - 100;
            solidOverlay.enabled = overlayOn;
        }
    }
}
