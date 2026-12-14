using System.Collections.Generic;
using UnityEngine;

namespace ZenoniaProto
{
    /// <summary>
    /// How much of a sprite's rect its painting really fills (alpha bounds), so the journal can size item / skill icons by what is
    /// visible (ChatGPT review R1, B01: a 256 px icon painted in its middle 140 px looks like a thumbnail). Measured once per sprite by
    /// blitting its texture to a small render texture and reading the alpha back (game textures are not CPU-readable); cached.
    /// </summary>
    public static class StarJournalIconFit
    {
        static readonly Dictionary<Sprite, float> cache = new Dictionary<Sprite, float>();
        const int Probe = 128;

        /// <summary>Largest side of the painted area / largest side of the sprite rect (0.2 .. 1).</summary>
        public static float Fill(Sprite s)
        {
            if (s == null) return 1f;
            float f;
            if (cache.TryGetValue(s, out f)) return f;
            f = Measure(s);
            cache[s] = f;
            return f;
        }

        static float Measure(Sprite s)
        {
            Texture tex = s.texture;
            if (tex == null) return 1f;
            Rect r = s.textureRect;
            RenderTexture rt = RenderTexture.GetTemporary(Probe, Probe, 0, RenderTextureFormat.ARGB32);
            RenderTexture prev = RenderTexture.active;
            try
            {
                Vector2 scale = new Vector2(r.width / tex.width, r.height / tex.height), offset = new Vector2(r.x / tex.width, r.y / tex.height);
                Graphics.Blit(tex, rt, scale, offset);
                RenderTexture.active = rt;
                var read = new Texture2D(Probe, Probe, TextureFormat.RGBA32, false);
                read.ReadPixels(new Rect(0, 0, Probe, Probe), 0, 0);
                read.Apply(false);
                Color32[] px = read.GetPixels32();
                Object.Destroy(read);
                int x0 = Probe, y0 = Probe, x1 = -1, y1 = -1;
                for (int y = 0; y < Probe; y++)
                    for (int x = 0; x < Probe; x++)
                        if (px[y * Probe + x].a > 40) { if (x < x0) x0 = x; if (x > x1) x1 = x; if (y < y0) y0 = y; if (y > y1) y1 = y; }
                if (x1 < 0) return 1f;
                float w = (x1 - x0 + 1) / (float)Probe * r.width, h = (y1 - y0 + 1) / (float)Probe * r.height;
                return Mathf.Clamp(Mathf.Max(w, h) / Mathf.Max(r.width, r.height), 0.2f, 1f);
            }
            catch (System.Exception) { return 1f; }
            finally
            {
                RenderTexture.active = prev;
                RenderTexture.ReleaseTemporary(rt);
            }
        }
    }
}
