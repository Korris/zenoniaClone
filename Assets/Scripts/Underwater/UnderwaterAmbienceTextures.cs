using UnityEngine;

namespace ZenoniaProto
{
    /// <summary>
    /// Small runtime textures / meshes of the sea-floor look (UnderwaterAmbience): a soft light-shaft gradient, a bubble (thin ring + highlight), a soft dot
    /// (plankton / glow halo) and the kelp strip mesh bent by the UnderwaterSway shader. All generated once and cached; nothing painted as FX frames.
    /// </summary>
    public static class UnderwaterAmbienceTextures
    {
        static Texture2D shaft, bubble, dot;

        static Texture2D New(string name, int w, int h)
        {
            return new Texture2D(w, h, TextureFormat.RGBA32, false) { name = name, wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear, hideFlags = HideFlags.DontSave };
        }

        /// <summary>64 x 256 white light shaft: gaussian across, soft at both ends, a little brighter toward the surface, a few faint streaks along it.</summary>
        public static Texture2D Shaft()
        {
            if (shaft != null) return shaft;
            const int W = 64, H = 256;
            shaft = New("UW_Shaft", W, H);
            var px = new Color32[W * H];
            for (int y = 0; y < H; y++)
                for (int x = 0; x < W; x++)
                {
                    float u = (x + 0.5f) / W * 2f - 1f, v = (y + 0.5f) / H; // v 0 = floor end, 1 = surface end
                    float across = Mathf.Exp(-u * u * 3.2f);
                    float along = Mathf.SmoothStep(0f, 1f, v / 0.18f) * Mathf.SmoothStep(0f, 1f, (1f - v) / 0.35f) * (0.75f + 0.25f * v);   // even along the visible part (first build: the bright half sat 9+ tiles off screen)
                    float streak = 0.82f + 0.18f * Mathf.Sin(u * 17f + 1.3f) * Mathf.Sin(u * 7f);
                    px[y * W + x] = new Color32(255, 255, 255, (byte)(255 * Mathf.Clamp01(across * along * streak)));
                }
            shaft.SetPixels32(px); shaft.Apply(false, true);
            return shaft;
        }

        /// <summary>32 x 32 bubble: a thin bright ring, a faint fill and a small highlight up-left.</summary>
        public static Texture2D Bubble()
        {
            if (bubble != null) return bubble;
            const int N = 32;
            bubble = New("UW_Bubble", N, N);
            var px = new Color32[N * N];
            for (int y = 0; y < N; y++)
                for (int x = 0; x < N; x++)
                {
                    float u = (x + 0.5f) / N * 2f - 1f, v = (y + 0.5f) / N * 2f - 1f, d = Mathf.Sqrt(u * u + v * v);
                    float ring = Mathf.Clamp01(1f - Mathf.Abs(d - 0.82f) / 0.12f);
                    float fill = d < 0.8f ? 0.18f : 0f;
                    float hl = Mathf.Clamp01(1f - Mathf.Sqrt((u + 0.35f) * (u + 0.35f) + (v - 0.38f) * (v - 0.38f)) / 0.2f);
                    float a = Mathf.Clamp01(Mathf.Max(ring, Mathf.Max(fill, hl))) * (d < 0.97f ? 1f : 0f);
                    px[y * N + x] = new Color32(255, 255, 255, (byte)(255 * a));
                }
            bubble.SetPixels32(px); bubble.Apply(false, true);
            return bubble;
        }

        /// <summary>32 x 32 soft round dot (plankton, glow halos).</summary>
        public static Texture2D Dot()
        {
            if (dot != null) return dot;
            const int N = 32;
            dot = New("UW_Dot", N, N);
            var px = new Color32[N * N];
            for (int y = 0; y < N; y++)
                for (int x = 0; x < N; x++)
                {
                    float u = (x + 0.5f) / N * 2f - 1f, v = (y + 0.5f) / N * 2f - 1f, d = Mathf.Sqrt(u * u + v * v);
                    float a = Mathf.Clamp01(1f - d); a *= a;
                    px[y * N + x] = new Color32(255, 255, 255, (byte)(255 * a));
                }
            dot.SetPixels32(px); dot.Apply(false, true);
            return dot;
        }

        static Texture2D vignette, fish, jelly;

        /// <summary>64 x 64 edge vignette: clear in the middle, opaque toward the corners (tinted deep blue by the caller).</summary>
        public static Texture2D Vignette()
        {
            if (vignette != null) return vignette;
            const int N = 64;
            vignette = New("UW_Vignette", N, N);
            var px = new Color32[N * N];
            for (int y = 0; y < N; y++)
                for (int x = 0; x < N; x++)
                {
                    float u = (x + 0.5f) / N * 2f - 1f, v = (y + 0.5f) / N * 2f - 1f;
                    float d = Mathf.Sqrt(u * u * 0.8f + v * v);
                    float a = Mathf.SmoothStep(0f, 1f, (d - 0.55f) / 0.6f);
                    px[y * N + x] = new Color32(255, 255, 255, (byte)(255 * a));
                }
            vignette.SetPixels32(px); vignette.Apply(false, true);
            return vignette;
        }

        /// <summary>32 x 16 small fish silhouette swimming to screen-right (oval body + forked tail on the left).</summary>
        public static Texture2D Fish()
        {
            if (fish != null) return fish;
            const int W = 32, H = 16;
            fish = New("UW_Fish", W, H);
            var px = new Color32[W * H];
            for (int y = 0; y < H; y++)
                for (int x = 0; x < W; x++)
                {
                    float u = (x + 0.5f) / W, v = (y + 0.5f) / H * 2f - 1f;
                    float body = u > 0.28f ? 1f - Mathf.Pow((u - 0.64f) / 0.36f, 2f) - v * v / 0.3f : -1f;
                    float tail = u <= 0.32f ? (0.32f - u) * 3.4f - Mathf.Abs(Mathf.Abs(v) - 0.45f) * 2.4f : -1f;
                    float a = Mathf.Clamp01(Mathf.Max(body, tail) * 2.5f);   // soft edge (review 1: the hard silhouettes read like symbols)
                    px[y * W + x] = new Color32(255, 255, 255, (byte)(255 * a));
                }
            fish.SetPixels32(px); fish.Apply(false, true);
            return fish;
        }

        /// <summary>48 x 64 jellyfish glow: a soft bell on top and four faint trailing tentacles (additive, tinted by the caller).</summary>
        public static Texture2D Jelly()
        {
            if (jelly != null) return jelly;
            const int W = 48, H = 64;
            jelly = New("UW_Jelly", W, H);
            var px = new Color32[W * H];
            for (int y = 0; y < H; y++)
                for (int x = 0; x < W; x++)
                {
                    float u = (x + 0.5f) / W * 2f - 1f, v = (y + 0.5f) / H;            // v 1 = top
                    float bell = 0f;
                    if (v > 0.55f) { float dy = (v - 0.62f) / 0.36f; float d = u * u / 0.7f + dy * dy; bell = Mathf.Clamp01(1f - d) * (dy < 0f ? Mathf.Clamp01(1f + dy * 4f) : 1f); }
                    float tent = 0f;
                    if (v < 0.62f) for (int k = 0; k < 4; k++) { float cx = -0.45f + k * 0.3f + Mathf.Sin(v * 9f + k) * 0.06f; tent = Mathf.Max(tent, Mathf.Clamp01(1f - Mathf.Abs(u - cx) / 0.06f) * v / 0.62f * 0.6f); }
                    float a = Mathf.Clamp01(bell * 0.9f + tent);
                    px[y * W + x] = new Color32(255, 255, 255, (byte)(255 * a));
                }
            jelly.SetPixels32(px); jelly.Apply(false, true);
            return jelly;
        }

        /// <summary>Kelp strip: `w` x `h` world units, foot centred at the origin, `rows` rows so the sway bends smoothly (uv.y 0 foot .. 1 tip).</summary>
        public static Mesh KelpMesh(float w, float h, int rows = 10)
        {
            var m = new Mesh { name = "UW_Kelp", hideFlags = HideFlags.DontSave };
            var v = new Vector3[(rows + 1) * 2];
            var uv = new Vector2[v.Length];
            var tri = new int[rows * 6];
            for (int r = 0; r <= rows; r++)
            {
                float t = r / (float)rows;
                v[r * 2] = new Vector3(-w * 0.5f, t * h, 0f); v[r * 2 + 1] = new Vector3(w * 0.5f, t * h, 0f);
                uv[r * 2] = new Vector2(0f, t); uv[r * 2 + 1] = new Vector2(1f, t);
                if (r == rows) continue;
                int i = r * 6, a = r * 2;
                tri[i] = a; tri[i + 1] = a + 2; tri[i + 2] = a + 1; tri[i + 3] = a + 1; tri[i + 4] = a + 2; tri[i + 5] = a + 3;
            }
            m.vertices = v; m.uv = uv; m.triangles = tri;
            m.RecalculateBounds();
            m.bounds = new Bounds(m.bounds.center, m.bounds.size + new Vector3(12f, 4f, 0f)); // the sway moves the tip outside the rest pose
            return m;
        }
    }
}
