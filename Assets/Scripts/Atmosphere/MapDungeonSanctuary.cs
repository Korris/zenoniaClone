using System.Collections.Generic;
using UnityEngine;

namespace ZenoniaProto
{
    /// <summary>
    /// Thornheart Chamber D4 extras that sit on the one painted map: emissive overlays cut from the ground art (mushroom caps, the root door, the faint central symbol) and the soft canopy light
    /// shafts. Both follow the boss profile (MapDungeonLights.BossK, set by MapDungeonAir): the symbol fades to 0 when the boss engages, shafts go to shaftEng. Overlays are plain quads over the
    /// ground (SpriteScreen), under every unit, so they can never read as a telegraph on the floor.  `--atm-off dg-overlay,dg-shaft` for A/B.
    /// </summary>
    public sealed class MapDungeonSanctuary : MonoBehaviour
    {
        sealed class Ov { public SpriteRenderer Sr; public MapAtmosphereConfig.Overlay O; public Color C; public float Phase, Period; }
        sealed class Sh { public SpriteRenderer Sr; public float Phase, Period; public Vector2 Top; public float Ang, W, H, A; }
        MapAtmosphereConfig.Dungeon D; readonly List<Ov> ovs = new List<Ov>(); readonly List<Sh> shafts = new List<Sh>(); readonly List<Material> mats = new List<Material>(); readonly List<Sprite> sprites = new List<Sprite>();
        Color shaftTint; public static float LastSymbolAlpha = -1f;
        static MapDungeonSanctuary self;

        /// <summary>Canopy shaft light at a world position, 0..1: inside a lit shaft rectangle (soft edges), x its current breath, x the boss factor (Harmony R4: shaft response only where it really shines).</summary>
        public static float ShaftAt(Vector2 pos)
        {
            if (self == null) return 0f;
            float best = 0f;
            foreach (Sh s in self.shafts)
            {
                if (s.A <= 0.01f) continue;
                Vector2 d = pos - s.Top; float a = s.Ang * Mathf.Deg2Rad, c = Mathf.Cos(a), sn = Mathf.Sin(a);
                float lx = d.x * c - d.y * sn, ly = d.x * sn + d.y * c;              // the sprite is rotated by -angle: undo it
                float u = Mathf.Abs(lx) / (s.W * 0.5f), v = -ly / s.H; if (u >= 1f || v <= 0f || v >= 1f) continue;
                float k = (1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.55f, 1f, u))) * Mathf.SmoothStep(0f, 1f, v / 0.12f) * (1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.8f, 1f, v)));
                best = Mathf.Max(best, k * s.A);
            }
            return best;
        }

        public static void Create(Transform parent, MapAtmosphereConfig cfg)
        {
            if (cfg.dungeon == null || !MapDungeonLights.Active || ((cfg.dungeon.overlays == null || cfg.dungeon.overlays.Length == 0) && (cfg.dungeon.shafts == null || cfg.dungeon.shafts.Length == 0))) return;
            var go = new GameObject("DungeonSanctuary"); go.transform.SetParent(parent, false);
            var m = go.AddComponent<MapDungeonSanctuary>(); m.D = cfg.dungeon; self = m; m.Build(go.transform, cfg);
        }

        Material Mat(bool lit, float gain, float gamma)
        {
            Shader sh = Resources.Load<Shader>("Shaders/SpriteScreen"); if (sh == null) return null;
            var m = new Material(sh) { hideFlags = HideFlags.HideAndDontSave };
            m.SetFloat("_Mode", lit ? 1f : 0f); m.SetInt("_SrcBlend", (int)(lit ? UnityEngine.Rendering.BlendMode.SrcAlpha : UnityEngine.Rendering.BlendMode.One)); m.SetInt("_DstBlend", (int)(lit ? UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha : UnityEngine.Rendering.BlendMode.One));
            m.SetFloat("_Intensity", gain); m.SetFloat("_Gamma", gamma); mats.Add(m); return m;
        }

        void Build(Transform root, MapAtmosphereConfig cfg)
        {
            if (D.overlays != null)
                foreach (var o in D.overlays)
                {
                    if (MapAtmosphereDebug.LayerOff("dg-" + o.tex.Substring(o.tex.LastIndexOf('/') + 1))) continue;   // one overlay alone: --atm-off dg-TH_Emissive_Symbol
                    Texture2D t = SpriteSheet.TryLoad(o.tex); Material mt = Mat(o.lit, o.gain, o.gamma); if (t == null || mt == null) continue;
                    Sprite sp = Sprite.Create(t, new Rect(0, 0, t.width, t.height), Vector2.one * 0.5f, t.width); sprites.Add(sp);
                    var ov = new Ov { O = o, Phase = Random.value * 6.2832f, Period = Random.Range(o.perMin, o.perMax) }; ColorUtility.TryParseHtmlString(o.tint, out ov.C);
                    ov.Sr = ProceduralSprites.Child(root, "dg-overlay", sp); ov.Sr.sharedMaterial = mt; ov.Sr.sortingOrder = GameConfig.GroundOrder + 7; ov.Sr.enabled = false;
                    ov.Sr.transform.position = new Vector3(o.x + o.w * 0.5f, GameConfig.MapH - (o.y + o.h * 0.5f), 0f); ov.Sr.transform.localScale = new Vector3(o.w, o.h / sp.bounds.size.y, 1f);
                    ovs.Add(ov);
                }
            if (D.shafts != null && D.shafts.Length > 0)
            {
                Texture2D t = SpriteSheet.TryLoad("Sprites/fx/atmosphere/galecrest/GF_C_V2_Parallel"); Material mt = Mat(false, D.shaftGain, D.shaftGamma);
                if (t != null && mt != null)
                {
                    Sprite sp = Sprite.Create(t, new Rect(0, 0, t.width, t.height), new Vector2(0.5f, 1f), t.width); sprites.Add(sp); ColorUtility.TryParseHtmlString("#FFE5A1", out shaftTint);
                    foreach (var s in D.shafts)
                    {
                        var sh = new Sh { Phase = Random.value * 6.2832f, Period = Random.Range(8f, 12f) };
                        sh.Sr = ProceduralSprites.Child(root, "dg-shaft", sp); sh.Sr.sharedMaterial = mt; sh.Sr.sortingOrder = GameConfig.GroundOrder + 9; sh.Sr.enabled = false;
                        float w = Random.Range(90f, 140f) * 0.3f * D.shaftWMul, h = Random.Range(180f, 260f) * 0.3f;
                        sh.Sr.transform.position = new Vector3(s.x, GameConfig.MapH - s.y, 0f); sh.Sr.transform.localScale = new Vector3(w, h / sp.bounds.size.y, 1f); sh.Sr.transform.rotation = Quaternion.Euler(0f, 0f, -s.angle);
                        sh.Top = new Vector2(s.x, GameConfig.MapH - s.y); sh.Ang = s.angle; sh.W = w; sh.H = h; shafts.Add(sh);
                    }
                }
            }
        }

        void OnDestroy() { if (self == this) self = null; foreach (Sprite sp in sprites) if (sp != null) Destroy(sp); foreach (Material m in mats) if (m != null) Destroy(m); }

        void LateUpdate()
        {
            var mark = MapAtmosphereStats.Start();
            float t = Time.time, bk = MapDungeonLights.BossK; AtmosphereQuality.Level q = AtmosphereQuality.Current;
            bool offO = MapAtmosphereDebug.LayerOff("dg-overlay"), offS = MapAtmosphereDebug.LayerOff("dg-shaft");
            foreach (Ov ov in ovs)
            {
                float a = ov.O.alpha * (1f + ov.O.breath * Mathf.Sin(t * 6.2832f / ov.Period + ov.Phase)) * Mathf.Lerp(1f, ov.O.engMul, bk);
                bool on = !offO && a > 0.002f; if (ov.Sr.enabled != on) ov.Sr.enabled = on;
                if (on) ov.Sr.color = new Color(ov.C.r, ov.C.g, ov.C.b, a);
                if (ov.O.engMul <= 0.001f) LastSymbolAlpha = a;
            }
            int n = q == AtmosphereQuality.Level.High ? shafts.Count : q == AtmosphereQuality.Level.Medium ? Mathf.Min(1, shafts.Count) : 0;
            for (int i = 0; i < shafts.Count; i++)
            {
                Sh s = shafts[i]; bool on = !offS && i < n;
                float a = on ? Mathf.Lerp(D.shaftMin, D.shaftMax, 0.5f + 0.5f * Mathf.Sin(t * 6.2832f / s.Period + s.Phase)) * Mathf.Lerp(1f, D.shaftEng, bk) : 0f;
                s.A = D.shaftMax > 0f ? Mathf.Clamp01(a / D.shaftMax) : 0f;
                if (s.Sr.enabled != (a > 0.002f)) s.Sr.enabled = a > 0.002f;
                if (a > 0.002f) s.Sr.color = new Color(shaftTint.r, shaftTint.g, shaftTint.b, a);
            }
            MapAtmosphereStats.Stop(mark);
        }
    }
}
