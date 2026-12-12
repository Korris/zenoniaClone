using System.Collections.Generic;
using UnityEngine;

namespace ZenoniaProto
{
    /// <summary>
    /// City lights of Aurelith Capital (spec "Living Royal Capital"): street lamps (ground pool + source glow), painted-window emissive (per-pixel glass masks, screen blend:
    /// never clips) and soft wall glow. Every group shares one texture + material (batches); per frame only the items in view are considered, the best `cap` of them
    /// (by quality) are faded in, everything else has its renderer switched off, so day time costs nothing. Groups with onTop sit above the painted occluder piece that
    /// covers their spot (a facade is an occluder sprite, the glow must not hide under it). Hours follow the group's curve; windows add a fixed per-window offset
    /// (+-25 min) so a street never lights up in one frame, and the pick is fixed (seeded in Tools/build-aurelith-atmosphere-config.py).
    /// </summary>
    public sealed class MapCityLights : MonoBehaviour
    {
        const float Ppu = 4f, KeyAboveBase = 0.35f;   // ground px per map unit; sort line above a footprint row (same as PaintedMapOccluders)
        sealed class Item { public SpriteRenderer Sr; public Vector2 Pos; public float Half, Shift, Prio, Mul = 1f, Vis, Score, Phase, Target, Now; }
        sealed class Group
        {
            public string Name; public MapAtmosphereConfig.CityGroup C; public Color Tint; public readonly List<Item> Items = new List<Item>(); public Item[] Pick = new Item[0];
            public Material Mat; public Texture2D Tex; public Sprite Shared;
        }
        [System.Serializable] sealed class Piece { public int mx, my, w, h, by; }
        [System.Serializable] sealed class OccFile { public Piece[] pieces; }

        readonly List<Group> groups = new List<Group>(); Camera cam; static MapCityLights current;
        Group lampGround;

        public static void Create(Transform parent, MapAtmosphereConfig cfg, IGameMap map)
        {
            MapAtmosphereConfig.City c = cfg.city;
            if (c == null) return;
            var go = new GameObject("CityLights"); go.transform.SetParent(parent, false);
            var m = go.AddComponent<MapCityLights>(); current = m;
            Piece[] pieces = LoadPieces(map);
            float mapH = GameConfig.MapH, u = 0.3f;   // 0.3 world units per 720p screen pixel (spec sizes are 720p pixels)
            // lamps: ground pool at the pole foot, source glow at the lantern head
            if (c.lamps != null && c.lamps.Length >= 3)
            {
                Group gg = m.Make(go.transform, "lamp-ground", c.lampGround), gs = m.Make(go.transform, "lamp-source", c.lampSource); m.lampGround = gg;
                for (int i = 0; i + 2 < c.lamps.Length; i += 3)
                {
                    float hx = c.lamps[i], hy = c.lamps[i + 1], fy = c.lamps[i + 2];
                    Sprite own = gg != null ? m.PolyPool(gg, c, i / 3, new Vector2(hx, fy + c.lampGround.dy), c.lampGround.wPx * u * c.lampGround.sizeMul, c.lampGround.hPx * u * c.lampGround.sizeMul, fy) : null;
                    if (gg != null) m.Add(gg, go.transform, own, new Vector2(hx, fy + (c.lampGround.dy)), c.lampGround.wPx * u * c.lampGround.sizeMul, c.lampGround.hPx * u * c.lampGround.sizeMul, c.lampGround.onTop ? OrderAt(pieces, hx, fy - 2f, fy) : GameConfig.GroundOrder + 6, 0f, i * 0.37f);
                    if (gs != null) m.Add(gs, go.transform, null, new Vector2(hx, hy), c.lampSource.wPx * u * c.lampSource.sizeMul, c.lampSource.hPx * u * c.lampSource.sizeMul, OrderAt(pieces, hx, hy, fy), 0f, i * 0.37f);
                }
            }
            // windows: sprite per window cut from the painted-mask atlas; wall glow (radial) behind the larger ones; train windows are the same masks, own group
            Texture2D atlas = string.IsNullOrEmpty(c.windowAtlas) ? null : SpriteSheet.TryLoad(c.windowAtlas);
            if (atlas != null)
            {
                m.AddWindows(go.transform, atlas, pieces, c.windows, m.Make(go.transform, "window", c.window), m.Make(go.transform, "wall-glow", c.wallGlow), c.wallGlow);
                m.AddWindows(go.transform, atlas, pieces, c.stationGlass, m.Make(go.transform, "station-glass", c.stationGlassGroup), null, null);
                m.AddWindows(go.transform, atlas, pieces, c.train, m.Make(go.transform, "train-window", c.trainWindow), null, null);
            }
            // hanging teardrop bulbs under the station canopies (source glow only)
            Group gh = m.Make(go.transform, "hang-lamp", c.hangLamps);
            if (gh != null && c.hang != null)
                for (int i = 0; i + 1 < c.hang.Length; i += 2)
                    m.Add(gh, go.transform, null, new Vector2(c.hang[i], c.hang[i + 1]), c.hangLamps.wPx * u * c.hangLamps.sizeMul, c.hangLamps.hPx * u * c.hangLamps.sizeMul, OrderAt(pieces, c.hang[i], c.hang[i + 1], 0f), 0f, i * 0.9f);
            if (!ReleaseBuild.IsRelease) foreach (Group g in m.groups) Debug.Log("[atm] city group " + g.Name + " items " + g.Items.Count);
        }


        void AddWindows(Transform parent, Texture2D atlas, Piece[] pieces, float[] list, Group gw, Group gl, MapAtmosphereConfig.CityGroup wall)
        {
            if (list == null || gw == null) return;
            for (int i = 0; i + 10 < list.Length; i += 11)
            {
                float x = list[i], y = list[i + 1], w = list[i + 2], h = list[i + 3];
                int ax = (int)list[i + 4], ay = (int)list[i + 5], aw = (int)list[i + 6], ah = (int)list[i + 7];
                var sp = Sprite.Create(atlas, new Rect(ax, atlas.height - ay - ah, aw, ah), Vector2.one * 0.5f, Ppu);
                int ord = OrderAt(pieces, x + w * 0.5f, y + h * 0.5f, 0f);
                Item it = Add(gw, parent, sp, new Vector2(x + w * 0.5f, y + h * 0.5f), w, h, ord, list[i + 9], 0f); it.Shift = list[i + 8]; it.Mul = list[i + 10];
                if (gl != null && w * h >= wall.minArea && list[i + 10] >= 0.9f)
                {
                    float s = Mathf.Max(w, h) * wall.sizeMul; Item wg = Add(gl, parent, null, new Vector2(x + w * 0.5f, y + h * 0.5f), s, s * 0.9f, ord - 1, w * h, i * 0.1f); if (wg != null) wg.Shift = list[i + 8];
                }
            }
        }


        /// <summary>Own mask sprite for a lamp that stands beside a wall / stairs / platform edge: radial pool (gamma) x hand-made receive polygon (feather ~15 px), so no light climbs a facade or falls on the rails.
        /// City.lampPoly = [lampIndex, pointCount, dx, dy ...] offsets from the pole foot (map units, y down). Null = the shared soft ellipse.</summary>
        Sprite PolyPool(Group g, MapAtmosphereConfig.City c, int lamp, Vector2 centre, float w, float h, float footY)
        {
            if (c.lampPoly == null || MapAtmosphereDebug.LayerOff("lamp-poly")) return null;   // --atm-off lamp-poly: A/B of the receive polygons
            for (int i = 0; i + 1 < c.lampPoly.Length; )
            {
                int idx = (int)c.lampPoly[i], n = (int)c.lampPoly[i + 1];
                if (idx == lamp)
                {
                    float fx = c.lamps[lamp * 3];
                    var poly = new float[n * 2];
                    for (int k = 0; k < n; k++) { poly[k * 2] = fx + c.lampPoly[i + 2 + k * 2]; poly[k * 2 + 1] = footY + c.lampPoly[i + 3 + k * 2]; }
                    int tw = 96, th = Mathf.Max(16, Mathf.RoundToInt(96f * h / w));
                    var tex = new Texture2D(tw, th, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
                    var px = new Color32[tw * th]; float feather = 15f * 0.3f;
                    for (int j = 0; j < th; j++)
                        for (int a = 0; a < tw; a++)
                        {
                            float uu = (a + 0.5f) / tw * 2f - 1f, vv = (j + 0.5f) / th * 2f - 1f, r = Mathf.Sqrt(uu * uu + vv * vv), rad = Mathf.Clamp01(1f - r); rad *= rad * (3f - 2f * rad);
                            float mval = Mathf.Pow(rad, g.C.gamma);
                            if (mval > 0f) mval *= Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(MapLocalLights.SignedDistance(poly, new Vector2(centre.x + uu * w * 0.5f, centre.y - vv * h * 0.5f)) / feather * 0.5f + 0.5f));
                            byte bb = (byte)Mathf.Clamp(Mathf.RoundToInt(mval * 255f), 0, 255); px[j * tw + a] = new Color32(bb, bb, bb, 255);
                        }
                    tex.SetPixels32(px); tex.Apply(false, true); polyTex.Add(tex);
                    return Sprite.Create(tex, new Rect(0, 0, tw, th), Vector2.one * 0.5f, tw / w);
                }
                i += 2 + n * 2;
            }
            return null;
        }
        readonly List<Texture2D> polyTex = new List<Texture2D>();

        Group Make(Transform parent, string name, MapAtmosphereConfig.CityGroup c)
        {
            if (c == null || MapAtmosphereDebug.LayerOff(name)) return null;
            var g = new Group { Name = name, C = c };
            ColorUtility.TryParseHtmlString(c.tint, out g.Tint);
            Color dbgTint; if (MapAtmosphereDebug.TintOverride(name, out dbgTint)) g.Tint = dbgTint;   // dev flags: --atm-tint name=#hex, --atm-alpha name=v
            float dbgAlpha = MapAtmosphereDebug.AlphaOverride(name); if (dbgAlpha >= 0f) c.alpha = dbgAlpha;
            if (!ReleaseBuild.IsRelease) c.gain = ArgGain(name, c.gain);
            Shader sh = Resources.Load<Shader>(c.screen ? "Shaders/SpriteScreen" : "Shaders/SpriteAdditive");
            if (sh == null) return null;
            string path = !string.IsNullOrEmpty(c.tex) && SpriteSheet.TryLoad(c.tex) != null ? c.tex : c.texFallback;   // final atlas art when it exists, the older grey mask until then
            Texture2D tex = string.IsNullOrEmpty(path) ? null : SpriteSheet.TryLoad(path);
            Material mat = new Material(sh) { hideFlags = HideFlags.HideAndDontSave, name = "City_" + name }; mat.SetFloat("_Intensity", c.gain);
            if (c.screen) { mat.SetFloat("_Gamma", c.gamma); mat.SetFloat("_Mode", c.lit ? 1f : 0f); mat.SetInt("_SrcBlend", (int)(c.lit ? UnityEngine.Rendering.BlendMode.SrcAlpha : c.add ? UnityEngine.Rendering.BlendMode.One : UnityEngine.Rendering.BlendMode.OneMinusDstColor)); mat.SetInt("_DstBlend", (int)(c.lit ? UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha : UnityEngine.Rendering.BlendMode.One)); }
            groups.Add(g); g.Mat = mat; g.Tex = tex; return g;
        }

        /// <summary>Dev only: `--atm-gain name=v` overrides a group's shader gain (sweeps without a rebuild).</summary>
        static float ArgGain(string name, float dflt)
        {
            string[] a = System.Environment.GetCommandLineArgs();
            for (int i = 0; i + 1 < a.Length; i++)
                if (a[i] == "--atm-gain" && a[i + 1].StartsWith(name + "=", System.StringComparison.Ordinal))
                { float v; if (float.TryParse(a[i + 1].Substring(name.Length + 1), System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out v)) return v; }
            return dflt;
        }

        Item Add(Group g, Transform parent, Sprite own, Vector2 pos, float wUnits, float hUnits, int order, float prio, float phase)
        {
            Sprite sp = own;
            if (sp == null)
            {
                if (g.Tex == null) return null;
                sp = g.Shared; if (sp == null) { sp = g.Shared = Sprite.Create(g.Tex, new Rect(0, 0, g.Tex.width, g.Tex.height), Vector2.one * 0.5f, g.Tex.width); }
            }
            var it = new Item { Pos = pos, Half = Mathf.Max(wUnits, hUnits) * 0.5f, Prio = prio, Phase = phase };
            it.Sr = ProceduralSprites.Child(parent, g.Name, sp); it.Sr.sharedMaterial = g.Mat; it.Sr.sortingOrder = order; it.Sr.enabled = false;
            it.Sr.transform.position = new Vector3(pos.x, GameConfig.MapH - pos.y, g.C.onTop ? -0.3f : 0f);
            if (own == null) it.Sr.transform.localScale = new Vector3(wUnits / sp.bounds.size.x, hUnits / sp.bounds.size.y, 1f);
            g.Items.Add(it); return it;
        }

        static Piece[] LoadPieces(IGameMap map)
        {
            var tm = map as TileMapBase; if (tm == null || string.IsNullOrEmpty(tm.OccluderData)) return null;
            TextAsset ta = Resources.Load<TextAsset>(tm.OccluderData); if (ta == null) return null;
            try { return JsonUtility.FromJson<OccFile>(ta.text).pieces; } catch (System.Exception) { return null; }
        }

        /// <summary>Sort order just above the frontmost occluder piece that covers (x, yDown) (map units); with no piece, the order of a footprint at footY, else ground level.</summary>
        static int OrderAt(Piece[] pieces, float x, float yDown, float footY)
        {
            int by = -1;
            if (pieces != null)
            {
                float px = x * Ppu, py = yDown * Ppu;
                foreach (Piece p in pieces) if (px >= p.mx && px <= p.mx + p.w && py >= p.my && py <= p.my + p.h && p.by > by) by = p.by;
            }
            if (by < 0 && footY > 0f) by = Mathf.FloorToInt(footY / GameConfig.TileUnits);
            if (by < 0) return GameConfig.GroundOrder + 6;
            float key = GameConfig.MapH - (by + 1 - KeyAboveBase) * GameConfig.TileUnits;
            return GameConfig.OrderBase(key) + GameConfig.OrderStride - 1;
        }

        void LateUpdate()
        {
            var mark = MapAtmosphereStats.Start();
            if (cam == null) cam = Camera.main;
            if (cam == null) { MapAtmosphereStats.Stop(mark); return; }
            float h = (float)DayNightTime.Hour, t = Time.time, dt = Time.deltaTime, vh = cam.orthographicSize, vw = vh * cam.aspect;
            Vector2 cc = cam.transform.position;
            AtmosphereQuality.Level q = AtmosphereQuality.Current;
            foreach (Group g in groups)
            {
                MapAtmosphereConfig.CityGroup c = g.C;
                int cap = q == AtmosphereQuality.Level.High ? c.capHigh : q == AtmosphereQuality.Level.Medium ? c.capMedium : c.capLow;
                if (g.Pick.Length != cap) g.Pick = new Item[Mathf.Max(0, cap)];
                int n = 0, max = g.Pick.Length;
                foreach (Item it in g.Items)
                {
                    it.Target = 0f;
                    float mul = Curve(c.hours, h + it.Shift) * it.Mul;
                    if (Mathf.Abs(it.Pos.x - cc.x) > vw + it.Half || Mathf.Abs((GameConfig.MapH - it.Pos.y) - cc.y) > vh + it.Half) { it.Vis = 0f; it.Now = 0f; if (it.Sr.enabled) it.Sr.enabled = false; continue; }
                    if (mul <= 0.003f) { if (it.Vis <= 0.003f && it.Sr.enabled) it.Sr.enabled = false; continue; }
                    if (max == 0) continue;
                    float score = c.byDistance ? -(it.Pos - new Vector2(cc.x, GameConfig.MapH - cc.y)).sqrMagnitude : it.Prio;
                    if (it.Vis > 0.5f) score += c.byDistance ? 900f : 2f;   // hysteresis: a lit item is only replaced by a clearly better one (no flicker at the cap while the camera moves)
                    if (n == max && score <= g.Pick[n - 1].Score) continue;
                    it.Score = score;
                    int pos = n < max ? n : max - 1;   // keep the best `max` by score: insertion into a short descending array
                    while (pos > 0 && g.Pick[pos - 1].Score < score) { g.Pick[pos] = g.Pick[pos - 1]; pos--; }
                    g.Pick[pos] = it; if (n < max) n++;
                }
                for (int i = 0; i < n; i++) g.Pick[i].Target = 1f;
                foreach (Item it in g.Items)
                {
                    if (it.Target <= 0f && it.Vis <= 0.003f) continue;
                    it.Vis = Mathf.MoveTowards(it.Vis, it.Target, dt / Mathf.Max(0.05f, c.fadeSec));
                    float k = Curve(c.hours, h + it.Shift) * it.Mul;
                    float br = c.breath > 0f ? 1f - c.breath * (0.5f + 0.5f * Mathf.Sin(t * 6.2832f / Mathf.Max(1f, c.breathPeriod) + it.Phase)) : 1f;
                    float a = Mathf.Clamp01(c.alpha * k * it.Vis * br * MapAtmosphereDebug.LightBoost);
                    it.Sr.color = new Color(g.Tint.r, g.Tint.g, g.Tint.b, a);
                    it.Sr.enabled = a > 0.003f;
                    it.Now = k * it.Vis;
                }
                if (MapAtmosphereStats.On && Time.frameCount % 240 == 0) { int on = 0; foreach (Item it in g.Items) if (it.Sr.enabled) on++; Debug.Log("[atm] city " + g.Name + " active " + on + " of " + g.Items.Count + " cap " + cap + " hour " + h.ToString("0.0")); }
            }
            MapAtmosphereStats.Stop(mark);
        }

        static float Curve(float[] k, float h)
        {
            if (k == null || k.Length < 4) return 1f;
            h = Mathf.Repeat(h, 24f);
            for (int i = 0; i + 3 < k.Length; i += 2)
                if (h >= k[i] && h <= k[i + 2]) return Mathf.Lerp(k[i + 1], k[i + 3], (h - k[i]) / Mathf.Max(1e-3f, k[i + 2] - k[i]));
            return k[1];
        }


        /// <summary>0..1 how close `pos` (world, y up) is to a lit street-lamp pool x its brightness; the hero's own light gives way there (Player Light V1.1, spec 8.3).</summary>
        public static float LampProximity(Vector2 pos) { Color c; float s = LampWarm(pos, out c, 1f); return Mathf.Clamp01(s * 1.5f); }

        /// <summary>Warm tint strength (spec 8.3: 0.06 under a lamp) for a unit at `pos` (world, y up), falling off with distance to the lit lamp.</summary>
        public static float TintAt(Vector2 pos, out Color tint) { return LampWarm(pos, out tint, 0.06f); }

        static float LampWarm(Vector2 pos, out Color tint, float strength)
        {
            tint = Color.white; float best = 0f;
            if (current == null || current.lampGround == null) return 0f;
            Group g = current.lampGround; float r = g.C.wPx * 0.3f * 0.5f; tint = g.Tint;
            foreach (Item it in g.Items)
            {
                if (it.Now <= 0.01f) continue;
                float d = (pos - new Vector2(it.Pos.x, GameConfig.MapH - it.Pos.y)).magnitude / r; if (d >= 1f) continue;
                float s = (1f - d) * (1f - d) * Mathf.Clamp01(it.Now / 0.3f) * strength;
                if (s > best) best = s;
            }
            return best;
        }

        void OnDestroy() { foreach (Texture2D t in polyTex) Destroy(t); foreach (Group g in groups) { if (g.Mat != null) Destroy(g.Mat); if (g.Shared != null) Destroy(g.Shared); } if (current == this) current = null; }
    }
}
