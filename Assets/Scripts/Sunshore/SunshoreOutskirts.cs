using System.Collections.Generic;
using UnityEngine;

namespace ZenoniaProto
{
    /// <summary>
    /// Render-only ground past the left / right edges of the two Sunshore Beach maps (13/12/2026, user after the split: "sao không zoom được nữa"). Beach 2 is
    /// only 54 tiles wide, so on a wide window the old "never show past the map" cap stopped the wheel zoom at ~1.75x; on Sunshore the camera may now zoom
    /// out to the normal maximum (CameraFollow.MapFitHalf) and, once the view is wider than the map, it is centred (CameraFollow.Clamp) and these fill the
    /// sides. No collision, props, shadows or ambience: only ground.
    ///  - Cut edge (Beach 1 right, Beach 2 left): the neighbour map's adjacent chunk columns, so the beach visibly runs on into the next map;
    ///  - Sea / cliff edge (Beach 1 left, Beach 2 right): a 6-tile strip of the map's own edge mirrored (seamless at the edge) that fades into the deep-sea
    ///    colour of the painting (whole mirrored columns repeated the pier, ruins and stairs: offline check 13/12);
    ///  - Beyond: flat deep sea, for any window wider still.
    /// Neighbour columns are added only as far as the widest zoom-out can show (CameraWheelZoom.MaxHalfHeight at >= 21:9), at most two.
    /// </summary>
    public static class SunshoreOutskirts
    {
        const int Rows = 8;               // both halves: 8 chunk rows of 12 tiles
        const float ChunkW = 18 * 16f;    // 18 tiles x 16 units per tile (1440 px chunks at 80 px / tile)
        const float StripW = 6 * 16f;     // mirrored edge strip on the sea side
        const int MaxCols = 2;
        static readonly Color Sea = new Color(0.01f, 0.51f, 0.84f); // mean of the painted open sea along both outer edges
        static readonly List<string> loaded = new List<string>();
        static Sprite ramp;

        /// <summary>Adds the side ground under mapRoot on a Sunshore map (WorldBuilder.Rebuild, flat 2D view only).</summary>
        public static void Build(Transform mapRoot, IGameMap map, float aspect)
        {
            if (!SunshoreBeachMap.Is(map) || View25D.Active || Map3D.Active) return;
            float mapW = GameConfig.MapW, mapH = GameConfig.MapH, chunkH = mapH / Rows;
            float widest = CameraWheelZoom.MaxHalfHeight() * 2f * Mathf.Max(aspect, 2.4f);   // at least 21:9 (the user plays ultra-wide, ~2.5)
            int cols = Mathf.Clamp(Mathf.CeilToInt((widest - mapW) * 0.5f / ChunkW), 1, MaxCols);
            var root = new GameObject("SunshoreOutskirts").transform;
            root.SetParent(mapRoot, false);
            bool beach1 = map.Id == SunshoreBeach1Map.MapId;
            const string B1 = "Sprites/village/tiles/sunshore-beach1-ground", B2 = "Sprites/village/tiles/sunshore-beach2-ground";
            for (int r = 0; r < Rows; r++)
            {
                float y = mapH - (r + 1) * chunkH;
                for (int k = 0; k < cols; k++)
                {
                    if (beach1) Chunk(root, B2, r, k, mapW + k * ChunkW, y, chunkH);    // cut edge: Beach 2 columns 0, 1
                    else Chunk(root, B1, r, 4 - k, -(k + 1) * ChunkW, y, chunkH);      // cut edge: Beach 1 columns 4, 3
                }
                if (beach1) Strip(root, B1, r, 0, true, 0f, y, chunkH);              // west sea: Beach 1's left edge mirrored
                else Strip(root, B2, r, map.GroundChunkCols - 1, false, mapW, y, chunkH); // east sea / cliffs: Beach 2's right edge mirrored
            }
            // fade the mirrored strip into the deep sea, then flat sea far out (the cut side is covered by the neighbour columns first)
            float far = 4096f, cut = cols * ChunkW;
            if (beach1)
            {
                Ramp(root, -StripW, 0f, mapH, false);
                SeaQuad(root, new Rect(-StripW - far, -far, far, mapH + 2f * far));
                SeaQuad(root, new Rect(mapW + cut, -far, far, mapH + 2f * far));
            }
            else
            {
                Ramp(root, mapW, mapW + StripW, mapH, true);
                SeaQuad(root, new Rect(mapW + StripW, -far, far, mapH + 2f * far));
                SeaQuad(root, new Rect(-cut - far, -far, far, mapH + 2f * far));
            }
        }

        static Texture2D Load(string path)
        {
            Texture2D tex = SpriteSheet.TryLoad(path);
            if (tex != null && !loaded.Contains(path)) loaded.Add(path);
            return tex;
        }

        /// <summary>A whole neighbour chunk with its left edge at x.</summary>
        static void Chunk(Transform root, string prefix, int r, int c, float x, float y, float h)
        {
            Texture2D tex = Load(prefix + "-r" + r + "c" + c);
            if (tex == null) return;
            Sprite s = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f), tex.width / ChunkW, 0, SpriteMeshType.FullRect);
            SpriteRenderer sr = ProceduralSprites.Child(root, "Outskirt_" + prefix.Substring(prefix.LastIndexOf('/') + 1) + "-r" + r + "c" + c, s);
            sr.sortingOrder = GameConfig.GroundOrder;
            sr.transform.position = new Vector3(x + ChunkW * 0.5f, y + h * 0.5f, 0f);
        }

        /// <summary>The outer StripW of an own edge chunk (left edge when fromLeft), mirrored, placed right outside that edge (its left side at x, or ending at x).</summary>
        static void Strip(Transform root, string prefix, int r, int c, bool fromLeft, float edgeX, float y, float h)
        {
            Texture2D tex = Load(prefix + "-r" + r + "c" + c);
            if (tex == null) return;
            float ppu = tex.width / ChunkW;
            int px = Mathf.RoundToInt(StripW * ppu);
            var rect = new Rect(fromLeft ? 0 : tex.width - px, 0, px, tex.height);
            Sprite s = Sprite.Create(tex, rect, new Vector2(0.5f, 0.5f), ppu, 0, SpriteMeshType.FullRect);
            SpriteRenderer sr = ProceduralSprites.Child(root, "OutskirtStrip_r" + r, s);
            sr.sortingOrder = GameConfig.GroundOrder;
            sr.flipX = true; // mirrored about its own centre: the pixels at the map edge stay next to the edge
            float cx = fromLeft ? edgeX - StripW * 0.5f : edgeX + StripW * 0.5f;
            sr.transform.position = new Vector3(cx, y + h * 0.5f, 0f);
        }

        /// <summary>Sea-coloured overlay over the strip, transparent at the map edge, opaque at the strip's outer end.</summary>
        static void Ramp(Transform root, float x0, float x1, float mapH, bool opaqueRight)
        {
            if (ramp == null)
            {
                var t = new Texture2D(64, 1, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear, hideFlags = HideFlags.DontSave };
                var px = new Color32[64];
                for (int i = 0; i < 64; i++) { float a = Mathf.SmoothStep(0f, 1f, i / 63f); px[i] = new Color32(255, 255, 255, (byte)(a * 255f)); }
                t.SetPixels32(px); t.Apply(false, true);
                ramp = Sprite.Create(t, new Rect(0, 0, 64, 1), new Vector2(0.5f, 0.5f), 1f, 0, SpriteMeshType.FullRect);
            }
            SpriteRenderer sr = ProceduralSprites.Child(root, "OutskirtRamp", ramp);
            sr.sortingOrder = GameConfig.GroundOrder + 1;
            sr.color = Sea;
            sr.flipX = !opaqueRight;
            float w = Mathf.Abs(x1 - x0);
            sr.transform.localScale = new Vector3(w / 64f, mapH, 1f);
            sr.transform.position = new Vector3((x0 + x1) * 0.5f, mapH * 0.5f, 0f);
        }

        static void SeaQuad(Transform root, Rect r)
        {
            SpriteRenderer sr = ProceduralSprites.Child(root, "OutskirtSea", ProceduralSprites.White(false));
            sr.sortingOrder = GameConfig.GroundOrder - 1;
            sr.color = Sea;
            sr.transform.localScale = new Vector3(r.width, r.height, 1f);
            sr.transform.position = new Vector3(r.x + r.width * 0.5f, r.y + r.height * 0.5f, 0f);
        }

        /// <summary>Frees the neighbour chunks loaded for the sides (WorldBuilder.UnloadGround of a Sunshore map).</summary>
        public static void Unload()
        {
            foreach (string p in loaded) SpriteSheet.Unload(p);
            loaded.Clear();
        }
    }
}
