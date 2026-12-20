using System.Collections.Generic;
using UnityEngine;

namespace ZenoniaProto
{
    /// <summary>
    /// Sweet Citadel 2 atmosphere (16/12/2026, World Integration group B: this map only; docs/world-art-direction-rules.md 10 P1.6, approved sample
    /// sweet-citadel-style-sample-v1.png; V6.5 16/12: SweetCitadel2LightMap, SweetCitadel2Rays, SweetCitadel2Motes, SweetCitadel2Vignette), plus
    /// 0.1-0.3 tile/s), warm light pools around the candy lamps (2-3 tiles, flicker +-6 %) and a blue glow + rising sparkles on the east portal pad.
    /// Textures are made in code (soft dot, soft band), one additive material instance per kind (never a shared asset, no global colour).
    /// Everything draws on the ground layer (GroundOrder + 10: above the painting and the shadow composite, under every unit, ring and telegraph),
    /// so nothing covers the hero or an enemy telegraph. Pooled, camera-culled, crowd LOD from SweetCitadelAmbience. Client picture only.
    /// </summary>
    public sealed class SweetCitadel2Atmosphere
    {
        const float T = SweetCitadelAmbience.T;
        const int Order = GameConfig.GroundOrder + 10;
        static readonly Color Sun = new Color(1f, 0.902f, 0.702f), Mote = new Color(1f, 0.949f, 0.788f), Lamp = new Color(1f, 0.82f, 0.54f), Portal = new Color(0.66f, 0.85f, 1f);
        static readonly Vector2 PortalTile = new Vector2(93.6f, 36f);   // east checker pad (map rows 34-37, x 92-95)

        sealed class Glow { public SpriteRenderer Sr; public Vector2 Pos; public float Peak, Phase; }
        sealed class Dot { public SpriteRenderer Sr; public bool Live; public Vector2 Pos, Vel; public float Age, Life, Peak; }

        readonly List<SpriteRenderer> rays = new List<SpriteRenderer>(), accents = new List<SpriteRenderer>();
        /// <summary>V6.4 (ChatGPT review 16/12): accent shafts 15 % at chosen spots (palace entrance, reward garden, beside big cotton trees), tiles.</summary>
        static readonly Vector2[] AccentTiles = { new Vector2(48f, 21f), new Vector2(84f, 15f), new Vector2(76f, 48f), new Vector2(70f, 42f), new Vector2(21f, 4f), new Vector2(57f, 88f) };
        /// <summary>Monster fields (tiles x, y, w, h from the build log): no shafts over them (skill readability).</summary>
        static readonly Rect[] KnightFields = { new Rect(63, 61, 19, 19), new Rect(52, 65, 6, 11), new Rect(43, 62, 5, 13) };
        SweetCitadel2LightMap light;
        SweetCitadel2Rays rays2;
        public SweetCitadel2UnitLight unitLight;
        SweetCitadel2Motes air;
        SpriteRenderer vignette;
        static readonly Rect[] Fields = { new Rect(18, 66, 16, 16), new Rect(2, 77, 12, 10), new Rect(63, 61, 19, 19), new Rect(52, 65, 6, 11), new Rect(43, 62, 5, 13), new Rect(6, 25, 16, 17), new Rect(8, 9, 11, 11) };
        readonly List<Glow> glows = new List<Glow>();
        readonly List<Dot> motes = new List<Dot>(), sparks = new List<Dot>();
        readonly Sprite dot;
        float moteAcc, sparkAcc;

        public SweetCitadel2Atmosphere(Transform owner, IGameMap map, List<Renderer> all)
        {
            Shader sh = Resources.Load<Shader>("Shaders/SpriteAdditive");
            if (sh == null || !sh.isSupported) return;
            var root = new GameObject("SC2_Atmosphere").transform;
            root.SetParent(owner, false);
            Material add = new Material(sh) { name = "SC2_AtmoAdd", hideFlags = HideFlags.DontSave };
            add.SetFloat("_Intensity", 1f);
            dot = SoftDot();
            Sprite band = SoftBand();
            // additive on the bright pastel ground barely shows at these alphas (16/12 in-game check): shafts / pools get their own brighter instances
            Material shaftMat = new Material(add) { name = "SC2_ShaftAdd", hideFlags = HideFlags.DontSave }, poolMat = new Material(add) { name = "SC2_PoolAdd", hideFlags = HideFlags.DontSave };
            shaftMat.SetFloat("_Intensity", 1.8f);
            poolMat.SetFloat("_Intensity", 2.4f);
            // V6.5 (16/12, sc2-v64-lighting-vs-ref-chatgpt.txt): world light map + two-layer world shafts + three kinds of air particles + vignette
            shaftMat.SetFloat("_Intensity", 1.0f);   // V6.6: no white cores
            light = new SweetCitadel2LightMap(root, map, WorldLightPreset.SweetCitadel2);
            rays2 = new SweetCitadel2Rays(root, shaftMat, all, WorldLightPreset.SweetCitadel2, Order, add, FeelConfig.FxOrder - 95);
            unitLight = new SweetCitadel2UnitLight(light, WorldLightPreset.SweetCitadel2);
            air = new SweetCitadel2Motes(root, add, dot, all, light, Order);
            vignette = SweetCitadel2Vignette.Create(root, all);
            foreach (MapProp p in map.Props)                              // warm light pools at the candy lamps
            {
                PropDef d;
                if (p.Type.IndexOf("CandyLamp", System.StringComparison.Ordinal) < 0 || !VillagePropDefs.TryGet(p.Type, out d)) continue;
                Vector2 foot = new Vector2((p.Tx + d.FootW * 0.5f) * T, GameConfig.MapH - (p.Ty + 1) * T);
                AddGlow(root, poolMat, all, foot + new Vector2(0f, 0.6f * T), (p.Type.Contains("Tall") ? 2.8f : 2.2f) * T, Lamp, 0.24f);   // V6.5: clear pool 22-25 %
                SpriteRenderer halo = Make(root, "SC2_LampHalo", dot, poolMat, Lamp, all);   // small halo at the bulb, drawn with the lamp (over it)
                halo.sortingOrder = GameConfig.OrderBase(foot.y) + GameConfig.OrderStride - 1;
                float hk = 1.5f * T / dot.bounds.size.x;
                halo.transform.localScale = new Vector3(hk, hk, 1f);
                Vector2 bulb = foot + new Vector2(0f, d.H * (p.Type.Contains("Tall") ? 0.74f : 0.70f) * T);
                halo.transform.position = new Vector3(bulb.x, bulb.y, 0f);
                glows.Add(new Glow { Sr = halo, Pos = bulb, Peak = 0.35f, Phase = foot.x * 0.21f });
            }
            AddGlow(root, poolMat, all, SweetCitadelAmbience.World(PortalTile.x, PortalTile.y), 3f * T, Portal, 0.16f);
            for (int i = 0; i < 8; i++) sparks.Add(new Dot { Sr = Make(root, "SC2_PortalSpark", dot, add, Portal, all) });
            if (System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "--atmo-debug") >= 0) { add.SetFloat("_Intensity", 6f); shaftMat.SetFloat("_Intensity", 6f); poolMat.SetFloat("_Intensity", 6f); }   // test builds: make every shaft / pool obvious
            Debug.Log("[ZenoniaProto] SC2 atmosphere V6.5: shafts " + rays2.Count + ", pools / halos " + glows.Count + ", order " + Order);
        }

        Sprite pool;

        void AddGlow(Transform root, Material add, List<Renderer> all, Vector2 pos, float radius, Color c, float peak)
        {
            if (pool == null) pool = SoftPool();
            SpriteRenderer sr = Make(root, "SC2_Glow", pool, add, c, all);   // user 16/12: an even round light pool, not a faint gaussian
            float k = radius * 2f / pool.bounds.size.x;
            sr.transform.localScale = new Vector3(k, k * 0.62f, 1f);   // a pool on the ground, squashed by the 3/4 view
            sr.transform.position = new Vector3(pos.x, pos.y, 0f);
            glows.Add(new Glow { Sr = sr, Pos = pos, Peak = peak, Phase = (pos.x * 0.37f + pos.y * 0.11f) % 6.28f });
        }

        static SpriteRenderer Make(Transform root, string name, Sprite s, Material m, Color c, List<Renderer> all)
        {
            SpriteRenderer sr = ProceduralSprites.Child(root, name, s);
            sr.sharedMaterial = m;            // our own runtime instance, not an asset
            sr.color = new Color(c.r, c.g, c.b, 0f);
            sr.sortingOrder = Order;
            sr.enabled = false;
            all.Add(sr);
            return sr;
        }

        public void Tick(float t, float dt, Vector2 cam, float halfW, float halfH, float lod)
        {
            if (dot == null) return;
            rays2.Tick(t, cam, halfW, halfH);
            unitLight.Tick(dt, cam, halfW, halfH);
            air.Tick(t, dt, cam, halfW, halfH, lod);
            SweetCitadel2Vignette.Fit(vignette, cam, halfW, halfH);
            foreach (Glow g in glows)
            {
                bool vis = Mathf.Abs(g.Pos.x - cam.x) < halfW + 4f * T && Mathf.Abs(g.Pos.y - cam.y) < halfH + 4f * T;
                if (g.Sr.enabled != vis) g.Sr.enabled = vis;
                if (!vis) continue;
                float f = 1f + 0.06f * Mathf.Sin(t * 2.1f + g.Phase) + 0.02f * Mathf.Sin(t * 7.3f + g.Phase * 2f);   // +-6-8 % flicker
                Color c = g.Sr.color; c.a = g.Peak * f; g.Sr.color = c;
            }
            // portal sparkles: only when the pad is in view
            Vector2 pad = SweetCitadelAmbience.World(PortalTile.x, PortalTile.y);
            TickDots(sparks, dt, cam, halfW, halfH);
            if (Mathf.Abs(pad.x - cam.x) > halfW + 3f * T || Mathf.Abs(pad.y - cam.y) > halfH + 3f * T) return;
            sparkAcc += 2.5f * lod * dt;
            while (sparkAcc >= 1f) { sparkAcc -= 1f; Spawn(sparks, pad + new Vector2(Random.Range(-1.6f, 1.6f) * T, Random.Range(-1.2f, 1.0f) * T), new Vector2(Random.Range(-1f, 1f), Random.Range(5f, 9f)), Random.Range(1.6f, 2.6f), Random.Range(0.35f, 0.55f), Random.Range(1.4f, 2.4f)); }
        }

        static int TickDots(List<Dot> pool, float dt, Vector2 cam, float halfW, float halfH)
        {
            int live = 0;
            foreach (Dot m in pool)
            {
                if (!m.Live) continue;
                m.Age += dt;
                float u = m.Age / m.Life;
                if (u >= 1f || Mathf.Abs(m.Pos.x - cam.x) > halfW + 40f || Mathf.Abs(m.Pos.y - cam.y) > halfH + 40f) { m.Live = false; m.Sr.enabled = false; continue; }
                live++;
                m.Pos += m.Vel * dt;
                m.Sr.transform.position = new Vector3(m.Pos.x, m.Pos.y, 0f);
                Color c = m.Sr.color; c.a = m.Peak * Mathf.Sin(u * Mathf.PI); m.Sr.color = c;
            }
            return live;
        }

        bool Spawn(List<Dot> pool, Vector2 pos, Vector2 vel, float life, float peak, float size)
        {
            foreach (Dot m in pool)
            {
                if (m.Live) continue;
                m.Live = true; m.Age = 0f; m.Life = life; m.Peak = peak; m.Pos = pos; m.Vel = vel;
                float k = size / dot.bounds.size.x;
                m.Sr.transform.localScale = new Vector3(k, k, 1f);
                m.Sr.transform.position = new Vector3(pos.x, pos.y, 0f);
                m.Sr.enabled = true;
                return true;
            }
            return false;
        }

        /// <summary>64 x 64 soft round dot (gaussian alpha, white).</summary>
        static Sprite SoftDot()
        {
            const int n = 64;
            var tex = new Texture2D(n, n, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear, hideFlags = HideFlags.DontSave };
            var px = new Color32[n * n];
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    float dx = (x + 0.5f) / n * 2f - 1f, dy = (y + 0.5f) / n * 2f - 1f, r2 = dx * dx + dy * dy;
                    px[y * n + x] = new Color32(255, 255, 255, (byte)(255f * Mathf.Clamp01(Mathf.Exp(-r2 * 3.2f) - 0.04f)));
                }
            tex.SetPixels32(px); tex.Apply(false, true);
            return Sprite.Create(tex, new Rect(0, 0, n, n), new Vector2(0.5f, 0.5f), 1f, 0, SpriteMeshType.FullRect);
        }

        /// <summary>64 x 64 even light pool: flat inside 55 % of the radius, smooth soft edge to 0 at the rim.</summary>
        static Sprite SoftPool()
        {
            const int n = 64;
            var tex = new Texture2D(n, n, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear, hideFlags = HideFlags.DontSave };
            var px = new Color32[n * n];
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    float dx = (x + 0.5f) / n * 2f - 1f, dy = (y + 0.5f) / n * 2f - 1f, r = Mathf.Sqrt(dx * dx + dy * dy);
                    float a = 1f - Mathf.SmoothStep(0.55f, 1f, r);
                    px[y * n + x] = new Color32(255, 255, 255, (byte)(255f * Mathf.Clamp01(a)));
                }
            tex.SetPixels32(px); tex.Apply(false, true);
            return Sprite.Create(tex, new Rect(0, 0, n, n), new Vector2(0.5f, 0.5f), 1f, 0, SpriteMeshType.FullRect);
        }

        /// <summary>32 x 256 soft vertical band: gaussian across, fading in and out along its length.</summary>
        static Sprite SoftBand()
        {
            const int w = 32, h = 256;
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear, hideFlags = HideFlags.DontSave };
            var px = new Color32[w * h];
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    float dx = (x + 0.5f) / w * 2f - 1f, v = (y + 0.5f) / h;
                    float a = Mathf.Exp(-dx * dx * 2.5f) * Mathf.Sin(v * Mathf.PI) * (0.6f + 0.4f * v);   // brighter toward the top (the sun side)
                    px[y * w + x] = new Color32(255, 255, 255, (byte)(255f * Mathf.Clamp01(a)));
                }
            tex.SetPixels32(px); tex.Apply(false, true);
            return Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 1f, 0, SpriteMeshType.FullRect);
        }
    }
}
