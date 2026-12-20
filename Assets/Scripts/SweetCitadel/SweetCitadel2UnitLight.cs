using System.Collections.Generic;
using UnityEngine;

namespace ZenoniaProto
{
    /// <summary>
    /// Sweet Citadel 2 V6.5 (user 16/12: "standing in the sun or in the shade the hero looks the same"): units react to the map's low-frequency light map.
    /// The light map factor at each unit's feet (hero incl. the layered Astral Kin figure, monsters, NPCs, pets) becomes a small per-renderer _Color set
    /// through a MaterialPropertyBlock (never a shared material, no global shader variable): shade about -10..-13 % with a touch of cool violet, sun
    /// +6..+9 % warm cream, accent spots +10..+13 % (lead 16/12); eased over ~0.3 s. Every touched renderer is set back to white when the map is left (ResetAll).
    /// </summary>
    public sealed class SweetCitadel2UnitLight
    {
        sealed class Unit { public Transform Root; public SpriteRenderer[] Rs; public float F = 1f, Sea, Shade; public bool Hero; }
        readonly SweetCitadel2LightMap light;
        readonly Dictionary<int, Unit> units = new Dictionary<int, Unit>();
        readonly HashSet<SpriteRenderer> touched = new HashSet<SpriteRenderer>();
        static MaterialPropertyBlock block;
        static readonly int ColorId = Shader.PropertyToID("_Color");
        static readonly int OriginalPaintId = Shader.PropertyToID("_SunshoreOriginalPaint");
        float rescan, logAt;

        readonly WorldLightPreset pr;
        public SweetCitadel2UnitLight(SweetCitadel2LightMap light, WorldLightPreset pr) { this.light = light; this.pr = pr; }

        public void Tick(float dt, Vector2 cam, float halfW, float halfH)
        {
            if (light == null) return;
            if ((rescan -= dt) <= 0f) { rescan = 0.5f; Rescan(); }
            float k = 1f - Mathf.Exp(-dt / 0.35f);   // 0.25-0.45 s, no pop
            foreach (Unit u in units.Values)
            {
                if (u.Root == null) continue;
                Vector3 p = u.Root.position;
                if (Mathf.Abs(p.x - cam.x) > halfW + 40f || Mathf.Abs(p.y - cam.y) > halfH + 40f) continue;
                float f = light.At(p), target = f < 1f ? 1f + (f - 1f) * pr.ShadeGain : Mathf.Min(pr.MaxBoost, 1f + (f - 1f) * pr.SunGain);   // V6.6: deep shade -10 %, light shade -5 %, sun +6 %, accent +9 %
                u.F = Mathf.Lerp(u.F, target, k);
                Color c = u.F >= 1f ? new Color(u.F * 1.015f, u.F, u.F * 0.965f, 1f) : new Color(u.F * 0.99f, u.F * 0.985f, u.F * 1.02f, 1f);
                bool originalPaint = pr == WorldLightPreset.Sunshore && VisualPresetManager.SharpLight;
                if (originalPaint)
                {
                    // Keep the terrain light map and cast shadows independent of F7 sprites.
                    c = Color.white;
                    u.Shade = u.Sea = 0f;
                }
                else if (pr == WorldLightPreset.Sunshore && VisualPresetManager.AnimeLight)
                {
                    // Keep local contrast independent of the ground light map and palm shade.
                    u.Shade = 0f;
                    u.Sea = Mathf.Lerp(u.Sea, VisualPresetManager.SeaLight(p), k);
                    c = Color.Lerp(new Color(1.044f, 1.019f, 1f), new Color(1f, 1.035f, 1.067f), u.Sea);
                    if (u.Hero) c *= new Color(1.095f, 1.087f, 1.073f);
                    else
                    {
                        float sun=VisualPresetManager.Sunlight(p,Time.time);
                        c *= Color.Lerp(new Color(.94f,.945f,.98f),new Color(1f,.99f,.96f),sun);
                    }
                }
                else if (pr == WorldLightPreset.Sunshore)
                {
                    float v = Mathf.Clamp(u.F, .84f, 1.1f);
                    if (VisualPresetManager.SoftWorld)
                        v = Mathf.Lerp(v, 1f, .32f) + .065f * (VisualPresetManager.Sunlight(p, Time.time) - .4f);
                    Color tint = v >= 1f ? new Color(1.02f, 1f, .95f) : new Color(.99f, .98f, 1.02f);
                    c = Color.Lerp(Color.white, tint, Mathf.Abs(v - 1f) * 6f) * v;
                    if (VisualPresetManager.SoftWorld)
                    {
                        u.Sea = Mathf.Lerp(u.Sea, VisualPresetManager.SeaLight(p), k);
                        c *= Color.Lerp(new Color(1.026f, 1.009f, .986f), new Color(.966f, 1.032f, 1.085f), u.Sea);
                        if (u.Hero) c *= 1.055f;
                        u.Shade = Mathf.Lerp(u.Shade, VisualPresetManager.Foliage.ShadeAt(p), 1f - Mathf.Exp(-dt * 13f));
                        c *= Color.Lerp(Color.white, SunshoreFoliage.ShadowTint, u.Shade);
                    }
                    else u.Shade = 0f;
                    c.a = 1f;
                }
                foreach (SpriteRenderer r in u.Rs) if (r != null) Set(r, c, originalPaint);
                if (logAt <= Time.time && u.Root.name.StartsWith("AstralKinHero_", System.StringComparison.Ordinal)) { logAt = Time.time + 2f; Debug.Log("[ZenoniaProto] SC2 unit light: hero map factor " + f.ToString("F3") + " applied " + u.F.ToString("F3")); }
            }
        }

        void Set(SpriteRenderer r, Color c, bool originalPaint = false)
        {
            if (block == null) block = new MaterialPropertyBlock();
            r.GetPropertyBlock(block);
            block.SetColor(ColorId, c);
            block.SetFloat(OriginalPaintId, originalPaint ? 1f : 0f);
            r.SetPropertyBlock(block);
            touched.Add(r);
        }

        /// <summary>Hero (classic renderer and the Astral Kin figure root), monsters, NPCs and pets on the map; their sprite layers are re-read every 0.5 s.</summary>
        void Rescan()
        {
            var seen = new HashSet<int>();
            void Take(Transform t, bool skipShadow = true)
            {
                if (t == null) return;
                int id = t.GetInstanceID();
                seen.Add(id);
                Unit u;
                if (!units.TryGetValue(id, out u))
                {
                    u = new Unit { Root = t, Hero = t.GetComponent<HeroController>() != null ||
                        t.name.StartsWith("AstralKinHero_", System.StringComparison.Ordinal) };
                    units[id] = u;
                }
                var list = new List<SpriteRenderer>();
                foreach (SpriteRenderer r in t.GetComponentsInChildren<SpriteRenderer>(true))
                    if (!(skipShadow && (r.name == "Shadow" || r.name == "Contact" || r.name.StartsWith("Bar", System.StringComparison.Ordinal)))) list.Add(r);
                u.Rs = list.ToArray();
            }
            foreach (Monster m in Object.FindObjectsByType<Monster>(FindObjectsSortMode.None)) Take(m.transform);
            foreach (HeroController h in Object.FindObjectsByType<HeroController>(FindObjectsSortMode.None)) Take(h.transform);
            foreach (TownNpc n in Object.FindObjectsByType<TownNpc>(FindObjectsSortMode.None)) Take(n.transform);
            foreach (HeroPet p in Object.FindObjectsByType<HeroPet>(FindObjectsSortMode.None)) Take(p.transform);
            foreach (GameObject g in UnityEngine.SceneManagement.SceneManager.GetActiveScene().GetRootGameObjects())
                if (g.name.StartsWith("AstralKinHero_", System.StringComparison.Ordinal)) Take(g.transform);   // the layered lion figure (all layers)
            var gone = new List<int>();
            foreach (int id in units.Keys) if (!seen.Contains(id)) gone.Add(id);
            foreach (int id in gone) units.Remove(id);
        }

        /// <summary>Every renderer this map touched goes back to white (map left / ambience destroyed).</summary>
        public void ResetAll()
        {
            var list = new List<SpriteRenderer>(touched);
            touched.Clear();
            foreach (SpriteRenderer r in list) if (r != null) Set(r, Color.white);
            touched.Clear();
            units.Clear();
        }
    }
}
