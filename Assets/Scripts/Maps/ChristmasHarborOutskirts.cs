using UnityEngine;

namespace ZenoniaProto
{
    /// <summary>
    /// Render-only ground around Christmas Harbor (18/12/2026, user: "map christmas harbour làm cách nào để zoom out được"). The map is only 36 x 24
    /// tiles (576 x 384), so the "never show past the map" cap (CameraFollow.MapFitHalf) stopped the wheel at ~1.5x. Like SweetCitadel2Outskirts:
    /// the camera may zoom out to the normal maximum, the view centres once wider / taller than the map, and the single painted backdrop is drawn
    /// mirrored on all 8 sides (seamless at every edge: forest north, sea south), then flat snow / sea colour beyond. No collision / props.
    /// </summary>
    public static class ChristmasHarborOutskirts
    {
        static readonly Color Snow = new Color(0.93f, 0.93f, 0.97f); // flat fill past the mirrored copies (north half)
        static readonly Color Sea = new Color(0.05f, 0.45f, 0.70f);  // flat fill past the mirrored copies (south half)

        public static bool Is(IGameMap map) { return map != null && map.Id == ChristmasHarborMap.MapId; }

        /// <summary>Adds the mirrored ground under mapRoot on Christmas Harbor (WorldBuilder.Rebuild, flat 2D view only).</summary>
        public static void Build(Transform mapRoot, IGameMap map)
        {
            if (!Is(map) || View25D.Active || Map3D.Active) return;
            Texture2D tex = SpriteSheet.TryLoad(map.GroundTexture); // same texture as the map itself: WorldBuilder.UnloadGround frees it
            if (tex == null) return;
            float w = GameConfig.MapW, h = GameConfig.MapH;
            var root = new GameObject("ChristmasHarborOutskirts").transform;
            root.SetParent(mapRoot, false);
            Sprite s = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f), tex.width / w, 0, SpriteMeshType.FullRect);
            for (int dx = -1; dx <= 1; dx++)
                for (int dy = -1; dy <= 1; dy++)
                {
                    if (dx == 0 && dy == 0) continue; // the map itself
                    SpriteRenderer sr = ProceduralSprites.Child(root, "HarborOutskirt_" + dx + "_" + dy, s);
                    sr.sortingOrder = GameConfig.GroundOrder;
                    sr.flipX = dx != 0; // mirror about the shared edge so the art continues without a seam
                    sr.flipY = dy != 0;
                    sr.transform.position = new Vector3(w * (dx + 0.5f), h * (dy + 0.5f), 0f);
                }
            float far = 4096f;
            Flat(root, new Rect(-w - far, h * 0.5f, 3f * w + 2f * far, far + 1.5f * h), Snow); // north half past the copies
            Flat(root, new Rect(-w - far, -h - far, 3f * w + 2f * far, far + 1.5f * h), Sea); // south half
        }

        static void Flat(Transform root, Rect r, Color color)
        {
            SpriteRenderer sr = ProceduralSprites.Child(root, "HarborOutskirtFill", ProceduralSprites.White(false));
            sr.sortingOrder = GameConfig.GroundOrder - 1;
            sr.color = color;
            sr.transform.localScale = new Vector3(r.width, r.height, 1f);
            sr.transform.position = new Vector3(r.x + r.width * 0.5f, r.y + r.height * 0.5f, 0f);
        }
    }
}
