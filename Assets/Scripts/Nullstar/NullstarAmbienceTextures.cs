using UnityEngine;

namespace ZenoniaProto
{
    /// <summary>
    /// Runtime textures of the Nullstar Wastes ambience (NullstarAmbience): a soft irregular puff (Abyssal Breath) and a spiral swirl that fades to nothing at
    /// its rim (Dead Star Pulse, spun inside the crater ellipse). Generated once and cached; no painted FX frames.
    /// </summary>
    public static class NullstarAmbienceTextures
    {
        static Texture2D puff, swirl;

        static Texture2D New(string name, int n)
        {
            return new Texture2D(n, n, TextureFormat.RGBA32, false) { name = name, wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear, hideFlags = HideFlags.DontSave };
        }

        /// <summary>64 x 64 white smoke puff: soft round falloff broken by low-frequency noise so it does not read as a dot.</summary>
        public static Texture2D Puff()
        {
            if (puff != null) return puff;
            const int N = 64;
            puff = New("NS_Puff", N);
            var px = new Color32[N * N];
            for (int y = 0; y < N; y++)
                for (int x = 0; x < N; x++)
                {
                    float u = (x + 0.5f) / N * 2f - 1f, v = (y + 0.5f) / N * 2f - 1f, d = Mathf.Sqrt(u * u + v * v);
                    float n = Mathf.PerlinNoise(x * 0.09f + 3.1f, y * 0.09f + 7.7f) * 0.6f + Mathf.PerlinNoise(x * 0.21f, y * 0.21f + 1.3f) * 0.4f;
                    float a = Mathf.Clamp01(1f - d * (0.75f + 0.5f * n)); a = a * a * (3f - 2f * a);
                    px[y * N + x] = new Color32(255, 255, 255, (byte)(255 * a));
                }
            puff.SetPixels32(px); puff.Apply(false, true);
            return puff;
        }

        /// <summary>128 x 128 white spiral: 3 arms winding into the centre (log spiral), transparent at the rim (r > 0.9) and in a small dark eye.</summary>
        public static Texture2D Swirl()
        {
            if (swirl != null) return swirl;
            const int N = 128;
            swirl = New("NS_Swirl", N);
            var px = new Color32[N * N];
            for (int y = 0; y < N; y++)
                for (int x = 0; x < N; x++)
                {
                    float u = (x + 0.5f) / N * 2f - 1f, v = (y + 0.5f) / N * 2f - 1f, r = Mathf.Sqrt(u * u + v * v);
                    float th = Mathf.Atan2(v, u);
                    float arm = 0.5f + 0.5f * Mathf.Sin(3f * th + 5.5f * Mathf.Log(r + 0.05f));
                    arm = Mathf.Pow(arm, 2.2f);
                    float rim = Mathf.Clamp01((0.92f - r) / 0.3f), eye = Mathf.Clamp01((r - 0.08f) / 0.15f);
                    float grain = 0.8f + 0.2f * Mathf.PerlinNoise(x * 0.15f, y * 0.15f);
                    float a = Mathf.Clamp01(arm * rim * rim * eye * grain);
                    px[y * N + x] = new Color32(255, 255, 255, (byte)(255 * a));
                }
            swirl.SetPixels32(px); swirl.Apply(false, true);
            return swirl;
        }
    }
}
