using System.Collections.Generic;
using UnityEngine;

namespace ZenoniaProto
{
    /// <summary>
    /// Local lights of the map (desert fire bowls): each is an additive sprite whose texture is a soft radial multiplied by a hand-made receive polygon (floors, stairs and stone
    /// faces that can catch light; nothing behind walls), feathered, so there is no hard ellipse edge and no light on other levels. Intensity follows an hour curve with a slow
    /// breath and a fast ripple (different phase per light). Lights with entityTint warm the units standing near them (MapEntityShade reads TintAt); FX and UI never.
    /// </summary>
    public sealed class MapLocalLights : MonoBehaviour
    {
        sealed class Light { public List<SpriteRenderer> Props = new List<SpriteRenderer>(); public MapAtmosphereConfig.LocalLight C; public SpriteRenderer Sr; public Color Tint; public Vector2 Pos; public float Radius, Now; }
        static MapLocalLights current; readonly List<Light> lights = new List<Light>();
        const float UnitsPerPx = 0.3f;

        public static void Create(Transform parent, MapAtmosphereConfig cfg)
        {
            if (cfg.lights == null || cfg.lights.Length == 0) return;
            var go = new GameObject("LocalLights"); go.transform.SetParent(parent, false);
            var m = go.AddComponent<MapLocalLights>(); current = m;
            Shader sh = Resources.Load<Shader>("Shaders/SpriteAdditive");
            if (sh == null) return;
            var mat = new Material(sh) { hideFlags = HideFlags.HideAndDontSave }; mat.SetFloat("_Intensity", Mathf.Max(0.1f, cfg.lightGain)); m.mat = mat;
            Transform mapRoot = parent.parent;
            foreach (MapAtmosphereConfig.LocalLight c in cfg.lights)
            {
                if (MapAtmosphereDebug.LayerOff(c.name)) continue;
                if (!string.IsNullOrEmpty(c.followProp))   // placed on the real prop sprite (campfire): world position + offset
                {
                    SpriteRenderer fp = null;
                    foreach (SpriteRenderer r in mapRoot.GetComponentsInChildren<SpriteRenderer>(true)) if (r.transform.parent == mapRoot && r.name.Contains(c.followProp)) { fp = r; break; }
                    if (fp == null) continue;
                    c.x = fp.transform.position.x + c.dx; c.y = GameConfig.MapH - (fp.transform.position.y + c.dy);
                }
                var l = new Light { C = c, Pos = new Vector2(c.x, GameConfig.MapH - c.y) };
                ColorUtility.TryParseHtmlString(c.tint, out l.Tint);
                float w = c.wPx * UnitsPerPx, h = c.hPx * UnitsPerPx; l.Radius = Mathf.Max(w, h) * 0.5f;
                Texture2D tex = MakeMask(c, w, h);
                var sp = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f), tex.width / w);
                l.Sr = ProceduralSprites.Child(go.transform, c.name, sp);
                l.Sr.sharedMaterial = c.multiply ? m.MulMat() : mat; l.Sr.sortingOrder = GameConfig.GroundOrder + 6; // over ground / shadows, under every unit
                l.Sr.transform.position = new Vector3(l.Pos.x, l.Pos.y, 0f);
                l.Sr.transform.localScale = Vector3.one; // the sprite is already w x h world units (ppu = tex width / w)
                m.lights.Add(l);
                if (c.propTint)   // props standing near the fire (pines) take its warm light on their low parts (shader _WarmStrength, weight falls with height)
                    foreach (SpriteRenderer r in mapRoot.GetComponentsInChildren<SpriteRenderer>(true))
                        if (r.transform.parent == mapRoot && r.sprite != null && !r.name.StartsWith("Ground", System.StringComparison.Ordinal) && ((Vector2)r.transform.position - l.Pos).magnitude < l.Radius * c.propRadius) l.Props.Add(r);
                string hm; float hr;
                if (!string.IsNullOrEmpty(c.followProp) && MapAtmosphereDebug.HideProps(out hm, out hr))   // capture only: show the flame that a pine hides
                    foreach (SpriteRenderer r in mapRoot.GetComponentsInChildren<SpriteRenderer>(true))
                        if (r.transform.parent == mapRoot && r.name.Contains(hm) && ((Vector2)r.transform.position - l.Pos).magnitude < hr) r.enabled = false;
                if (!ReleaseBuild.IsRelease) Debug.Log("[atm] light " + c.name + " pos " + l.Pos + " size " + w.ToString("0.0") + "x" + h.ToString("0.0") + " tex " + tex.width + "x" + tex.height);
            }
        }

        Material mat, matMul;
        Material MulMat() { if (matMul == null) matMul = new Material(Resources.Load<Shader>("Shaders/AtmosphereMultiply")) { hideFlags = HideFlags.HideAndDontSave }; return matMul; }   // soft architecture shadows (Aurelith round 2)
        readonly MaterialPropertyBlock pblock = new MaterialPropertyBlock();
        static readonly int WarmId = Shader.PropertyToID("_WarmColor"), WarmStr = Shader.PropertyToID("_WarmStrength");
        /// <summary>0..1 how close `pos` is to any local ground light (campfire, fire bowls: lights with entityTint or snowTint), x its current intensity. Player Light V1.1 uses it.</summary>
        public static float NearLightProximity(Vector2 pos)
        {
            float best = 0f; if (current == null) return MapCityLights.LampProximity(pos);
            foreach (Light l in current.lights)
            {
                if (!l.C.entityTint && !l.C.snowTint) continue;
                float d = (pos - l.Pos).magnitude / l.Radius; if (d >= 1f) continue;
                float s = (1f - d) * (1f - d) * Mathf.Clamp01(l.Now / 0.3f);
                if (s > best) best = s;
            }
            return Mathf.Max(Mathf.Clamp01(best * 1.5f), MapCityLights.LampProximity(pos));
        }

        /// <summary>0..1 how close `pos` is to a snowTint light (campfire), x its current intensity: the hero's own night light is turned down there so the two pools do not stack (review 14).</summary>
        public static float FireProximity(Vector2 pos)
        {
            Color c; return WarmAt(pos, out c);
        }

        /// <summary>0..1 warm falloff of the snowTint lights at `pos` (x their intensity); out = light colour. Snow particles colour themselves with it.</summary>
        public static float WarmAt(Vector2 pos, out Color tint)
        {
            tint = Color.white; float best = 0f;
            if (current == null) return 0f;
            foreach (Light l in current.lights)
            {
                if (!l.C.snowTint) continue;
                float d = (pos - l.Pos).magnitude / l.Radius; if (d >= 1f) continue;
                float s = (1f - d) * (1f - d) * Mathf.Clamp01(l.Now / 0.42f);
                if (s > best) { best = s; tint = l.Tint; }
            }
            return best;
        }
        void OnDestroy() { if (mat != null) Destroy(mat); if (matMul != null) Destroy(matMul); if (current == this) current = null; foreach (Light l in lights) if (l.Sr != null && l.Sr.sprite != null) Destroy(l.Sr.sprite.texture); }

        /// <summary>Radial falloff x polygon (soft edge). Texture 96 px wide, rgb = mask (SpriteAdditive adds rgb x tint x alpha).</summary>
        static Texture2D MakeMask(MapAtmosphereConfig.LocalLight c, float w, float h)
        {
            int tw = 96, th = Mathf.Max(16, Mathf.RoundToInt(96f * h / w));
            var tex = new Texture2D(tw, th, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
            var px = new Color32[tw * th];
            Vector2 centre = new Vector2(c.x, c.y); float feather = Mathf.Max(0.5f, c.featherPx * UnitsPerPx);
            bool poly = c.polygon != null && c.polygon.Length >= 6;
            for (int j = 0; j < th; j++)
                for (int i = 0; i < tw; i++)
                {
                    float u = (i + 0.5f) / tw * 2f - 1f, v = (j + 0.5f) / th * 2f - 1f;
                    float r = Mathf.Sqrt(u * u + v * v), radial = Mathf.Clamp01(1f - r); radial *= radial * (3f - 2f * radial); // smoothstep: no ellipse edge
                    float m = Mathf.Pow(c.flat ? 1f : radial, c.gamma) * c.peak;   // flat = polygon only (arena ambient compensation, no bright circle)   // gamma < 1 widens the mid-tones (spec round 2: station 0.75-0.85)
                    if (poly && m > 0f)
                    {
                        Vector2 p = new Vector2(centre.x + u * w * 0.5f, centre.y - v * h * 0.5f);    // map units, y down (texture row 0 = bottom)
                        float d = SignedDistance(c.polygon, p);                                         // > 0 inside
                        m *= Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(d / feather * 0.5f + 0.5f));
                    }
                    byte b = (byte)Mathf.Clamp(Mathf.RoundToInt(m * 255f), 0, 255);
                    px[j * tw + i] = new Color32(b, b, b, 255);
                }
            tex.SetPixels32(px); tex.Apply(false, true);
            return tex;
        }

        internal static float SignedDistance(float[] poly, Vector2 p)
        {
            int n = poly.Length / 2; bool inside = false; float best = float.MaxValue;
            for (int i = 0, j = n - 1; i < n; j = i++)
            {
                Vector2 a = new Vector2(poly[2 * i], poly[2 * i + 1]), b = new Vector2(poly[2 * j], poly[2 * j + 1]);
                if ((a.y > p.y) != (b.y > p.y) && p.x < (b.x - a.x) * (p.y - a.y) / (b.y - a.y) + a.x) inside = !inside;
                Vector2 ab = b - a; float t = Mathf.Clamp01(Vector2.Dot(p - a, ab) / Mathf.Max(1e-5f, ab.sqrMagnitude));
                best = Mathf.Min(best, (p - (a + ab * t)).magnitude);
            }
            return inside ? best : -best;
        }

        void LateUpdate()
        {
            var mark = MapAtmosphereStats.Start();
            float h = (float)DayNightTime.Hour, t = Time.time;
            foreach (Light l in lights)
            {
                float k = Curve(l.C.hours, h);
                float a = k * (1f - l.C.breath * (0.5f + 0.5f * Mathf.Sin(t * 6.2832f / Mathf.Max(0.5f, l.C.breathPeriod) + l.C.phase))) * (1f + l.C.ripple * Mathf.Sin(t * 6.2832f * l.C.rippleHz + l.C.phase * 2f));
                l.Now = k;
                l.Sr.color = new Color(l.Tint.r, l.Tint.g, l.Tint.b, Mathf.Clamp01(a * MapAtmosphereDebug.LightBoost));
                if (l.Props.Count > 0)
                {
                    float ws = l.C.propStrength * Mathf.Clamp01(k / 0.42f) * Mathf.Clamp(a / Mathf.Max(0.01f, k), 0.7f, 1.2f);
                    foreach (SpriteRenderer r in l.Props)
                    {
                        if (r == null) continue;
                        float d = Mathf.Clamp01(1f - ((Vector2)r.transform.position - l.Pos).magnitude / (l.Radius * l.C.propRadius));
                        r.GetPropertyBlock(pblock); pblock.SetColor(WarmId, l.Tint); pblock.SetFloat(WarmStr, ws * d * d); r.SetPropertyBlock(pblock);
                    }
                }
                l.Sr.enabled = a > 0.003f && !(l.C.lowOff && AtmosphereQuality.Current == AtmosphereQuality.Level.Low);
                if (MapAtmosphereStats.On && Time.frameCount % 240 == 0) Debug.Log("[atm] light " + l.C.name + " k=" + k.ToString("0.00") + " a=" + a.ToString("0.00") + " enabled " + l.Sr.enabled + " order " + l.Sr.sortingOrder);
            }
            MapAtmosphereStats.Stop(mark);
        }

        static float Curve(float[] k, float h)
        {
            if (k == null || k.Length < 4) return 1f;
            for (int i = 0; i + 3 < k.Length; i += 2)
                if (h >= k[i] && h <= k[i + 2]) return Mathf.Lerp(k[i + 1], k[i + 3], (h - k[i]) / Mathf.Max(1e-3f, k[i + 2] - k[i]));
            return k[1];
        }

        /// <summary>Warm tint strength 0..1 (x the light's entityStrength) a unit at `pos` receives from entity-tinting lights, with distance falloff. Out: tint colour.</summary>
        public static float TintAt(Vector2 pos, out Color tint)
        {
            tint = Color.white; float best = MapCityLights.TintAt(pos, out tint);
            if (current == null) return best;
            foreach (Light l in current.lights)
            {
                if (!l.C.entityTint) continue;
                float d = (pos - l.Pos).magnitude / l.Radius; if (d >= 1f) continue;
                float s = (1f - d) * (1f - d) * Mathf.Clamp01(l.Now / 0.4f) * l.C.entityStrength;
                if (s > best) { best = s; tint = l.Tint; }
            }
            return best;
        }
    }
}
