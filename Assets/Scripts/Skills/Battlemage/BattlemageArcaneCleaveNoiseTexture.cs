using UnityEngine;

namespace ZenoniaProto
{
    /// <summary>
    /// _NoiseTex of the BM01 sprite swipe (Shaders/ArcaneCleaveSpriteSwipe): tileable streaky value noise, fine across the arc and stretched
    /// along it, so the dissolve eats the painted crescent into long energy strands. Built once in code (128 x 128, wraps on both axes).
    /// </summary>
    public static class BattlemageArcaneCleaveNoiseTexture
    {
        static Texture2D noise;

        public static Texture2D Get { get { return noise != null ? noise : noise = Make(128, 128); } }

        /// <summary>Periodic value noise: `gx` x `gy` random grid, smooth interpolation, wraps on both axes.</summary>
        static float Periodic(float[] g, int gx, int gy, float u, float v)
        {
            float fx = u * gx, fy = v * gy;
            int x0 = Mathf.FloorToInt(fx), y0 = Mathf.FloorToInt(fy);
            float tx = fx - x0, ty = fy - y0;
            tx = tx * tx * (3f - 2f * tx); ty = ty * ty * (3f - 2f * ty);
            int xa = ((x0 % gx) + gx) % gx, xb = (xa + 1) % gx, ya = ((y0 % gy) + gy) % gy, yb = (ya + 1) % gy;
            float a = Mathf.Lerp(g[ya * gx + xa], g[ya * gx + xb], tx), b = Mathf.Lerp(g[yb * gx + xa], g[yb * gx + xb], tx);
            return Mathf.Lerp(a, b, ty);
        }

        static float[] Grid(System.Random rnd, int n)
        {
            var g = new float[n];
            for (int i = 0; i < n; i++) g[i] = (float)rnd.NextDouble();
            return g;
        }

        static Texture2D Make(int w, int h)
        {
            var t = new Texture2D(w, h, TextureFormat.RGBA32, false, true)
            { name = "BmCleaveStreakNoise", wrapMode = TextureWrapMode.Repeat, filterMode = FilterMode.Bilinear, hideFlags = HideFlags.DontSave };
            var rnd = new System.Random(4071);
            // streaks: coarse along x (the arc), fine across y; two octaves + a sharpening curve
            int ax = 3, ay = 22, bx = 6, by = 44;
            float[] g1 = Grid(rnd, ax * ay), g2 = Grid(rnd, bx * by);
            var px = new Color32[w * h];
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    float u = (float)x / w, v = (float)y / h;
                    float n = 0.68f * Periodic(g1, ax, ay, u, v) + 0.32f * Periodic(g2, bx, by, u, v);
                    n = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((n - 0.2f) / 0.6f));
                    byte b = (byte)Mathf.RoundToInt(n * 255f);
                    px[y * w + x] = new Color32(b, b, b, 255);
                }
            t.SetPixels32(px);
            t.Apply(false, true);
            return t;
        }
    }
}
