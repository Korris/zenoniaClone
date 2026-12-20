using System.Collections.Generic;
using UnityEngine;

namespace ZenoniaProto
{
    /// <summary>
    /// The Sweet Citadel 2 world-light system (light map, two-layer world shafts, air particles, unit light, vignette) as a reusable per-map rig, driven by a
    /// WorldLightPreset (16/12/2026, user: "áp dụng cho bãi biển thử"). Used on Sunshore Beach 1 / 2 (Sweet Citadel 2 keeps its own SweetCitadel2Atmosphere,
    /// same modules, same V6.6 preset). Adds water glints over the sea tiles. Built under the map root, so it disappears with the map; every unit colour is
    /// reset on destroy. 2D only, client picture only.
    /// </summary>
    public sealed class WorldLightRig : MonoBehaviour
    {
        const float T = SweetCitadelAmbience.T;
        WorldLightPreset preset;
        TileMapBase tiles;
        SweetCitadel2LightMap light;
        SweetCitadel2Rays rays;
        SweetCitadel2Motes air;
        SweetCitadel2UnitLight unitLight;
        SpriteRenderer vignette;
        readonly List<Renderer> all = new List<Renderer>();
        sealed class Glint { public SpriteRenderer Sr; public bool Live; public float Age, Life, Peak; }
        readonly List<Glint> glints = new List<Glint>();
        Sprite glintSprite;
        float glintAcc;

        public static bool Build(Transform mapRoot, IGameMap map, WorldLightPreset preset)
        {
            if (preset == null || map == null || View25D.Active || Map3D.Active || !NetMode.RendersFx) return false;
            Shader sh = Resources.Load<Shader>("Shaders/SpriteAdditive");
            if (sh == null || !sh.isSupported) return false;
            var go = new GameObject("WorldLightRig_" + map.Id);
            go.transform.SetParent(mapRoot, false);
            var r = go.AddComponent<WorldLightRig>();
            r.preset = preset; r.tiles = map as TileMapBase;
            Material add = new Material(sh) { name = "WLR_Add", hideFlags = HideFlags.DontSave };
            add.SetFloat("_Intensity", 1f);
            Material shaft = new Material(add) { name = "WLR_Shaft", hideFlags = HideFlags.DontSave };
            shaft.SetFloat("_Intensity", preset.ShaftIntensity);
            int order = GameConfig.GroundOrder + 10;
            r.light = new SweetCitadel2LightMap(go.transform, map, preset);
            r.rays = new SweetCitadel2Rays(go.transform, shaft, r.all, preset, order, add, FeelConfig.FxOrder - 95);
            Sprite dot = Dot(3.2f, 0f);
            r.air = new SweetCitadel2Motes(go.transform, add, dot, r.all, r.light, order);
            r.unitLight = new SweetCitadel2UnitLight(r.light, preset);
            r.vignette = SweetCitadel2Vignette.Create(go.transform, r.all);
            if (preset.WaterChar != '\0' && preset.WaterGlints > 0)
            {
                r.glintSprite = Dot(16f, 0.25f);
                for (int i = 0; i < preset.WaterGlints; i++)
                {
                    SpriteRenderer g = ProceduralSprites.Child(go.transform, "WLR_Glint", r.glintSprite);
                    g.sharedMaterial = add; g.sortingOrder = order; g.enabled = false; g.color = new Color(1f, 0.98f, 0.9f, 0f);
                    r.all.Add(g); r.glints.Add(new Glint { Sr = g });
                }
            }
            if (System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "--atmo-debug") >= 0) { add.SetFloat("_Intensity", 6f); shaft.SetFloat("_Intensity", 6f); }   // test: every shaft obvious
            Debug.Log("[ZenoniaProto] WorldLightRig " + preset.Name + " on " + map.Id + ": shafts " + r.rays.Count + ", water glints " + r.glints.Count);
            return true;
        }

        void OnDestroy() { if (unitLight != null) unitLight.ResetAll(); }

        void Update()
        {
            bool on = FeelConfig.FxOn;
            Camera cam = Camera.main;
            if (!on || cam == null) return;
            Zone z = Zone.Main;
            int heroes = z != null ? z.Heroes.All.Count : 1;
            float lod = heroes <= 8 ? 1f : heroes <= 20 ? 0.5f : 0.25f;
            Vector2 c = cam.transform.position;
            float halfH = cam.orthographic ? cam.orthographicSize : 80f, halfW = halfH * cam.aspect;
            float t = Time.time, dt = Time.deltaTime;
            rays.Tick(t, c, halfW, halfH);
            unitLight.Tick(dt, c, halfW, halfH);
            air.Tick(t, dt, c, halfW, halfH, lod);
            SweetCitadel2Vignette.Fit(vignette, c, halfW, halfH);
            TickGlints(dt, c, halfW, halfH, lod);
        }

        /// <summary>Short twinkles (0.5-1.4 s) at random sea tiles in view, the reference beach's sparkling water.</summary>
        void TickGlints(float dt, Vector2 cam, float halfW, float halfH, float lod)
        {
            if (glints.Count == 0 || tiles == null) return;
            int live = 0;
            foreach (Glint g in glints)
            {
                if (!g.Live) continue;
                g.Age += dt;
                float u = g.Age / g.Life;
                if (u >= 1f) { g.Live = false; g.Sr.enabled = false; continue; }
                live++;
                Color c = g.Sr.color; c.a = g.Peak * Mathf.Sin(u * Mathf.PI) * Mathf.Sin(u * Mathf.PI); g.Sr.color = c;
            }
            glintAcc += 24f * lod * dt;
            for (int tries = 0; glintAcc >= 1f && tries < 12; tries++)
            {
                Vector2 p = cam + new Vector2(Random.Range(-halfW, halfW), Random.Range(-halfH, halfH));
                int tx = Mathf.FloorToInt(p.x / T), ty = Mathf.FloorToInt((GameConfig.MapH - p.y) / T);
                if (tiles.CharAt(tx, ty) != preset.WaterChar) continue;
                glintAcc -= 1f;
                foreach (Glint g in glints)
                {
                    if (g.Live) continue;
                    g.Live = true; g.Age = 0f; g.Life = Random.Range(0.5f, 1.4f); g.Peak = Random.Range(0.45f, 0.85f);
                    float k = Random.Range(1.2f, 2.6f) / g.Sr.sprite.bounds.size.x;
                    g.Sr.transform.localScale = new Vector3(k * 1.6f, k, 1f);   // a little wider than tall, like a glint on ripples
                    g.Sr.transform.position = new Vector3(p.x, p.y, 0f);
                    g.Sr.enabled = true;
                    break;
                }
            }
            if (glintAcc > 4f) glintAcc = 4f;
        }

        /// <summary>64 x 64 soft dot; `cross` > 0 adds a faint 4-point star (glints).</summary>
        static Sprite Dot(float sharp, float cross)
        {
            const int n = 64;
            var tex = new Texture2D(n, n, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear, hideFlags = HideFlags.DontSave };
            var px = new Color32[n * n];
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    float dx = (x + 0.5f) / n * 2f - 1f, dy = (y + 0.5f) / n * 2f - 1f, r2 = dx * dx + dy * dy;
                    float a = Mathf.Exp(-r2 * sharp) + cross * (Mathf.Exp(-dx * dx * 400f - dy * dy * 4f) + Mathf.Exp(-dy * dy * 400f - dx * dx * 4f));
                    px[y * n + x] = new Color32(255, 255, 255, (byte)(255f * Mathf.Clamp01(a - 0.02f)));
                }
            tex.SetPixels32(px); tex.Apply(false, true);
            return Sprite.Create(tex, new Rect(0, 0, n, n), new Vector2(0.5f, 0.5f), 1f, 0, SpriteMeshType.FullRect);
        }
    }
}
