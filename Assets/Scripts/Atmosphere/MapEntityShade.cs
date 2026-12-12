using System.Collections.Generic;
using UnityEngine;

namespace ZenoniaProto
{
    /// <summary>
    /// V1.4 (spec 4.6): the local hero and the monsters on screen pick up the canopy shadow by position. A unit inside a shadow ellipse (MapCanopyShadows.Field) is
    /// multiplied to `brightness` (never below 0.85) with a faint tint, eased in over ~0.3 s and out over ~0.4 s. Done like View25DLighting: through the `_Color`
    /// of a property block on the FIGURE sprites only (the "Lean" / "Body" subtree; glow, additive, aura, shine, rim, trail layers are FX and keep their colour),
    /// so damage numbers, name tags, HP bars, telegraphs and skill FX are never darkened. A unit outside every shadow is not touched at all.
    /// </summary>
    public sealed class MapEntityShade : MonoBehaviour
    {
        sealed class Unit { public readonly List<SpriteRenderer> Parts = new List<SpriteRenderer>(8); public float Light, Boost; public Color LightCol = Color.white; public Color Plain = Color.white; public float Shade; public int Refresh; public bool Applied; }

        static readonly int ColorId = Shader.PropertyToID("_Color"), LocalId = Shader.PropertyToID("_LocalLight");
        readonly Dictionary<Transform, Unit> units = new Dictionary<Transform, Unit>();
        readonly List<Transform> gone = new List<Transform>();
        MapAtmosphereConfig.EntityShade cfg; Color tint = Color.white; MaterialPropertyBlock block; Camera cam;

        public static void Create(Transform parent, MapAtmosphereConfig c)
        {
            if (c.entityShade == null || MapAtmosphereDebug.LayerOff("entity-shade")) return;
            var go = new GameObject("EntityShade"); go.transform.SetParent(parent, false);
            var s = go.AddComponent<MapEntityShade>(); s.cfg = c.entityShade;
            ColorUtility.TryParseHtmlString(c.entityShade.tint, out s.tint);
        }

        void OnDestroy() { foreach (KeyValuePair<Transform, Unit> kv in units) Apply(kv.Value, Color.white); }

        void LateUpdate()
        {
            var mark = MapAtmosphereStats.Start();
            Tick();
            MapAtmosphereStats.Stop(mark);
        }

        void Tick()
        {
            EntityHarmony.Tick();   // Harmony V2.1: night response rides on the Entity Shade update, no pass of its own
            if (cam == null) cam = Camera.main;
            if (cam == null || !cam.orthographic) return;
            float h = cam.orthographicSize + 30f, w = h * cam.aspect + 30f; Vector2 c = cam.transform.position;
            HeroController hero = LocalPlayer.Hero;
            if (hero != null) Tick(hero.transform);
            var all = Monster.All; // indexed loop: foreach over the interface would box an enumerator every frame
            for (int i = 0; i < all.Count; i++)
            {
                Monster m = all[i];
                if (m != null && m.isActiveAndEnabled && Mathf.Abs(m.transform.position.x - c.x) < w && Mathf.Abs(m.transform.position.y - c.y) < h) Tick(m.transform);
            }
            gone.Clear();
            foreach (KeyValuePair<Transform, Unit> kv in units)
                if (kv.Key == null) gone.Add(kv.Key);
                else if (kv.Value.Shade <= 0.0005f && kv.Value.Light <= 0.0005f && !kv.Value.Applied && !(cfg.heroNightBoost > 0f && kv.Key.GetComponent<HeroController>() != null)) gone.Add(kv.Key);
            foreach (Transform t in gone) units.Remove(t);
        }

        void Tick(Transform t)
        {
            Unit u;
            float target = MapCanopyShadows.Field(t.position);
            bool dg = MapDungeonLights.Active; float lb = 0f;
            Color lc; float lt = dg ? MapDungeonLights.EntityLight(t.position, out lc, out lb) : MapLocalLights.TintAt(t.position, out lc);
            float boost = cfg.heroNightBoost > 0f && t.GetComponent<HeroController>() != null ? cfg.heroNightBoost * MapAtmosphere.Night : 0f;   // hero only
            float heroFloor = t.GetComponent<HeroController>() != null ? EntityHarmony.HeroFloor : 1f; if (heroFloor < 0.999f) boost = Mathf.Max(boost, 0.0011f);   // keeps the hero tracked while the night floor is below 1
            bool known = units.TryGetValue(t, out u);
            if (!known && !dg && target <= 0f && lt <= 0.0005f && boost <= 0.001f) return;                              // never touched: leave the unit alone
            if (!known) { u = new Unit(); units[t] = u; }
            float rate = target > u.Shade ? 1f / Mathf.Max(0.05f, cfg.inSec) : 1f / Mathf.Max(0.05f, cfg.outSec);
            u.Shade = Mathf.MoveTowards(u.Shade, target, rate * Time.deltaTime);
            u.Light = Mathf.MoveTowards(u.Light, dg ? Mathf.Min(lt, MapDungeonLights.TintClamp) : lt, Time.deltaTime * (dg ? 0.14f / (lt > u.Light ? MapDungeonLights.InSec : MapDungeonLights.OutSec) : 0.3f)); if (lt > 0f) u.LightCol = lc;
            u.Boost = Mathf.MoveTowards(u.Boost, dg ? Mathf.Min(lb, MapDungeonLights.BoostClamp) : 0f, Time.deltaTime * 0.3f);   // warm tint eases in / out like the shade
            if (--u.Refresh <= 0) Gather(t, u);
            float b = Mathf.Max(0.85f, Mathf.Lerp(1f, cfg.brightness, u.Shade)) * (1f + boost) * heroFloor;
            Color c = Color.Lerp(Color.white, tint, cfg.tintStrength * u.Shade) * b; c.a = 1f;
            c = c * Color.Lerp(Color.white, u.LightCol, u.Light) * (1f + Mathf.Min(0.08f, u.Light * cfg.lightBoost)); c.a = 1f;   // lightBoost: city lamps / station (+0.04..0.06, clamp +0.08)                 // warm fire-bowl tint (strength already <= 0.06)
            Color plain = Color.Lerp(Color.white, tint, cfg.tintStrength * u.Shade) * b; plain.a = 1f;   // the same colour without the local light multiply: harmony materials get the light in the shader
            plain = plain * (1f + Mathf.Min(0.08f, u.Light * cfg.lightBoost)); plain.a = 1f;
            if (dg) { Color eb = MapDungeonLights.EntityBase(t, hero: t.GetComponent<HeroController>() != null); c = c * eb * (1f + u.Boost); plain = plain * eb * (1f + u.Boost); }   // the dungeon's own brightness boost stays in both paths: the shader lift (<= +5 %) is on top of it
            bool any = dg || u.Shade > 0.0005f || u.Light > 0.0005f || boost > 0.001f;
            u.Plain = plain;
            Apply(u, any ? c : Color.white);
            u.Applied = any;
            if (MapAtmosphereStats.On && Time.frameCount % 60 == 0 && u.Shade > 0f && t.GetComponent<HeroController>() != null) Debug.Log("[atm] hero canopy shade " + u.Shade.ToString("0.00") + " -> brightness " + b.ToString("0.000"));
        }

        static void Gather(Transform root, Unit u)
        {
            u.Refresh = 30; u.Parts.Clear();
            Transform figure = root.Find("Lean") ?? root.Find("Body");
            if (figure != null) figure.GetComponentsInChildren(true, u.Parts);
            else { var own = root.GetComponent<SpriteRenderer>(); if (own != null) u.Parts.Add(own); }
            for (int i = u.Parts.Count - 1; i >= 0; i--)
            {
                Material m = u.Parts[i].sharedMaterial;
                string sh = m != null && m.shader != null ? m.shader.name : "";
                if (m == null || !m.HasProperty(ColorId) || sh.Contains("Additive") || sh.Contains("Aura") || sh.Contains("Shine") || sh.Contains("Light") || sh.Contains("Rim") || sh.Contains("Trail")) u.Parts.RemoveAt(i);
            }
        }

        void Apply(Unit u, Color c)
        {
            if (block == null) block = new MaterialPropertyBlock();
            bool local = EntityHarmony.LocalActive && MapDungeonLights.Active;
            Vector4 ll = new Vector4(u.LightCol.r, u.LightCol.g, u.LightCol.b, local ? u.Light : 0f);
            foreach (SpriteRenderer r in u.Parts)
            {
                if (r == null) continue;
                Material m = r.sharedMaterial;
                bool mine = local && m != null && m.HasProperty(LocalId);   // harmony material: plain colour + luminance-matched local light in the shader
                r.GetPropertyBlock(block); block.SetColor(ColorId, mine && c != Color.white ? u.Plain : c); block.SetVector(LocalId, mine ? ll : Vector4.zero); r.SetPropertyBlock(block);
            }
        }
    }
}
