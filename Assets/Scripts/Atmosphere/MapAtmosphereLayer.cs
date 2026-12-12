using System.Collections.Generic;
using UnityEngine;

namespace ZenoniaProto
{
    /// <summary>
    /// One data-driven atmosphere layer (MapAtmosphereConfig.Layer): a small pool of SpriteRenderers that drift with the map wind. "view" / "map" layers wrap
    /// like a torus (round the camera view / over the whole map), so density stays even while the camera moves and nothing is ever spawned in view; a sprite
    /// that wraps gets new random looks. "screen" layers sit at fixed fractions of the view (light shafts). Alpha = base x twinkle x breath x day / night fade.
    /// </summary>
    public sealed class MapAtmosphereLayer : MonoBehaviour
    {
        sealed class P
        {
            public SpriteRenderer Sr; public Vector2 Pos; public float YExtra = 1f; public float Fall; public bool Boosted; public float Age, Life, Next, Sx = 1f, Sy = 1f, Size, Alpha, Speed, Phase, Spin, Rot, Tw, Aspect = 1f;
        }

        const float Margin = 0.12f; // view region is the view plus this fraction on every side
        static readonly HashSet<string> Missing = new HashSet<string>();

        MapAtmosphereConfig cfg; MapAtmosphereConfig.Layer L; Camera cam; Rect mapRect;
        readonly List<P> ps = new List<P>(); readonly List<Sprite> sprites = new List<Sprite>();
        Color dbgTint; bool hasDbgTint; bool dual, rim; Color bodyDay, bodyNight, ridgeDay, ridgeNight;
        Material layerMat;
        void OnDestroy() { if (layerMat != null) Destroy(layerMat); }
        readonly List<string> names = new List<string>();
        bool Pulsing { get { return L.pulseMax > 0f || L.gustTrigger; } }
        static int alive;                  // wind streaks alive across layers (max 1 at a time)
        float lastGust, trigAt = -1f;
        Color tint = Color.white; Vector2 wind, baseWind, baseWind0; Rect region; bool screen, anchored; Color[] tintCols;

        public static void Create(Transform parent, MapAtmosphereConfig c, MapAtmosphereConfig.Layer layer, Rect map, int seed)
        {
            alive = 0;
            var go = new GameObject("Atm_" + layer.name);
            go.transform.SetParent(parent, false);
            go.AddComponent<MapAtmosphereLayer>().Init(c, layer, map, seed);
        }

        void Init(MapAtmosphereConfig c, MapAtmosphereConfig.Layer layer, Rect map, int seed)
        {
            cfg = c; L = layer; mapRect = map; screen = L.space == "screen";
            wind = new Vector2(c.windX, c.windY) * c.windSpeed; baseWind = wind;
            ColorUtility.TryParseHtmlString(L.color, out tint);
            if (MapAtmosphereDebug.TintOverride(L.name, out dbgTint)) { tint = dbgTint; L.tints = null; hasDbgTint = true; }
            if (L.textures != null)
                foreach (string t in L.textures)
                {
                    string path = t.Contains("/") ? t : c.texRoot + t; // a name with a slash is a full Resources path (shared textures of another biome)
                    Texture2D tex = SpriteSheet.TryLoad(path);
                    if (tex == null) { if (Missing.Add(path)) Debug.LogWarning("[ZenoniaProto] Atmosphere texture missing Resources/" + path + ".png: skipped"); continue; }
                    tex.wrapMode = TextureWrapMode.Clamp;
                    names.Add(t);
                    sprites.Add(Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f), tex.width)); // 1 world unit wide
                }
            if (sprites.Count == 0) { enabled = false; return; }
            Shader add = L.dual ? Resources.Load<Shader>("Shaders/AtmosphereDualTone") : L.rimAlpha > 0f ? Resources.Load<Shader>("Shaders/AtmosphereFlake") : L.haze ? Resources.Load<Shader>("Shaders/AtmosphereHaze") : L.additive ? Resources.Load<Shader>(L.maskGain != 1f ? "Shaders/AtmosphereAdd" : "Shaders/SpriteAdditive") : null;
            Material mat = add != null ? new Material(add) { hideFlags = HideFlags.HideAndDontSave } : null;
            if (mat != null && mat.HasProperty("_Intensity")) mat.SetFloat("_Intensity", 1f);
            if (mat != null && mat.HasProperty("_Gain")) mat.SetFloat("_Gain", L.maskGain);
            if (mat != null && mat.HasProperty("_Gamma")) mat.SetFloat("_Gamma", L.maskGamma);
            layerMat = mat;
            if (mat != null && L.dual)
            {
                dual = true; mat.SetFloat("_MaskGain", L.maskGain); mat.SetFloat("_BodyGamma", L.bodyGamma); mat.SetFloat("_DistAmp", L.distort); mat.SetFloat("_DistHz", L.distortHz);
                ColorUtility.TryParseHtmlString(L.bodyTint, out bodyDay); ColorUtility.TryParseHtmlString(L.bodyTintNight, out bodyNight);
                ColorUtility.TryParseHtmlString(L.ridgeTint, out ridgeDay); ColorUtility.TryParseHtmlString(L.ridgeTintNight, out ridgeNight);
            }
            if (mat != null && L.rimAlpha > 0f) { rim = true; Color rc; ColorUtility.TryParseHtmlString(L.rimTint, out rc); mat.SetColor("_RimTint", rc); mat.SetFloat("_Gain", L.maskGain); mat.SetFloat("_Gamma", L.maskGamma); mat.SetFloat("_RimAlpha", L.rimAlpha); }
            if (mat != null && mat.HasProperty("_DistAmp")) { mat.SetFloat("_DistAmp", L.distort); mat.SetFloat("_DistHz", L.distortHz); }
            if (L.tints != null) { tintCols = new Color[L.tints.Length]; for (int k = 0; k < tintCols.Length; k++) ColorUtility.TryParseHtmlString(L.tints[k], out tintCols[k]); }
            anchored = L.space == "anchor" && L.anchorTx != null;
            int n = anchored ? L.anchorTx.Length : screen && L.screenX != null ? L.screenX.Length : L.count;
            var rng = new System.Random(seed);
            int order = L.order == "front" ? FeelConfig.FxOrder - 500 : L.order == "ground" ? GameConfig.GroundOrder + 1 : GameConfig.GroundOrder + 9;
            for (int i = 0; i < n; i++)
            {
                var p = new P { Sr = ProceduralSprites.Child(transform, "p" + i, sprites[0]) };
                p.Sr.sortingOrder = order + i % 3;
                if (mat != null) p.Sr.sharedMaterial = mat;
                p.Pos = new Vector2(Mathf.Lerp(mapRect.xMin, mapRect.xMax, (float)rng.NextDouble()), Mathf.Lerp(mapRect.yMin, mapRect.yMax, (float)rng.NextDouble()));
                Randomise(p, true);
                if (anchored)
                {
                    float ax = L.anchorTx[i], ay = L.anchorTy[i]; Vector2 a0;
                    if (i == 0 && MapAtmosphereDebug.Anchor0(out a0)) { ax = a0.x; ay = a0.y; }
                    p.Pos = new Vector2(ax * GameConfig.TileUnits, GameConfig.MapH - ay * GameConfig.TileUnits);
                }
                p.Next = Random.Range(0f, L.pulseMax); // first pulse early, not after a whole interval
                ps.Add(p);
            }
        }

        void Randomise(P p, bool first)
        {
            int idx = Random.Range(0, sprites.Count);
            string forceTok = MapAtmosphereDebug.ForceWind == null ? null : TokOf(MapAtmosphereDebug.ForceWind);
            if (forceTok != null && Pulsing) { int f = names.FindIndex(n => n.Contains(forceTok) || forceTok == "Curved" && n.Contains("Powder")); if (f >= 0) idx = f; }
            Sprite s = sprites[idx];
            p.Sr.sprite = s;
            p.Size = L.texSizes != null && idx < L.texSizes.Length ? L.texSizes[idx] * Random.Range(0.94f, 1.06f) : Random.Range(L.sizeMin, L.sizeMax);
            float so = MapAtmosphereDebug.SizeOverride(L.name); if (so > 0f) p.Size = so;
            p.Aspect = (float)s.texture.height / s.texture.width * L.stretchY;
            p.YExtra = L.texScaleY != null && idx < L.texScaleY.Length ? L.texScaleY[idx] : 1f;
            p.Alpha = L.texAlphas != null && idx < L.texAlphas.Length ? L.texAlphas[idx] : Random.Range(L.alphaMin, L.alphaMax);
            float ov = MapAtmosphereDebug.AlphaOverride(L.name); if (ov >= 0f) p.Alpha = ov;
            p.Speed = Random.Range(L.speedMin, L.speedMax);
            p.Fall = Random.Range(L.fallMin, L.fallMax) * 0.3f; // px/s at 720p -> world units / s
            if (L.spawnNear && !screen && MapAtmosphere.NearAnchors.Count > 0) p.Pos = NearSpot();
            p.Phase = Random.value * 6.2832f; p.Tw = Random.value * 6.2832f;
            p.Spin = L.spin * (Random.value < 0.5f ? -1f : 1f) * Random.Range(0.6f, 1f);
            if (first || L.spin <= 0f) p.Rot = L.rotation + (L.spin > 0f ? Random.value * 360f : 0f);
        }

        /// <summary>A random point within ~25 units of a tree / portal anchor (anchors inside the current region preferred).</summary>
        Vector2 NearSpot()
        {
            var a = MapAtmosphere.NearAnchors;
            Vector2 pick = a[Random.Range(0, a.Count)];
            for (int k = 0; k < 6 && !region.Contains(pick) && region.width > 0f; k++) pick = a[Random.Range(0, a.Count)];
            return pick + Random.insideUnitCircle * 25f;
        }

        void LateUpdate()
        {
            var mark = MapAtmosphereStats.Start();
            Tick();
            MapAtmosphereStats.Stop(mark);
        }

        void Tick()
        {
            if (cam == null) { cam = Camera.main; if (cam == null || !cam.orthographic) return; }
            float h = cam.orthographicSize * 2f, w = h * cam.aspect;
            Vector2 c = cam.transform.position;
            Rect view = new Rect(c.x - w * 0.5f, c.y - h * 0.5f, w, h);
            region = L.space == "map" ? new Rect(mapRect.x - 40f, mapRect.y - 40f, mapRect.width + 80f, mapRect.height + 80f)
                : new Rect(view.x - w * Margin, view.y - h * Margin, w * (1f + 2f * Margin), h * (1f + 2f * Margin));
            float dt = Time.deltaTime, t = Time.time, night = MapAtmosphere.Night, gust = MapWindGust.Gust;
            baseWind0 = baseWind * Mathf.Lerp(1f, MapAtmosphere.NightWindMul, night);
            wind = baseWind0;
            if (cfg.windVaryDeg > 0f) wind = Quaternion.Euler(0f, 0f, cfg.windVaryDeg * Mathf.Sin(t * 0.25f)) * baseWind0; // direction swings +-windVaryDeg
            float fade = Mathf.Clamp01(1f - L.dayAmount * night) * (1f - L.nightAmount) + L.nightAmount * night;
            if (L.gustOnly) fade *= gust;
            float hour = (float)DayNightTime.Hour;
            if (MapAtmosphereDebug.Hours) fade *= HourMul(hour);
            if (dual)
            {
                layerMat.SetColor("_BodyTint", Color.Lerp(bodyDay, bodyNight, night)); layerMat.SetColor("_RidgeTint", Color.Lerp(ridgeDay, ridgeNight, night));
                layerMat.SetFloat("_BodyAlpha", L.bodyAlpha * (L.bodyHours != null ? Curve(L.bodyHours, hour) : 1f)); layerMat.SetFloat("_RidgeAlpha", L.ridgeAlpha * (L.ridgeHours != null ? Curve(L.ridgeHours, hour) : 1f));
            }
            if (rim) layerMat.SetFloat("_RimMul", MapAtmosphereDebug.NoRim ? 0f : Mathf.Lerp(1f, L.rimNightMul, night));
            Color tc = TintAt(hour); float upp = h / 720f; // world units per 720p screen pixel
            float gs = 1f + L.gustSpeed * gust;
            float qf = AtmosphereQuality.Factor(L.group);
            int active = qf >= 1f ? ps.Count : qf <= 0f ? 0 : Mathf.CeilToInt(ps.Count * qf);
            for (int i = 0; i < ps.Count; i++)
            {
                P p = ps[i];
                if (i >= active) { if (p.Sr.enabled) p.Sr.enabled = false; continue; }   // quality level: this sprite does not exist
                float env = 1f;
                if (Pulsing) env = Pulse(p, dt, view);
                else if (anchored) { }
                else if (screen) ScreenPos(p, i, view);
                else
                {
                    Vector2 wv = L.horizontalOnly ? new Vector2(wind.x, 0f) : wind;
                    p.Pos += (wv * p.Speed * gs + Vector2.up * L.rise - Vector2.up * (p.Fall * (1f + L.gustFall * gust))) * dt;
                    Vector2 wrapped = new Vector2(region.x + Mod(p.Pos.x - region.x, region.width), region.y + Mod(p.Pos.y - region.y, region.height));
                    if ((wrapped - p.Pos).sqrMagnitude > 0.01f) { p.Pos = wrapped; Randomise(p, false); }
                }
                float wob = L.wobble > 0f ? Mathf.Sin(t * L.wobbleHz * 6.2832f + p.Phase) * L.wobble * (1f + L.gustWobble * gust) : 0f;
                Vector2 side = new Vector2(-wind.y, wind.x).normalized;
                Vector3 pos = (Vector3)(p.Pos + side * wob);
                p.Rot += p.Spin * dt;
                float a = p.Alpha * fade * env;
                if (L.twinkle > 0f) a *= 1f - L.twinkle * (0.5f + 0.5f * Mathf.Sin(t * L.twinkleHz * 6.2832f + p.Tw));
                if (L.ripple > 0f) a *= 1f + L.ripple * Mathf.Sin(t * 6.2832f * L.rippleHz + p.Phase * 3f);
                if (L.breath > 0f && MapAtmosphereDebug.Hours) a *= 1f - L.breath * (0.5f + 0.5f * Mathf.Sin(t * 6.2832f / Mathf.Max(0.5f, L.breathPeriod) + p.Phase));
                // view edge fade for torus layers: a sprite popping at the wrap line is invisible
                if (!screen && !anchored && !Pulsing) a *= EdgeFade(p.Pos, region);
                float flip = L.tumble > 0f ? Mathf.Lerp(1f, Mathf.Cos(t * 2.1f + p.Phase), L.tumble) : 1f;
                var tr = p.Sr.transform;
                float sz = L.sizeInPx ? p.Size * upp : p.Size;
                float rot = p.Rot;
                if (L.pivotHead)
                {
                    rot += L.angleWobble * Mathf.Sin(t * 0.045f * 6.2832f + p.Phase);             // swing about the head
                    pos += Quaternion.Euler(0f, 0f, rot) * new Vector3(sz * 0.5f, -sz * p.Aspect * 0.5f, 0f); // anchor = top-left corner
                }
                tr.position = pos;
                tr.rotation = Quaternion.Euler(0f, 0f, rot);
                tr.localScale = new Vector3(sz * flip * p.Sx, sz * p.Aspect * p.Sy * p.YExtra, 1f);
                Color pc = tc;
                if (L.lightTint > 0f && AtmosphereQuality.Current == AtmosphereQuality.Level.High)
                {
                    Color wc; float wl = MapLocalLights.WarmAt(p.Pos, out wc);
                    if (wl > 0f) { pc = Color.Lerp(tc, wc, L.lightTint * wl); a *= 1f + 0.1f * wl; }   // snow flying through firelight picks up its colour (never additive)
                }
                p.Sr.color = new Color(pc.r, pc.g, pc.b, Mathf.Clamp01(a));
                p.Sr.enabled = a > 0.004f;
            }
        }

        /// <summary>Layer colour at `h`: the tintHours / tints gradient when given, else `color`.</summary>
        Color TintAt(float h)
        {
            if (tintCols == null || tintCols.Length == 0 || L.tintHours == null || L.tintHours.Length != tintCols.Length) return tint;
            int n = tintCols.Length;
            for (int i = 0; i < n; i++)
            {
                float h0 = L.tintHours[i], h1 = i + 1 < n ? L.tintHours[i + 1] : L.tintHours[0] + 24f, hh = h < h0 ? h + 24f : h;
                if (hh >= h0 && hh <= h1) return Color.Lerp(tintCols[i], tintCols[(i + 1) % n], h1 > h0 ? (hh - h0) / (h1 - h0) : 0f);
            }
            return tint;
        }

        static float Curve(float[] k, float t)
        {
            int n = k.Length / 2;
            for (int i = 0; i + 1 < n; i++)
                if (t >= k[2 * i] && t <= k[2 * i + 2]) return Mathf.Lerp(k[2 * i + 1], k[2 * i + 3], (t - k[2 * i]) / Mathf.Max(1e-4f, k[2 * i + 2] - k[2 * i]));
            return 0f;
        }

        /// <summary>Alpha multiplier of the layer's hourCurve (1 when it has none).</summary>
        float HourMul(float h)
        {
            float[] k = L.hourCurve;
            if (k == null || k.Length < 4) return 1f;
            int n = k.Length / 2;
            for (int i = 0; i < n; i++)
            {
                float h0 = k[2 * i], h1 = i + 1 < n ? k[2 * i + 2] : k[0] + 24f, m0 = k[2 * i + 1], m1 = i + 1 < n ? k[2 * i + 3] : k[1];
                float hh = h < h0 ? h + 24f : h;
                if (hh >= h0 && hh <= h1) return Mathf.Lerp(m0, m1, h1 > h0 ? (hh - h0) / (h1 - h0) : 0f);
            }
            return 1f;
        }

        /// <summary>One wind pulse: waits Next seconds (and a gust when gustSync), then crosses the view with the wind for Life seconds; returns the fade envelope (0 while idle).</summary>
        float Pulse(P p, float dt, Rect view)
        {
            float gust = MapWindGust.Gust;
            bool rise = gust > 0.05f && lastGust <= 0.05f; lastGust = gust;
            bool dbg = MapAtmosphereDebug.ForceWind != null;
            if (p.Life > 0f && rise && !L.gustTrigger && !p.Boosted) { p.Speed *= 1.3f; p.Boosted = true; }   // a gust while a streak lives: it speeds up x1.3, no second streak
            if (p.Life <= 0f)
            {
                bool go;
                if (L.gustTrigger)
                {
                    if (rise && !dbg && Random.value <= L.gustChance && !(L.noNight && MapAtmosphere.Night > 0.5f)) trigAt = Time.time + Random.Range(L.gustDelayMin, L.gustDelayMax);
                    go = trigAt >= 0f && Time.time >= trigAt && alive < L.maxAlive;
                    if (go) trigAt = -1f;
                }
                else { p.Next -= dt; go = p.Next <= 0f && (!L.gustSync || gust > 0.15f || p.Next < -8f) && alive < L.maxAlive; }
                if (dbg)   // forced-wind captures: only the forced streak, on its texture's layer, at --atm-at
                {
                    go = !forcedDone && Time.time >= MapAtmosphereDebug.At + (L.gustTrigger ? 0.45f : 0f) && names.Exists(n => n.Contains(ForceTok()) || ForceTok() == "Curved" && n.Contains("Powder"));
                    if (go) forcedDone = true;
                }
                if (!go) return 0f;
                Randomise(p, false);
                p.Life = L.lifeMin >= L.lifeMax ? L.lifeMin : Random.Range(L.lifeMin, L.lifeMax); p.Age = 0f; p.Boosted = false; alive++;
                p.Next = Random.Range(L.pulseMin, L.pulseMax) * (MapAtmosphere.Night > 0.5f ? L.pulseNightMul : 1f) * (L.group == "drift" && AtmosphereQuality.Current == AtmosphereQuality.Level.Low ? 2f : 1f);
                Vector2 dir = wind.normalized, side = new Vector2(-dir.y, dir.x);
                Vector2 c = view.center;
                for (int k = 0; k < 8; k++)
                {
                    c = view.center + side * Random.Range(-0.3f, 0.3f) * view.height + dir * Random.Range(-0.1f, 0.1f) * view.width;
                    if (dbg) { c = view.center + new Vector2(70f, 22f); break; }
                    if (!L.avoidAnchors || !NearAnchor(c, 45f)) break;
                }
                if (L.zones != null && !dbg && !ZonePick(view, ref c)) { p.Life = 0f; alive = Mathf.Max(0, alive - 1); p.Next = 1.5f; return 0f; }  // no open sand in view: try again soon
                p.Pos = c - dir * (wind.magnitude * p.Speed * p.Life * 0.5f);
            }
            p.Age += dt; p.Pos += wind * p.Speed * dt;
            if (p.Age >= p.Life) { p.Life = 0f; alive = Mathf.Max(0, alive - 1); return 0f; }
            float u = p.Age / p.Life;
            p.Sx = L.lifeScaleCurve != null && L.lifeScaleCurve.Length >= 4 ? Curve(L.lifeScaleCurve, u) : Mathf.Lerp(L.lifeScaleX0, L.lifeScaleX1, u);
            p.Sy = 1f + L.scaleYWobble * Mathf.Sin(u * 6.2832f * 1.5f + p.Phase);
            if (L.lifeCurve != null && L.lifeCurve.Length >= 4) return Curve(L.lifeCurve, u);
            return Mathf.Min(Mathf.Min(1f, p.Age / (0.25f * p.Life)), (p.Life - p.Age) / (0.25f * p.Life)); // nested: Min(params) would allocate
        }

        /// <summary>Start point inside a random sand zone that overlaps the view; false when none does.</summary>
        bool ZonePick(Rect view, ref Vector2 c)
        {
            int n = L.zones.Length / 4, found = 0, pick = -1;
            for (int i = 0; i < n; i++)
            {
                var r = new Rect(L.zones[4 * i] * GameConfig.TileUnits, GameConfig.MapH - (L.zones[4 * i + 1] + L.zones[4 * i + 3]) * GameConfig.TileUnits, L.zones[4 * i + 2] * GameConfig.TileUnits, L.zones[4 * i + 3] * GameConfig.TileUnits);
                if (r.Overlaps(view) && Random.Range(0, ++found) == 0) pick = i;
            }
            if (pick < 0) return false;
            var z = new Rect(L.zones[4 * pick] * GameConfig.TileUnits, GameConfig.MapH - (L.zones[4 * pick + 1] + L.zones[4 * pick + 3]) * GameConfig.TileUnits, L.zones[4 * pick + 2] * GameConfig.TileUnits, L.zones[4 * pick + 3] * GameConfig.TileUnits);
            float x0 = Mathf.Max(z.xMin, view.xMin), x1 = Mathf.Min(z.xMax, view.xMax), y0 = Mathf.Max(z.yMin, view.yMin), y1 = Mathf.Min(z.yMax, view.yMax);
            c = new Vector2(Random.Range(x0, x1), Random.Range(y0, y1));
            return true;
        }

        static string ForceTok() { return TokOf(MapAtmosphereDebug.ForceWind); }
        static string TokOf(string f) { return f == "E1" ? "Ribbon" : f == "E2" ? "Curved" : f == "E4" ? "ThinBank" : f == "E5" ? "LowCloud" : f == "E6" ? "CrossDrift" : "Layered"; }

        bool forcedDone;
        static bool NearAnchor(Vector2 c, float r)
        {
            foreach (Vector2 a in MapAtmosphere.NearAnchors) if ((a - c).sqrMagnitude < r * r) return true;
            return false;
        }

        /// <summary>Fixed view fractions with a slow drift along the wind; the sprite is kept inside the view so a shaft never leaves the screen.</summary>
        void ScreenPos(P p, int i, Rect view)
        {
            float fx = L.screenX[i], fy = L.screenY != null && i < L.screenY.Length ? L.screenY[i] : 0f;
            float dr = L.wobble * Mathf.Sin(Time.time * L.wobbleHz * 6.2832f + p.Phase);
            p.Pos = new Vector2(view.center.x + fx * view.width + dr * cfg.windX, view.center.y + fy * view.height + dr * cfg.windY);
        }

        static float EdgeFade(Vector2 p, Rect r)
        {
            float m = Mathf.Min(r.width, r.height) * Margin * 0.9f;
            float dx = Mathf.Min(p.x - r.xMin, r.xMax - p.x), dy = Mathf.Min(p.y - r.yMin, r.yMax - p.y);
            return Mathf.Clamp01(Mathf.Min(dx, dy) / m);
        }

        static float Mod(float a, float m) { return a - Mathf.Floor(a / m) * m; }
    }
}
