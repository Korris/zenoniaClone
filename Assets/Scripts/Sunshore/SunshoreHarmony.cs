using UnityEngine;

namespace ZenoniaProto
{
    /// <summary>
    /// Sunshore Beach colour harmony of the units (12/12/2026, ChatGPT verdict "heroes / monsters look like stickers on the beach",
    /// docs/reference/art-direction/beach-tone/sunshore-beach/sunshore-sticker-verdict-chatgpt.txt section 5 P1 "Sunshore Color Harmony").
    /// Minimal rebuild of the deleted Environment Harmony V2.1: one global grade read by the two unit sprite shaders (SpriteFlash = monsters and the
    /// plain hero layers, HeroRecolor = hair / body / face; Resources/Shaders/UnitGrade.cginc): beach ambient #F2D7A6 at 18 % (verdict 8 % was invisible),
    /// saturation x0.97, contrast x0.98, sea bounce #A8DCE5 up to 8 % near the shore (a blurred per-tile weight map, so the change spreads over ~1.5 tiles = ~300 ms of walking).
    /// Single tint for every material (the material-weighted factors of the verdict need masks the layers do not have). Never a full-screen filter,
    /// never alpha, never blur. Off (all globals zero) on every other map, in 2.5D / 3D, and with `--beach-harmony off` (A/B; FakeSun reads the same flag
    /// for the beach shadows). The plain hero layers (weapon, hand, collar...) still on Sprites-Default are moved to SpriteFlash so they take the grade too.
    /// </summary>
    public static class SunshoreHarmony
    {
        static readonly int GradeId = Shader.PropertyToID("_UnitGrade"), AmbientId = Shader.PropertyToID("_UnitGradeAmbient"),
            BounceId = Shader.PropertyToID("_UnitGradeBounce"), BounceTexId = Shader.PropertyToID("_UnitGradeBounceTex"), MapId = Shader.PropertyToID("_UnitGradeMap");
        static Texture2D bounceTex;
        static float nextSwap;

        // 12/12 A/B: the verdict's 8 % ambient / 5 % bounce changed the hero by 1-2 levels of 255 (invisible); coordinator: 15-20 % / up to 8 %
        public const float AmbientAmount = 0.13f, Saturation = 0.94f, Contrast = 0.90f, BounceMax = 0.06f;
        static string bounceMap;
        public static readonly Color Ambient = new Color(0xF2 / 255f, 0xD7 / 255f, 0xA6 / 255f), Bounce = new Color(0xA8 / 255f, 0xDC / 255f, 0xE5 / 255f);

        /// <summary>The grade runs on this map (Sunshore, flat 2D, drawing window, not switched off).</summary>
        public static bool ActiveFor(IGameMap map)
        {
            return SunshoreBeachMap.Is(map) && FakeSun.BeachHarmonyAllowed && !View25D.Active && !Map3D.Active && NetMode.RendersFx;
        }

        /// <summary>Sets or clears the globals for the map just built (WorldBuilder.Rebuild, every map).</summary>
        public static void Apply(IGameMap map)
        {
            if (!ActiveFor(map) || !(map is TileMapBase tiles))
            {
                Shader.SetGlobalVector(GradeId, Vector4.zero);
                return;
            }
            if (bounceTex == null || bounceMap != map.Id)
            {
                if (bounceTex != null) Object.Destroy(bounceTex);
                bounceTex = BuildBounce(tiles);
                bounceMap = map.Id;
            }
            Shader.SetGlobalTexture(BounceTexId, bounceTex);
            Shader.SetGlobalVector(MapId, new Vector4(GameConfig.MapW, GameConfig.MapH, 0f, 0f));
            Shader.SetGlobalVector(AmbientId, Ambient);
            Shader.SetGlobalVector(BounceId, new Vector4(Bounce.r, Bounce.g, Bounce.b, BounceMax));
            Shader.SetGlobalVector(GradeId, new Vector4(Saturation, Contrast, AmbientAmount, 1f));
            nextSwap = 0f;
        }

        /// <summary>Per-tile sea-bounce weight: 1 on walkable tiles touching water, fading to 0 three tiles inland, then a 3x3 blur twice.
        /// Row 0 of the map is the top: texture row = Height-1-ty (world y up).</summary>
        static Texture2D BuildBounce(TileMapBase m)
        {
            int w = m.Width, h = m.Height;
            var d = new float[w * h];
            for (int ty = 0; ty < h; ty++)
                for (int tx = 0; tx < w; tx++)
                {
                    float best = 9f;
                    for (int dy = -3; dy <= 3; dy++)
                        for (int dx = -3; dx <= 3; dx++)
                            if (m.CharAt(tx + dx, ty + dy) == 'w') best = Mathf.Min(best, Mathf.Sqrt(dx * dx + dy * dy));
                    d[ty * w + tx] = Mathf.Clamp01((3.5f - best) / 2.5f);
                }
            for (int pass = 0; pass < 2; pass++) d = Blur(d, w, h);
            var px = new Color32[w * h];
            for (int ty = 0; ty < h; ty++)
                for (int tx = 0; tx < w; tx++) { byte v = (byte)Mathf.RoundToInt(d[ty * w + tx] * 255f); px[(h - 1 - ty) * w + tx] = new Color32(v, v, v, 255); }
            var t = new Texture2D(w, h, TextureFormat.RGBA32, false) { name = "SunshoreBounce", filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.DontSave };
            t.SetPixels32(px); t.Apply(false, true);
            return t;
        }

        static float[] Blur(float[] s, int w, int h)
        {
            var o = new float[s.Length];
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    float sum = 0f; int n = 0;
                    for (int dy = -1; dy <= 1; dy++) for (int dx = -1; dx <= 1; dx++)
                        { int xx = x + dx, yy = y + dy; if (xx < 0 || yy < 0 || xx >= w || yy >= h) continue; sum += s[yy * w + xx]; n++; }
                    o[y * w + x] = sum / n;
                }
            return o;
        }

        /// <summary>Called by SunshoreAmbience.Update: once a second, hero layers drawn with the default sprite material ("L_*" children of
        /// HeroLayeredView) move to SpriteFlash, the same look plus the grade. Heroes joining later are picked up on the next pass.</summary>
        public static void TickMaterials()
        {
            if (Time.unscaledTime < nextSwap) return;
            nextSwap = Time.unscaledTime + 1f;
            Material flash = FeelMaterials.SpriteFlash;
            if (flash == null) return;
            foreach (SpriteRenderer sr in Object.FindObjectsByType<SpriteRenderer>(FindObjectsSortMode.None))
            {
                Material m = sr.sharedMaterial;
                if (m == null || m.shader == null || m.shader.name != "Sprites/Default") continue;
                if (!sr.name.StartsWith("L_", System.StringComparison.Ordinal) &&
                    !(sr.transform.parent != null && sr.transform.parent.name.StartsWith("AstralKinHero_", System.StringComparison.Ordinal) && sr.name != "Shadow")) continue;
                if (m.shader != null && m.shader.name == "Sprites/Default") sr.sharedMaterial = flash;
            }
        }
    }
}
