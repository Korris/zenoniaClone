using System.Collections.Generic;
using UnityEngine;

namespace ZenoniaProto
{
    /// <summary>
    /// Sweet Citadel 2 V6.5 very light vignette (sc2-v64-lighting-vs-ref-chatgpt.txt P1: 0.15, #695744): the project is not on URP / Volumes, so it is a
    /// world sprite fitted to the camera view every frame, drawn over the world (units included) but under combat FX, HP bars and the HUD canvas.
    /// Map 2 only (it lives under the map's ambience root and is destroyed with the map). Contrast / saturation / temperature grading is not done
    /// (no post-process stack here, and rules 1a keep global grading off).
    /// </summary>
    public static class SweetCitadel2Vignette
    {
        static readonly Color Tint = new Color(0.412f, 0.341f, 0.267f);   // #695744

        public static SpriteRenderer Create(Transform root, List<Renderer> all)
        {
            const int n = 128;
            var tex = new Texture2D(n, n, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear, hideFlags = HideFlags.DontSave };
            var px = new Color32[n * n];
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    float dx = (x + 0.5f) / n * 2f - 1f, dy = (y + 0.5f) / n * 2f - 1f, r = Mathf.Sqrt(dx * dx + dy * dy) / 1.414f;
                    float a = 0.15f * Mathf.SmoothStep(0.45f, 1f, r);       // centre clear, corners 15 %
                    px[y * n + x] = new Color32(255, 255, 255, (byte)(255f * a));
                }
            tex.SetPixels32(px); tex.Apply(false, true);
            SpriteRenderer sr = ProceduralSprites.Child(root, "SC2_Vignette", Sprite.Create(tex, new Rect(0, 0, n, n), new Vector2(0.5f, 0.5f), 1f, 0, SpriteMeshType.FullRect));
            sr.color = Tint;
            sr.sortingOrder = FeelConfig.FxOrder - 90;   // over the world, under combat FX / HP bars / the HUD canvas
            all.Add(sr);
            return sr;
        }

        public static void Fit(SpriteRenderer sr, Vector2 cam, float halfW, float halfH)
        {
            if (sr == null) return;
            Vector2 s = sr.sprite.bounds.size;
            sr.transform.position = new Vector3(cam.x, cam.y, 0f);
            sr.transform.localScale = new Vector3(halfW * 2.04f / s.x, halfH * 2.04f / s.y, 1f);
        }
    }
}
