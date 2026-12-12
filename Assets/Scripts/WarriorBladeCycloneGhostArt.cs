using System.Collections.Generic;
using UnityEngine;

namespace ZenoniaProto
{
    /// <summary>
    /// Afterimage art of the Blade Cyclone V2 flying greatsword (ChatGPT 4.1: "champagne -> vàng nhạt -> trắng thép", the real blade keeps its colours):
    /// the equipped greatsword tier recoloured once per tier into the Warrior palette by brightness — dark parts Outer #B2A873, mid Body #D5C378,
    /// bright Bright #F5EA7C -> Core #FEFDF8 — mixed 70 / 30 with the art's own colour, the art's own alpha, plus a 2 px Outer silhouette rim
    /// (review r1: the plain champagne copies vanished on snow). The source texture is not CPU-readable in a player,
    /// so it is copied through a RenderTexture (GPU blit + ReadPixels) once, then cached for the session.
    /// </summary>
    public static class WarriorBladeCycloneGhostArt
    {
        static readonly Dictionary<int, Sprite> Cache = new Dictionary<int, Sprite>();
        static readonly Color Outer = Hex(0xB2A873), Body = Hex(0xD5C378), Bright = Hex(0xF5EA7C), Core = Hex(0xFEFDF8);

        static Color Hex(int rgb) { return new Color(((rgb >> 16) & 255) / 255f, ((rgb >> 8) & 255) / 255f, (rgb & 255) / 255f, 1f); }

        /// <summary>The recoloured sprite of tier `tier` (same size / pivot as the blade: `len` units long), or null when the copy fails.
        /// `rim` = silhouette rim width in art pixels (2 for the near ghosts, 1 for the far ones: review r4 P1.1).</summary>
        public static Sprite For(Texture2D src, int tier, float len, int rim = 2)
        {
            Sprite s;
            int key = tier * 10 + rim;
            if (Cache.TryGetValue(key, out s) && s != null) return s;
            Texture2D t = Recolour(src, rim);
            if (t == null) return null;
            s = Sprite.Create(t, new Rect(0, 0, t.width, t.height), new Vector2(0.5f, 0.5f), t.height / len);
            Cache[key] = s;
            return s;
        }

        static Texture2D Recolour(Texture2D src, int rim)
        {
            RenderTexture rt = null, prev = RenderTexture.active;
            try
            {
                rt = RenderTexture.GetTemporary(src.width, src.height, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
                Graphics.Blit(src, rt);
                RenderTexture.active = rt;
                var t = new Texture2D(src.width, src.height, TextureFormat.RGBA32, false) { name = src.name + "-ghost", wrapMode = TextureWrapMode.Clamp };
                t.ReadPixels(new Rect(0, 0, src.width, src.height), 0, 0);
                Color[] px = t.GetPixels(), outp = new Color[px.Length];
                int w = src.width, h = src.height;
                for (int i = 0; i < px.Length; i++)
                {
                    Color c = px[i];
                    if (c.a <= 0.01f) { outp[i] = new Color(0f, 0f, 0f, 0f); continue; }
                    float l = Mathf.Clamp01(0.3f * c.r + 0.59f * c.g + 0.11f * c.b);
                    // review r1 P0.1: 70 % champagne (darkest lines Outer, brightest 15 % ivory) + 30 % the art's own colour, so hilt, guard and blade still read
                    Color o = l < 0.45f ? Color.Lerp(Outer, Body, l / 0.45f) : l < 0.85f ? Color.Lerp(Body, Bright, (l - 0.45f) / 0.4f) : Color.Lerp(Bright, Core, (l - 0.85f) / 0.15f);
                    o = Color.Lerp(c, o, 0.7f);
                    o.a = c.a;
                    outp[i] = o;
                }
                // a 2 px Outer #B2A873 silhouette rim round the art (alpha = the neighbour's), so the ghost keeps its shape on snow
                for (int y = 0; y < h; y++)
                    for (int x = 0; x < w; x++)
                    {
                        int i = y * w + x;
                        if (px[i].a > 0.5f) continue;
                        float best = 0f;
                        for (int dy = -rim; dy <= rim && best < 1f; dy++)
                            for (int dx = -rim; dx <= rim; dx++)
                            {
                                int xx = x + dx, yy = y + dy;
                                if (xx < 0 || yy < 0 || xx >= w || yy >= h) continue;
                                best = Mathf.Max(best, px[yy * w + xx].a);
                            }
                        if (best > outp[i].a) outp[i] = new Color(Outer.r, Outer.g, Outer.b, best);
                    }
                t.SetPixels(outp);
                t.Apply(false, true);
                return t;
            }
            catch (System.Exception e) { Debug.LogWarning("[ZenoniaProto] Blade Cyclone ghost art: " + e.Message); return null; }
            finally
            {
                RenderTexture.active = prev;
                if (rt != null) RenderTexture.ReleaseTemporary(rt);
            }
        }
    }
}
