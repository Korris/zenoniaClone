using UnityEngine;

namespace ZenoniaProto
{
    /// <summary>
    /// Heat haze (desert D1.3): up to two HeatAnchor regions in view displace the MAP picture inside the map shader (AtmosphereMapSprite, ground only), so characters,
    /// monsters, FX, HUD and telegraphs are never warped. Per frame this picks the two nearest anchors in view and writes their rect, mask texture and parameters to
    /// shader globals. Intensity follows the hour curve (strongest 12-14 h, off at night), x0.85 in a gust, High quality only. Dev: `--atm-heat-px X` forces the
    /// max X displacement (0 = off) for A/B / strong-test captures.
    /// </summary>
    public sealed class MapHeatHaze : MonoBehaviour
    {
        static readonly int N = Shader.PropertyToID("_HazeN");
        static readonly int[] Reg = { Shader.PropertyToID("_Haze0"), Shader.PropertyToID("_Haze1") }, Par = { Shader.PropertyToID("_HazeP0"), Shader.PropertyToID("_HazeP1") },
            Mx = { Shader.PropertyToID("_HazeM0"), Shader.PropertyToID("_HazeM1") }, Tex = { Shader.PropertyToID("_HazeTex0"), Shader.PropertyToID("_HazeTex1") };
        MapAtmosphereConfig cfg; Texture2D[] tex; SpriteRenderer[] quads; Material quadMat; Camera cam; static float forcePx = -1f; static bool forceParsed;
        const float UnitsPerPx = 0.3f; // 216 view units / 720 px

        public static void Create(Transform parent, MapAtmosphereConfig c)
        {
            if (c.heatAnchors == null || c.heatAnchors.Length == 0) return;
            var go = new GameObject("HeatHaze"); go.transform.SetParent(parent, false);
            var h = go.AddComponent<MapHeatHaze>(); h.cfg = c; h.tex = new Texture2D[c.heatAnchors.Length];
            h.BuildQuads(parent.parent);
            for (int i = 0; i < h.tex.Length; i++)
            {
                Texture2D t = SpriteSheet.TryLoad(c.texRoot + c.heatAnchors[i].tex);
                if (t != null) t.wrapMode = TextureWrapMode.Clamp; else Debug.LogWarning("[ZenoniaProto] Heat haze texture missing: " + c.texRoot + c.heatAnchors[i].tex);
                h.tex[i] = t;
            }
        }

        void OnDestroy() { Shader.SetGlobalFloat(N, 0f); if (quadMat != null) Destroy(quadMat); }

        /// <summary>One local quad per anchor: the same pixels of the ground chunk the anchor lies in (same sprite rect, same grade material + the heat variant), drawn just over the
        /// ground and enabled only while the anchor is active. The map itself never runs the heat variant, so night / Medium / Low / no anchor in view cost nothing.</summary>
        void BuildQuads(Transform mapRoot)
        {
            quads = new SpriteRenderer[cfg.heatAnchors.Length];
            if (MapAtmosphere.GroundMaterial == null) return;
            quadMat = new Material(MapAtmosphere.GroundMaterial) { name = "AtmosphereHeatQuad" }; quadMat.EnableKeyword("GD_HEAT_HAZE");
            IGameMap map = MapRegistry.Current; int cols = Mathf.Max(1, map.GroundChunkCols), rows = Mathf.Max(1, map.GroundChunkRows);
            float cw = GameConfig.MapW / cols, ch = GameConfig.MapH / rows;
            for (int i = 0; i < cfg.heatAnchors.Length; i++)
            {
                MapAtmosphereConfig.HeatAnchor a = cfg.heatAnchors[i]; Vector2 p = new Vector2(a.x, GameConfig.MapH - a.y);
                float hw = a.wPx * UnitsPerPx * 0.5f, hh = a.hPx * UnitsPerPx * 0.5f;
                int c = Mathf.Clamp(Mathf.FloorToInt(p.x / cw), 0, cols - 1), r = Mathf.Clamp(rows - 1 - Mathf.FloorToInt(p.y / ch), 0, rows - 1); // chunk row 0 = top
                float ox = c * cw, oy = GameConfig.MapH - (r + 1) * ch;
                if (p.x - hw < ox + 2f || p.x + hw > ox + cw - 2f || p.y - hh < oy + 2f || p.y + hh > oy + ch - 2f) continue;    // crosses a chunk seam: no local quad
                Transform g = mapRoot != null ? mapRoot.Find(cols * rows > 1 ? "Ground_r" + r + "c" + c : "Ground") : null;
                SpriteRenderer gs = g != null ? g.GetComponent<SpriteRenderer>() : null;
                if (gs == null || gs.sprite == null) continue;
                Texture2D t = gs.sprite.texture; float ppu = t.width / cw;
                var rect = new Rect((p.x - hw - ox) * ppu, (p.y - hh - oy) * ppu, hw * 2f * ppu, hh * 2f * ppu);
                var sp = Sprite.Create(t, rect, new Vector2(0.5f, 0.5f), ppu, 0, SpriteMeshType.FullRect);
                SpriteRenderer q = ProceduralSprites.Child(transform, "Quad" + i, sp);
                q.sharedMaterial = quadMat; q.sortingOrder = GameConfig.GroundOrder + 1; q.transform.position = new Vector3(p.x, p.y, 0f); q.enabled = false;
                quads[i] = q;
            }
        }

        static float ForcePx()
        {
            if (!forceParsed)
            {
                forceParsed = true;
                string[] a = System.Environment.GetCommandLineArgs(); int i = System.Array.IndexOf(a, "--atm-heat-px"); float v;
                if (!ReleaseBuild.IsRelease && i >= 0 && i + 1 < a.Length && float.TryParse(a[i + 1], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out v)) forcePx = v;
            }
            return forcePx;
        }

        void LateUpdate()
        {
            var mark = MapAtmosphereStats.Start();
            Tick();
            MapAtmosphereStats.Stop(mark);
        }

        void Tick()
        {
            float force = ForcePx();
            if (cam == null) cam = Camera.main;
            float inten = HeatNow();
            if (force >= 0f) inten = force > 0f ? 1f : 0f;
            if (cam == null || !cam.orthographic || inten <= 0.001f || AtmosphereQuality.Current != AtmosphereQuality.Level.High) { Shader.SetGlobalFloat(N, 0f); slotA[0] = slotA[1] = slotPend[0] = slotPend[1] = -1; slotFade[0] = slotFade[1] = 0f; for (int i = 0; i < quads.Length; i++) if (quads[i] != null) quads[i].enabled = false; return; }
            inten *= 1f - 0.15f * MapWindGust.Gust; // a gust scatters the hot column a little
            Vector2 c = cam.transform.position; float hh = cam.orthographicSize, hw = hh * cam.aspect;
            // two slots with fade + distance hysteresis: an anchor never pops in / out as the hero moves (spec: fade 0.6-0.8 s, hysteresis 15-20 %)
            float dt = Time.deltaTime, rate = 1f / Mathf.Max(0.1f, cfg.heatFadeSec);
            for (int s = 0; s < 2; s++)
            {
                if (slotA[s] >= 0 && !InView(slotA[s], c, hw, hh)) slotWant[s] = -1;
                else if (slotA[s] >= 0) slotWant[s] = slotA[s];
            }
            for (int i = 0; i < cfg.heatAnchors.Length; i++)
            {
                if (tex[i] == null || quads[i] == null || i == slotA[0] || i == slotA[1] || i == slotPend[0] || i == slotPend[1] || !InView(i, c, hw, hh)) continue;
                float d = Dist(i, c);
                for (int s = 0; s < 2; s++)
                {
                    if (slotPend[s] >= 0) continue;
                    if (slotA[s] < 0) { slotA[s] = i; slotFade[s] = 0f; break; }
                    if (d < Dist(slotA[s], c) * (1f - cfg.heatHysteresis)) { slotPend[s] = i; break; }
                }
            }
            for (int s = 0; s < 2; s++)
            {
                bool keep = slotA[s] >= 0 && InView(slotA[s], c, hw, hh) && slotPend[s] < 0;
                slotFade[s] = Mathf.MoveTowards(slotFade[s], keep ? 1f : 0f, rate * dt);
                if (slotFade[s] <= 0f && slotA[s] >= 0 && !keep) { slotA[s] = slotPend[s]; slotPend[s] = -1; }
            }
            Shader.SetGlobalVector(Clamp, new Vector4(force > 0f ? force : cfg.heatClampX, force > 0f ? force * 0.3f : cfg.heatClampY, 0f, 0f));
            bool any = slotFade[0] > 0.001f || slotFade[1] > 0.001f;
            Shader.SetGlobalFloat(N, any ? 2f : 0f);
            for (int i = 0; i < quads.Length; i++) if (quads[i] != null) quads[i].enabled = any && (i == slotA[0] && slotFade[0] > 0.001f || i == slotA[1] && slotFade[1] > 0.001f);
            if (!any) return;
            for (int s = 0; s < 2; s++) { if (slotA[s] >= 0) Set(s, slotA[s], inten * slotFade[s], force); else Shader.SetGlobalVector(Par[s], Vector4.zero); }
        }

        readonly int[] slotA = { -1, -1 }, slotPend = { -1, -1 }, slotWant = { -1, -1 }; readonly float[] slotFade = new float[2];
        static readonly int Clamp = Shader.PropertyToID("_HazeClamp");
        bool InView(int i, Vector2 c, float hw, float hh)
        {
            MapAtmosphereConfig.HeatAnchor a = cfg.heatAnchors[i]; Vector2 p = new Vector2(a.x, GameConfig.MapH - a.y);
            return Mathf.Abs(p.x - c.x) <= hw + a.wPx * UnitsPerPx * 0.5f && Mathf.Abs(p.y - c.y) <= hh + a.hPx * UnitsPerPx * 0.5f;
        }
        float Dist(int i, Vector2 c) { MapAtmosphereConfig.HeatAnchor a = cfg.heatAnchors[i]; return (new Vector2(a.x, GameConfig.MapH - a.y) - c).magnitude; }

        void Set(int slot, int idx, float inten, float force)
        {
            MapAtmosphereConfig.HeatAnchor a = cfg.heatAnchors[idx];
            Shader.SetGlobalVector(Reg[slot], new Vector4(a.x, GameConfig.MapH - a.y, a.wPx * UnitsPerPx * 0.5f, a.hPx * UnitsPerPx * 0.5f));
            Shader.SetGlobalVector(Par[slot], new Vector4(a.gain, a.gamma, a.weight * inten, 0f));
            Shader.SetGlobalVector(Mx[slot], new Vector4(force > 0f ? force : a.maxX, force > 0f ? force * 0.3f : a.maxY, 0f, 0f));
            Shader.SetGlobalTexture(Tex[slot], tex[idx]);
        }

        float HeatNow()
        {
            float[] k = cfg.heatHours; float h = (float)DayNightTime.Hour;
            if (k == null || k.Length < 4) return 1f;
            for (int i = 0; i + 3 < k.Length; i += 2)
                if (h >= k[i] && h <= k[i + 2]) return Mathf.Lerp(k[i + 1], k[i + 3], (h - k[i]) / Mathf.Max(1e-3f, k[i + 2] - k[i]));
            return 0f;
        }
    }
}
