using System.Collections.Generic;
using UnityEngine;

namespace ZenoniaProto
{
    /// <summary>
    /// Render-only ground past the left / right edges of Sweet Citadel 2 (15/12/2026, user: "ko zoom out đc map 2"). V4 was only 48 tiles wide, so the
    /// "never show past the map" cap (CameraFollow.MapFitHalf) blocked the wheel zoom-out. Like SunshoreOutskirts: the camera may zoom out to the normal
    /// maximum, the view centres once wider than the map, and these fill the sides. Each side gets whole ground chunk columns mirrored about the map edge
    /// (seamless at the edge: col 0 flipped on the left, col 1 flipped on the right, then alternating), then flat meadow green beyond. No collision / props. V5.0 (16/12) is 96 wide: still used, ultra-wide zoom-out can show past both sides.
    /// </summary>
    public static class SweetCitadel2Outskirts
    {
        const int MaxCols = 2;
        static readonly Color Meadow = new Color(0.45f, 0.71f, 0.08f); // mean of the painted grass along both side edges
        static readonly List<string> loaded = new List<string>();

        /// <summary>Adds the side ground under mapRoot on Sweet Citadel 2 (WorldBuilder.Rebuild, flat 2D view only).</summary>
        public static void Build(Transform mapRoot, IGameMap map, float aspect)
        {
            if (!SweetCitadel2Map.Is(map) || View25D.Active || Map3D.Active) return;
            int chunkCols = map.GroundChunkCols, rows = map.GroundChunkRows;
            float mapW = GameConfig.MapW, mapH = GameConfig.MapH, chunkW = mapW / chunkCols, chunkH = mapH / rows;
            float widest = CameraWheelZoom.MaxHalfHeight() * 2f * Mathf.Max(aspect, 2.4f);   // at least 21:9 (the user plays ultra-wide)
            int cols = Mathf.Clamp(Mathf.CeilToInt((widest - mapW) * 0.5f / chunkW), 1, MaxCols);
            var root = new GameObject("SweetCitadel2Outskirts").transform;
            root.SetParent(mapRoot, false);
            string prefix = map.GroundTexture;
            for (int r = 0; r < rows; r++)
            {
                // GroundTexture rows count from the top (r0 = north), world y grows upwards
                float y = mapH - (r + 1) * chunkH;
                for (int k = 0; k < cols; k++)
                {
                    bool flip = k % 2 == 0;   // first column out is the mirror of the edge column, the next one un-mirrored again (seamless)
                    int left = flip ? 0 : chunkCols - 1, right = flip ? chunkCols - 1 : 0;
                    Chunk(root, prefix, r, left, flip, -(k + 1) * chunkW, y, chunkW, chunkH);
                    Chunk(root, prefix, r, right, flip, mapW + k * chunkW, y, chunkW, chunkH);
                }
            }
            float far = 4096f, cut = cols * chunkW;
            Flat(root, new Rect(-cut - far, -far, far, mapH + 2f * far));
            Flat(root, new Rect(mapW + cut, -far, far, mapH + 2f * far));
        }

        static void Chunk(Transform root, string prefix, int r, int c, bool flip, float x, float y, float w, float h)
        {
            string path = prefix + "-r" + r + "c" + c;
            Texture2D tex = SpriteSheet.TryLoad(path);
            if (tex == null) return;
            if (!loaded.Contains(path)) loaded.Add(path);
            Sprite s = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f), tex.width / w, 0, SpriteMeshType.FullRect);
            SpriteRenderer sr = ProceduralSprites.Child(root, "SC2Outskirt_r" + r + "c" + c, s);
            sr.sortingOrder = GameConfig.GroundOrder;
            sr.flipX = flip;
            sr.transform.position = new Vector3(x + w * 0.5f, y + h * 0.5f, 0f);
        }

        static void Flat(Transform root, Rect r)
        {
            SpriteRenderer sr = ProceduralSprites.Child(root, "SC2OutskirtMeadow", ProceduralSprites.White(false));
            sr.sortingOrder = GameConfig.GroundOrder - 1;
            sr.color = Meadow;
            sr.transform.localScale = new Vector3(r.width, r.height, 1f);
            sr.transform.position = new Vector3(r.x + r.width * 0.5f, r.y + r.height * 0.5f, 0f);
        }

        /// <summary>Frees the chunks loaded for the sides (WorldBuilder.UnloadGround).</summary>
        public static void Unload()
        {
            foreach (string p in loaded) SpriteSheet.Unload(p);
            loaded.Clear();
        }
    }
}
