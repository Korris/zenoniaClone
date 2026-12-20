using System.Collections.Generic;
using UnityEngine;

namespace ZenoniaProto
{
    /// <summary>
    /// Sweet Citadel 2 air particles V6.5 (16/12/2026, sc2-v64-lighting-vs-ref-chatgpt.txt 3): three kinds, all in WORLD space (spawned around the view,
    /// then they stay with the ground when the camera moves or zooms):
    ///  - fine dust 30-45 on screen, 1-2.5 px, alpha 20-45 %, #FFF6DE;
    ///  - golden motes 15-25, 3-5 px, alpha 40-75 %, #FFE6A3, async twinkle 1.8-4.5 s with 10-15 % brighter flashes;
    ///  - soft bokeh 5-8, 6-11 px, alpha 10-25 %, #FFF6D0.
    /// About 8 spawns / s, life 6-12 s, slow noise drift, 1.5-2x denser where the light map is sunny. Ground layer (under units), pooled. Sizes are given
    /// at the default zoom (~4.5 px per world unit).
    /// </summary>
    public sealed class SweetCitadel2Motes
    {
        const float T = SweetCitadelAmbience.T, PxToUnits = 1f / 4.5f;
        sealed class Kind { public Color C; public int Want; public float MinPx, MaxPx, MinA, MaxA; public bool Twinkle, Core; public readonly List<Dot> Pool = new List<Dot>(); }
        sealed class Dot { public SpriteRenderer Sr; public bool Live; public Vector2 Pos, Vel; public float Age, Life, Peak, Tw, TwPhase, Seed; }
        readonly Kind[] kinds;
        readonly Sprite dot;
        readonly SweetCitadel2LightMap light;
        float acc;

        public SweetCitadel2Motes(Transform root, Material add, Sprite dot, List<Renderer> all, SweetCitadel2LightMap light, int order)
        {
            this.dot = dot; this.light = light;
            kinds = new[]
            {
                // V6.6 (ChatGPT 16/12: more readable, not denser)
                new Kind { C = new Color(1f, 0.973f, 0.91f), Want = 42, MinPx = 1.5f, MaxPx = 3f, MinA = 0.35f, MaxA = 0.55f },
                new Kind { C = new Color(1f, 0.902f, 0.627f), Want = 24, MinPx = 3f, MaxPx = 5f, MinA = 0.55f, MaxA = 0.85f, Twinkle = true, Core = true },
                new Kind { C = new Color(1f, 0.945f, 0.773f), Want = 8, MinPx = 6f, MaxPx = 10f, MinA = 0.15f, MaxA = 0.28f },
            };
            foreach (Kind k in kinds)
                for (int i = 0; i < k.Want + 6; i++)
                {
                    SpriteRenderer sr = ProceduralSprites.Child(root, "SC2_Air", k.Core ? CoreDot() : dot);   // golden motes: bright core + soft halo
                    sr.sharedMaterial = add; sr.sortingOrder = order; sr.enabled = false;
                    sr.color = new Color(k.C.r, k.C.g, k.C.b, 0f);
                    all.Add(sr);
                    k.Pool.Add(new Dot { Sr = sr });
                }
        }

        public void Tick(float t, float dt, Vector2 cam, float halfW, float halfH, float lod)
        {
            float wide = halfH / 100f;                                     // keep roughly the same count per screen when zoomed out
            foreach (Kind k in kinds)
            {
                int live = 0;
                foreach (Dot d in k.Pool)
                {
                    if (!d.Live) continue;
                    d.Age += dt;
                    float u = d.Age / d.Life;
                    if (u >= 1f || Mathf.Abs(d.Pos.x - cam.x) > halfW + 30f || Mathf.Abs(d.Pos.y - cam.y) > halfH + 30f) { d.Live = false; d.Sr.enabled = false; continue; }
                    live++;
                    float n = Mathf.Sin(t * 0.37f + d.Seed) + Mathf.Sin(t * 0.21f + d.Seed * 1.7f);   // slow noise drift
                    d.Pos += (d.Vel + new Vector2(n * 0.6f, Mathf.Cos(t * 0.29f + d.Seed) * 0.5f)) * dt;
                    d.Sr.transform.position = new Vector3(d.Pos.x, d.Pos.y, 0f);
                    float a = d.Peak * Mathf.Sin(u * Mathf.PI);
                    if (k.Twinkle) { float tw = Mathf.Repeat(t / d.Tw + d.TwPhase, 1f); a *= 0.75f + 0.25f * Mathf.Sin(tw * 6.283f) + (tw < 0.06f ? 0.13f : 0f); }
                    Color c = d.Sr.color; c.a = Mathf.Min(1f, a); d.Sr.color = c;
                }
                int want = Mathf.RoundToInt(k.Want * lod * Mathf.Clamp(wide, 0.6f, 2f));
                if (live >= want) continue;
                acc += 8f * dt / kinds.Length;
                while (acc >= 1f && live < want) { acc -= 1f; if (Spawn(k, cam, halfW, halfH)) live++; }
            }
        }

        static Sprite core;

        /// <summary>64 x 64 dot with a bright small core and a soft halo (golden motes).</summary>
        static Sprite CoreDot()
        {
            if (core != null) return core;
            const int n = 64;
            var tex = new Texture2D(n, n, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear, hideFlags = HideFlags.DontSave };
            var px = new Color32[n * n];
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    float dx = (x + 0.5f) / n * 2f - 1f, dy = (y + 0.5f) / n * 2f - 1f, r2 = dx * dx + dy * dy;
                    px[y * n + x] = new Color32(255, 255, 255, (byte)(255f * Mathf.Clamp01(Mathf.Exp(-r2 * 14f) + 0.35f * Mathf.Exp(-r2 * 3f) - 0.02f)));
                }
            tex.SetPixels32(px); tex.Apply(false, true);
            core = Sprite.Create(tex, new Rect(0, 0, n, n), new Vector2(0.5f, 0.5f), 1f, 0, SpriteMeshType.FullRect);
            return core;
        }

        bool Spawn(Kind k, Vector2 cam, float halfW, float halfH)
        {
            for (int tries = 0; tries < 3; tries++)
            {
                Vector2 p = cam + new Vector2(Random.Range(-halfW, halfW), Random.Range(-halfH, halfH));
                float sun = light != null ? light.At(p) : 1f;
                if (Random.value > Mathf.Clamp(0.5f + (sun - 1f) * 5f, 0.35f, 1f)) continue;   // shade rejects ~half, sun keeps all: ~1.5-2x denser in sun
                foreach (Dot d in k.Pool)
                {
                    if (d.Live) continue;
                    d.Live = true; d.Age = 0f; d.Life = Random.Range(6f, 12f); d.Pos = p; d.Seed = Random.value * 50f;
                    d.Vel = new Vector2(Random.Range(0.4f, 1.6f), Random.Range(-0.6f, 0.6f)) * 0.1f * T * 0.6f;
                    d.Peak = Random.Range(k.MinA, k.MaxA); d.Tw = Random.Range(1.8f, 4.5f); d.TwPhase = Random.value;
                    float size = Random.Range(k.MinPx, k.MaxPx) * PxToUnits * 2.2f;   // soft dot: visible core ~45 % of the quad
                    float s = size / d.Sr.sprite.bounds.size.x;
                    d.Sr.transform.localScale = new Vector3(s, s, 1f);
                    d.Sr.transform.position = new Vector3(p.x, p.y, 0f);
                    d.Sr.enabled = true;
                    return true;
                }
                return false;
            }
            return false;
        }
    }
}
