using System.Collections.Generic;
using UnityEngine;

namespace ZenoniaProto
{
    /// <summary>
    /// Sweet Citadel 2 sun rays V6.5 (16/12/2026, docs/reference/art-direction/world-style-reference/sc2-v64-lighting-vs-ref-chatgpt.txt 2.x), WORLD-anchored
    /// (user: rays must never follow the camera / zoom). Two layers at fixed world spots, 25 deg from vertical (top to the upper left):
    ///  - broad shafts 4 tiles wide, peak alpha ~14 % (castle front 12 %, reward garden 13.5 %, fields 15.5 %), warm cream #FFF0C7, irregular 3-6 tile spacing;
    ///  - accent shafts 1.3 tiles wide, ~21 %, #FFF6DB, about 2 per screen, never inside a monster field.
    /// Horizontal alpha profile of the reference (asymmetric, peak at 48 %) with low-frequency noise along the length; each shaft only breathes +-2 %
    /// over ~12 s and sways 0.1-0.25 tile in place. Ground layer (GroundOrder + 10): under every unit / telegraph. Culled to the view.
    /// </summary>
    public sealed class SweetCitadel2Rays
    {
        const float T = SweetCitadelAmbience.T;
        readonly float Tilt;
        static readonly Color Broad = new Color(1f, 0.941f, 0.78f), Accent = new Color(1f, 0.965f, 0.86f);
        sealed class Shaft { public SpriteRenderer Sr, Air; public Vector3 Home, Scale; public float Peak, Phase, Sway; }
        readonly Material airMat; readonly int airOrder;
        readonly List<Shaft> shafts = new List<Shaft>();

        public SweetCitadel2Rays(Transform root, Material add, List<Renderer> all, WorldLightPreset pr, int order, Material airMat, int airOrder)
        {
            Rect[] fields = pr.Fields; Vector2[] accentTiles = pr.Accents; Tilt = pr.Tilt;
            this.airMat = airMat; this.airOrder = airOrder;
            // V6.6 (ChatGPT 16/12: white cores at the castle / garden): core -30 %, softer edges (+35 %)
            Sprite broad = Band(new[] { 0f, 0.10f, 0.30f, 0.60f, 0.70f, 0.62f, 0.40f, 0.12f, 0f }, 11), sharp = Band(new[] { 0f, 0.08f, 0.32f, 0.62f, 0.70f, 0.60f, 0.32f, 0.08f, 0f }, 29);
            // broad: rows every ~13 tiles, shafts every 3-6 tiles (hashed), across the whole map
            for (int row = 0; row < pr.ShaftRows; row++)
                for (float tx = 2f + (row % 2) * 2.5f; tx < pr.MapW; )
                {
                    float ty = 6f + row * 12.5f + Hash(row, (int)tx) * 3f;
                    var tile = new Vector2(tx, ty);
                    float peak = InAny(pr.SoftRects, tile) ? pr.SoftPeak : InAny(fields, tile) ? pr.FieldPeak : pr.BroadPeak;   // preset (Sweet 2 V6.6: 11 / 13 / 12 %)
                    if (pr.SkipShaft == null || !pr.SkipShaft(tile)) Add(root, add, all, broad, Broad, tile, pr.BroadWidth, 16f, peak, order);
                    tx += 3f + Hash((int)tx, row) * 3f;
                }
            // accents: the chosen spots + a sparse grid (~2 per screen), never inside a field
            var spots = new List<Vector2>(accentTiles);
            for (int ty = 9; ty < pr.MapH; ty += 11)
                for (int tx = 7 + (ty / 11 % 2) * 6; tx < pr.MapW - 2; tx += 13)
                {
                    var t = new Vector2(tx + Hash(tx, ty) * 4f - 2f, ty + Hash(ty, tx) * 4f - 2f);
                    if (!InAny(fields, t, 2f) && (pr.SkipShaft == null || !pr.SkipShaft(t))) spots.Add(t);
                }
            foreach (Vector2 s in spots) Add(root, add, all, sharp, Accent, s, pr.AccentWidth, 11f, InAny(pr.SoftRects, s) ? pr.SoftAccentPeak : pr.AccentPeak, order);   // preset (Sweet 2: 1.75 tiles, 15 / 17 %)
        }

        void Add(Transform root, Material add, List<Renderer> all, Sprite band, Color c, Vector2 tile, float widthTiles, float lengthTiles, float peak, int order)
        {
            SpriteRenderer sr = ProceduralSprites.Child(root, "SC2_Shaft", band);
            sr.sharedMaterial = add;
            sr.color = new Color(c.r, c.g, c.b, 0f);
            sr.sortingOrder = order;
            sr.enabled = false;
            all.Add(sr);
            Vector2 s0 = band.bounds.size;
            sr.transform.localScale = new Vector3(widthTiles * T / s0.x, lengthTiles * T / s0.y, 1f);
            sr.transform.rotation = Quaternion.Euler(0f, 0f, Tilt);   // preset tilt (Sweet 25 deg, Sunshore 60 deg)
            Vector2 w = SweetCitadelAmbience.World(tile.x, tile.y);       // the shaft's brightest middle sits on the spot
            sr.transform.position = new Vector3(w.x, w.y, 0f);
            // user 16/12 ("the light is behind the hero"): a second, weaker copy in the AIR, over every unit / prop but under combat FX, HP bars
            // and the HUD, so a character standing in a shaft gets a warm sheen (about +8 %); the ground copy keeps the shaft visible on the floor
            SpriteRenderer air = ProceduralSprites.Child(root, "SC2_ShaftAir", band);
            air.sharedMaterial = airMat; air.color = sr.color; air.sortingOrder = airOrder; air.enabled = false; all.Add(air);
            air.transform.localScale = Vector3.Scale(sr.transform.localScale, new Vector3(1.4f, 1f, 1f));   // V6.6: air 1.4x wider, very faint air.transform.rotation = sr.transform.rotation; air.transform.position = sr.transform.position;
            shafts.Add(new Shaft { Sr = sr, Air = air, Scale = sr.transform.localScale, Home = sr.transform.position, Peak = peak, Phase = Hash((int)tile.x, (int)tile.y) * 6.28f, Sway = (0.1f + 0.15f * Hash((int)tile.y, (int)tile.x)) * T });
        }

        public int Count { get { return shafts.Count; } }

        public void Tick(float t, Vector2 cam, float halfW, float halfH)
        {
            foreach (Shaft s in shafts)
            {
                bool vis = Mathf.Abs(s.Home.x - cam.x) < halfW + 10f * T && Mathf.Abs(s.Home.y - cam.y) < halfH + 10f * T;
                if (s.Sr.enabled != vis) { s.Sr.enabled = vis; s.Air.enabled = vis; }
                if (!vis) continue;
                float u = t * (6.283f / 12f) + s.Phase;                                  // ~12 s breathing
                float a = s.Peak + 0.02f * Mathf.Sin(u);
                if (VisualPresetManager.AnimeLight)
                    a *= 1.15f * Mathf.Lerp(.24f, .62f, VisualPresetManager.Sunlight(s.Home, t));
                else if (VisualPresetManager.SoftWorld)
                    a *= Mathf.Lerp(.38f, .76f, VisualPresetManager.Sunlight(s.Home, t));
                Color c = s.Sr.color; c.a = a; s.Sr.color = c;                            // ground copy
                var scale = s.Scale;
                if (VisualPresetManager.AnimeLight) scale.x *= 1.25f;
                s.Sr.transform.localScale = scale;
                scale.x *= 1.4f;
                s.Air.transform.localScale = scale;
                c.a = 0.05f * a / Mathf.Max(0.01f, s.Peak);
                if (VisualPresetManager.AnimeLight) c.a *= 2.15f;
                s.Air.color = c;
                s.Air.transform.rotation = VisualPresetManager.AnimeLight ? s.Sr.transform.rotation : Quaternion.identity;
                // air copy 4-6 % (V6.6: stacked layers burned the castle / garden)
                Vector3 p = s.Home + new Vector3(s.Sway * Mathf.Sin(u * 0.7f + 1f), 0f, 0f);   // sway in place, no travel
                s.Sr.transform.position = p; s.Air.transform.position = p;
            }
        }

        static bool InAny(Rect[] rs, Vector2 p, float grow = 0f)
        {
            foreach (Rect r in rs) if (new Rect(r.x - grow, r.y - grow, r.width + 2f * grow, r.height + 2f * grow).Contains(p)) return true;
            return false;
        }

        static float Hash(int a, int b) { uint n = (uint)(a * 73856093 ^ b * 19349663); n = (n ^ (n >> 13)) * 1274126177u; return ((n ^ (n >> 16)) & 0xffff) / 65535f; }

        /// <summary>64 x 256 shaft texture: horizontal alpha profile at 0 / 10 / 20 / 35 / 48 / 60 / 75 / 90 / 100 % (reference table), sine fade along the
        /// length, low-frequency noise so the shaft is a little uneven.</summary>
        static Sprite Band(float[] prof, int seed)
        {
            const int w = 64, h = 256;
            float[] at = { 0f, 0.10f, 0.20f, 0.35f, 0.48f, 0.60f, 0.75f, 0.90f, 1f };
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear, hideFlags = HideFlags.DontSave };
            var px = new Color32[w * h];
            for (int y = 0; y < h; y++)
            {
                float v = (y + 0.5f) / h, along = Mathf.Sin(v * Mathf.PI) * (0.65f + 0.35f * v);
                along *= 0.8f + 0.2f * Mathf.Sin(v * 9f + seed) * Mathf.Sin(v * 4.3f + seed * 0.7f) + 0.06f * Mathf.Sin(v * 17f + seed * 1.3f);   // +-15-25 % along
                for (int x = 0; x < w; x++)
                {
                    float u = (x + 0.5f) / w + 0.04f * Mathf.Sin(v * 5f + seed);   // gentle bend
                    int i = 0; while (i < at.Length - 2 && u > at[i + 1]) i++;
                    float k = Mathf.Clamp01((u - at[i]) / (at[i + 1] - at[i]));
                    float a = Mathf.Lerp(prof[i], prof[i + 1], k * k * (3f - 2f * k)) * along;
                    px[y * w + x] = new Color32(255, 255, 255, (byte)(255f * Mathf.Clamp01(a)));
                }
            }
            tex.SetPixels32(px); tex.Apply(false, true);
            return Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 1f, 0, SpriteMeshType.FullRect);
        }
    }
}
