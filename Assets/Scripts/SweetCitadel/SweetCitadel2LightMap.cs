using UnityEngine;

namespace ZenoniaProto
{
    /// <summary>
    /// Sweet Citadel 2 lighting V6.5 (16/12/2026, ChatGPT comparison with the reference beach game, docs/reference/art-direction/world-style-reference/
    /// sc2-v64-lighting-vs-ref-chatgpt.txt P0): one big low-frequency light map over the whole map, drawn once on the ground layer (GroundOrder + 9: over the
    /// painting and the shadow composite, under every unit) with a 2x multiply. About a quarter of the ground in soft shade (-10..-15 %, 5-12 tile patches,
    /// 2-4 tile feather), sun zones +5..+10 % (slightly warm), accent spots +12..+18 %; extra shade at the castle wall foot and down-right of the cotton
    /// trees; the Sugar Knight fields get a little more contrast. Units are not touched (hero / monsters stay readable). Map 2 only, rebuilt with the map.
    /// </summary>
    public sealed class SweetCitadel2LightMap
    {
        const float T = SweetCitadelAmbience.T;
        const int PerTile = 2;
        readonly float[] f;     // brightness factor per texel (1 = neutral)
        readonly int w, h;

        public SweetCitadel2LightMap(Transform owner, IGameMap map, WorldLightPreset pr)
        {
            Vector2[] accentTiles = pr.Accents; Rect[] knightFields = pr.StrongFields; Rect band = pr.ShadeBand;
            TileMapBase tm = map as TileMapBase;
            bool beach = pr == WorldLightPreset.Sunshore;
            w = map.Width * PerTile; h = map.Height * PerTile;
            f = new float[w * h];
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    float tx = (x + 0.5f) / PerTile, ty = (y + 0.5f) / PerTile;     // tiles, y from the top
                    float n = 0.6f * Noise(tx / 7f, ty / 7f, 1) + 0.4f * Noise(tx / 13f, ty / 13f, 2);
                    float v = 1f - pr.ShadeDepth * (1f - Mathf.SmoothStep(0.30f, 0.42f, n))   // shade -15-18 % (user 16/12)
                         + pr.SunBoost * Mathf.SmoothStep(0.52f, 0.64f, n);   // sun zones +9 % (V6.6)
                    if (beach)
                    {
                        // Mathf.SmoothStep interpolates values, so normalise the noise first.
                        float shade = 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(.28f, .49f, n));
                        float sun = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(.49f, .72f, n));
                        v = 1f - pr.ShadeDepth * shade + pr.SunBoost * sun;
                    }
                    if (band.width > 0f && band.Contains(new Vector2(tx, ty))) v *= 1f - 0.12f * Mathf.Clamp01(Mathf.Min(ty - band.yMin, band.yMax - ty) / 2f);   // castle wall foot (preset band)
                    foreach (Rect r in knightFields) if (r.Contains(new Vector2(tx, ty))) v = 1f + (v - 1f) * 1.3f;
                    if (tm != null && IsWater(tm, pr, tx, ty)) v = 1f + pr.SunBoost;   // sun on the sea, no shade (beach trial 16/12; the old beach god rays lit the water)
                    f[y * w + x] = v;
                }
            foreach (MapProp p in map.Props)                                   // soft shade down-right of every cotton tree crown
            {
                if (string.IsNullOrEmpty(pr.ShadeUnderProps) || p.Type.IndexOf(pr.ShadeUnderProps, System.StringComparison.Ordinal) < 0) continue;
                float r = p.Type.Contains("Large") || p.Type.Contains("Palm") ? 3.2f : 2.2f;
                Vector2 offset = beach ? FakeSun.Direction * 2f : new Vector2(1.6f, -1.2f);
                Stamp(p.Tx + offset.x, p.Ty - offset.y, r, 0.88f);
            }
            Blur(3); Blur(3);
            foreach (Vector2 a in accentTiles)                                  // accents after the blur so they keep their +15 % (soft 3.5 tile radius)
                for (int y = 0; y < h; y++)
                    for (int x = 0; x < w; x++)
                    {
                        float d = Vector2.Distance(a, new Vector2((x + 0.5f) / PerTile, (y + 0.5f) / PerTile)) / 3.5f;
                        if (d < 1f) f[y * w + x] = Mathf.Max(f[y * w + x], 1f) + pr.AccentBoost * (1f - d * d) * (1f - d * d);   // accents (preset)
                    }
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear, hideFlags = HideFlags.DontSave, name = "SC2_LightMap" };
            var px = new Color32[w * h];
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    float v = f[y * w + x];
                    Vector3 c = v >= 1f ? new Vector3(1.02f, 1f, 0.95f) : new Vector3(0.99f, 0.98f, 1.02f);   // sun warm, shade a touch violet (never grey / cold)
                    if (IsWater(tm, pr, (x + 0.5f) / PerTile, (y + 0.5f) / PerTile)) c = Vector3.one;   // neutral on water: a warm tint dulls the turquoise
                    c = Vector3.Lerp(Vector3.one, c, Mathf.Abs(v - 1f) * 6f) * v * 0.5f;
                    px[(h - 1 - y) * w + x] = new Color32(B(c.x), B(c.y), B(c.z), 255);   // texture rows bottom-up = world y up
                }
            tex.SetPixels32(px); tex.Apply(false, true);
            Shader sh = Resources.Load<Shader>("Shaders/SweetLightMap2x");
            if (sh == null || !sh.isSupported) return;
            var go = new GameObject("SC2_LightMap");
            go.transform.SetParent(owner, false);
            var mesh = new Mesh { name = "SC2_LightMapQuad", hideFlags = HideFlags.DontSave };
            float mw = map.Width * T, mh = map.Height * T;
            mesh.vertices = new[] { new Vector3(0f, GameConfig.MapH - mh, 0f), new Vector3(0f, GameConfig.MapH, 0f), new Vector3(mw, GameConfig.MapH, 0f), new Vector3(mw, GameConfig.MapH - mh, 0f) };
            mesh.uv = new[] { new Vector2(0f, 0f), new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(1f, 0f) };
            mesh.triangles = new[] { 0, 1, 2, 0, 2, 3 };
            mesh.RecalculateBounds();
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = new Material(sh) { name = "SC2_LightMap", hideFlags = HideFlags.DontSave, mainTexture = tex };   // own runtime instance
            mr.sortingOrder = GameConfig.GroundOrder + 9;
        }

        /// <summary>Brightness factor at a world point (1 = neutral): the motes spawn more where it is sunny.</summary>
        public float At(Vector2 world)
        {
            int x = Mathf.Clamp((int)(world.x / T * PerTile), 0, w - 1), y = Mathf.Clamp((int)((GameConfig.MapH - world.y) / T * PerTile), 0, h - 1);
            return f[y * w + x];
        }

        void Stamp(float cx, float cy, float r, float k)
        {
            for (int y = Mathf.Max(0, (int)((cy - r) * PerTile)); y < Mathf.Min(h, (int)((cy + r) * PerTile) + 1); y++)
                for (int x = Mathf.Max(0, (int)((cx - r) * PerTile)); x < Mathf.Min(w, (int)((cx + r) * PerTile) + 1); x++)
                {
                    float d = Vector2.Distance(new Vector2((x + 0.5f) / PerTile, (y + 0.5f) / PerTile), new Vector2(cx, cy * 1f)) / r;
                    if (d < 1f) f[y * w + x] *= Mathf.Lerp(k, 1f, d * d);
                }
        }

        static bool IsWater(TileMapBase tm, WorldLightPreset pr, float tx, float ty)
        {
            return tm != null && pr.WaterChar != '\0' && tm.CharAt((int)tx, (int)ty) == pr.WaterChar;
        }

        void Blur(int r)
        {
            var tmp = new float[f.Length];
            for (int pass = 0; pass < 2; pass++)
                for (int y = 0; y < h; y++)
                    for (int x = 0; x < w; x++)
                    {
                        float s = 0f; int n = 0;
                        for (int k = -r; k <= r; k++)
                        {
                            int xx = pass == 0 ? Mathf.Clamp(x + k, 0, w - 1) : x, yy = pass == 0 ? y : Mathf.Clamp(y + k, 0, h - 1);
                            s += (pass == 0 ? f : tmp)[yy * w + xx]; n++;
                        }
                        if (pass == 0) tmp[y * w + x] = s / n; else f[y * w + x] = s / n;
                    }
        }

        static byte B(float v) { return (byte)Mathf.Clamp(Mathf.RoundToInt(v * 255f), 0, 255); }

        static float Noise(float x, float y, int seed)
        {
            int ix = Mathf.FloorToInt(x), iy = Mathf.FloorToInt(y);
            float fx = x - ix, fy = y - iy;
            fx = fx * fx * (3f - 2f * fx); fy = fy * fy * (3f - 2f * fy);
            return Mathf.Lerp(Mathf.Lerp(H(ix, iy, seed), H(ix + 1, iy, seed), fx), Mathf.Lerp(H(ix, iy + 1, seed), H(ix + 1, iy + 1, seed), fx), fy);
        }

        static float H(int x, int y, int s)
        {
            uint n = (uint)(x * 374761393 + y * 668265263 + s * 982451653);
            n = (n ^ (n >> 13)) * 1274126177u;
            return ((n ^ (n >> 16)) & 0xffff) / 65535f;
        }
    }
}
