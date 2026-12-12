using System.Collections.Generic;
using UnityEngine;

namespace ZenoniaProto
{
    /// <summary>
    /// Environment Harmony V2 (ChatGPT 12/12, docs/reference/art-direction/master-palette/palette-plus-environment-light-decision-chatgpt.txt; started as the Frost Hollow cohesion
    /// Character &amp; Monster Visual Harmony Pass): a per-biome saturation / contrast / environment-tint profile for heroes and monsters, weighted by luminance band and material.
    /// Shader based (HarmonyGrade.cginc): no sprite is repainted, nothing is blurred, alpha is untouched; combat VFX use other materials and are not affected.
    /// Materials: one per hero class x role (hair, body, face, skin, weapon, wing, plain) and one per monster id, shared by every unit of that kind (batching stays); values are
    /// re-applied on every map build. Role = material approximation without a mask (layer split of HeroLayeredView + a skin-hue test in the shader).
    /// Neutral profile (no `harmony` in the map config) = sat 1, contrast 1, tint 0, highlight 1 = the old look.
    /// </summary>
    public static class EntityHarmony
    {
        static readonly Dictionary<string, Material> heroMats = new Dictionary<string, Material>(), monster = new Dictionary<string, Material>();
        static MapAtmosphereConfig.Harmony current;
        static float nightExtra; static Color nightTint = Color.white;   // night integration (V2.1): extra tint strength + colour mixed into every profile tint
        /// <summary>Hero brightness floor of the clock (1 by day, 0.88 deep night in Frost Hollow); MapEntityShade multiplies the hero's colour by it. Player Light factor: DayNightCycle.</summary>
        public static float HeroFloor = 1f, PlayerLight = 1f;
        static float nextTick, lastKey = -1f;
        static readonly int LocalRespId = Shader.PropertyToID("_HarmLocal"), ParamsId = Shader.PropertyToID("_HarmParams"), TintId = Shader.PropertyToID("_HarmTint"), SelId = Shader.PropertyToID("_HarmSel"), Sel2Id = Shader.PropertyToID("_HarmSel2");
        static readonly string[] Classes = { "warrior", "wizard", "archer", "assassin", "cleric", "mechanic" };

        /// <summary>Hero class key ("warrior" ...) from a layered class json path; "" when none matches.</summary>
        public static string ClassKey(string classJson)
        {
            if (string.IsNullOrEmpty(classJson)) return "";
            string p = classJson.ToLowerInvariant();
            foreach (string c in Classes) if (p.Contains("/" + c + "/")) return c;
            return "";
        }

        /// <summary>Material of one hero layer role: hair, body, face (HeroRecolor shader) or skin, weapon, wing, plain (sprite shader). Same key + role = same material.</summary>
        public static Material Hero(string key, string role, Material recolorTemplate)
        {
            string k = (key ?? "") + "|" + role;
            Material m;
            if (heroMats.TryGetValue(k, out m) && m != null) return m;
            Material t = recolorTemplate != null && (role == "hair" || role == "body" || role == "face") ? recolorTemplate : FeelMaterials.SpriteFlash;
            if (t == null) return null;
            m = new Material(t) { name = t.name + " [harmony " + k + "]" };
            heroMats[k] = m; Set(m, Find(true, key ?? ""), role);
            return m;
        }

        /// <summary>Monster body material by monster id (SpriteFlash with the monster's profile).</summary>
        public static Material Monster(string id)
        {
            if (id == null) id = "";
            Material m;
            if (monster.TryGetValue(id, out m) && m != null) return m;
            Material t = FeelMaterials.SpriteFlash;
            if (t == null) return null;
            m = new Material(t) { name = t.name + " [harmony " + id + "]" };
            monster[id] = m; Set(m, Find(false, id), "monster");
            return m;
        }

        static MapAtmosphereConfig.HarmonyProfile Find(bool hero, string key)
        {
            if (current == null) return null;
            MapAtmosphereConfig.HarmonyProfile[] list = hero ? current.heroes : current.monsters;
            if (list == null) return null;
            MapAtmosphereConfig.HarmonyProfile any = null;
            foreach (MapAtmosphereConfig.HarmonyProfile p in list) { if (p == null) continue; if (p.match == key) return p; if (p.match == "*") any = p; }
            return any;
        }

        /// <summary>Tint multiplier of a material role (V2 table): skin 0.55, hair 0.80, cloth 1.00, metal / weapon 1.20, white wing feathers 1.10.</summary>
        static float RoleTint(string role)
        {
            switch (role) { case "face": case "skin": return 0.55f; case "hair": return 0.80f; case "weapon": return 1.20f; case "wing": return 1.10f; default: return 1f; }
        }

        static void Set(Material m, MapAtmosphereConfig.HarmonyProfile p, string role)
        {
            if (m == null || !m.HasProperty(ParamsId)) return;
            Color t = Color.white; if (p != null) ColorUtility.TryParseHtmlString(p.tint, out t);
            float extra = p != null && p.tintAmt > 0f ? nightExtra : 0f;
            if (extra > 0f) t = Color.Lerp(t, nightTint, extra / (p.tintAmt + extra));   // night: the tint colour drifts to the night tint and gets stronger
            bool weapon = role == "weapon" && !MapAtmosphereDebug.LayerOff("harmony-weapon");   // A/B: `--atm-off harmony-weapon` drops the weapon's own grade
            float sat = p == null ? 1f : (weapon && p.weaponSat > 0f ? p.weaponSat : (role == "wing" && p.wingSat > 0f ? p.wingSat : p.sat));
            float con = p == null ? 1f : (weapon && p.weaponCon > 0f ? p.weaponCon : p.con);
            float hi = p == null ? 1f : p.hi * (weapon && p.weaponHi > 0f ? p.weaponHi : 1f);
            m.SetVector(ParamsId, p == null ? new Vector4(1f, 1f, 0f, 0f) : new Vector4(sat, con, p.tintAmt + extra, Mathf.Approximately(hi, 1f) ? 0f : hi));
            m.SetColor(TintId, t);
            float resp = role == "face" || role == "skin" ? 0.45f : role == "hair" ? 0.80f : role == "weapon" ? 1.20f : role == "wing" ? 1.10f : role == "body" ? 0.90f : 0.90f;
            m.SetVector(LocalRespId, new Vector4(resp, role == "body" ? 0.45f : 0f, role == "face" || role == "skin" ? 1f : 0f, current != null && current.localSkinCap > 0f ? current.localSkinCap : 0f));   // Local Light V1.1 response (spec R3.1)
            float skinMul = role == "body" && p != null ? 0.55f : 0f;   // the body layer holds both cloth and skin: skin-hue pixels take the skin multiplier
            if (p != null && p.cyanSat != 1f)
            {
                m.SetVector(SelId, new Vector4(p.cyanSat, p.cyanLo / 360f, p.cyanHi / 360f, p.cyanFeather / 360f));
                m.SetVector(Sel2Id, new Vector4(p.cyanSatLo, p.cyanSatHi, RoleTint(role), skinMul));
            }
            else { m.SetVector(SelId, Vector4.zero); m.SetVector(Sel2Id, new Vector4(0f, 0f, RoleTint(role), skinMul)); }
        }

        /// <summary>Called by MapAtmosphere.Build (cfg may be null = neutral): updates every material already created, so the heroes and monsters of this map take the profile at once.</summary>
        public static void Apply(MapAtmosphereConfig cfg)
        {
            current = cfg != null && cfg.harmony != null && !MapAtmosphereDebug.LayerOff("harmony") ? Resolve(cfg.harmony) : null;
            foreach (KeyValuePair<string, Material> kv in heroMats)
            {
                int bar = kv.Key.IndexOf('|');
                Set(kv.Value, Find(true, kv.Key.Substring(0, bar)), kv.Key.Substring(bar + 1));
            }
            foreach (KeyValuePair<string, Material> kv in monster) Set(kv.Value, Find(false, kv.Key), "monster");
            nightExtra = 0f; HeroFloor = 1f; PlayerLight = 1f; lastKey = -1f; nextTick = 0f;
            if (current != null && current.night != null) ColorUtility.TryParseHtmlString(current.night.tint, out nightTint);
            Refresh();
        }

        static MapAtmosphereConfig.Harmony shared; static bool sharedTried;

        /// <summary>Shared Material Harmony (game-wide V2.1 default: class / monster grades, equipment and wing glow, night curve, ring): Resources/Data/atmosphere/material-harmony.json.</summary>
        static MapAtmosphereConfig.Harmony Shared()
        {
            if (!sharedTried)
            {
                sharedTried = true;
                TextAsset t = Resources.Load<TextAsset>("Data/atmosphere/material-harmony");
                if (t != null) { try { shared = JsonUtility.FromJson<MapAtmosphereConfig.Harmony>(t.text); } catch (System.Exception e) { Debug.LogWarning("[atm] material-harmony.json ignored: " + e.Message); } }
            }
            return shared;
        }

        static MapAtmosphereConfig.HarmonyProfile Clone(MapAtmosphereConfig.HarmonyProfile p) { return JsonUtility.FromJson<MapAtmosphereConfig.HarmonyProfile>(JsonUtility.ToJson(p)); }

        /// <summary>Biome Harmony of a map (tint + strength, optional own profiles / night / glow overrides) on top of the shared Material Harmony.</summary>
        static MapAtmosphereConfig.Harmony Resolve(MapAtmosphereConfig.Harmony map)
        {
            MapAtmosphereConfig.Harmony sh = Shared();
            var eff = new MapAtmosphereConfig.Harmony();
            eff.haloMul = map.haloMul >= 0f ? map.haloMul : (sh != null && sh.haloMul >= 0f ? sh.haloMul : 1f);
            eff.wingGlow = map.wingGlow >= 0f ? map.wingGlow : (sh != null && sh.wingGlow >= 0f ? sh.wingGlow : 1f);
            eff.ringIdleAlpha = map.ringIdleAlpha >= 0f ? map.ringIdleAlpha : (sh != null && sh.ringIdleAlpha >= 0f ? sh.ringIdleAlpha : 1f);
            eff.localSkinCap = map.localSkinCap > 0f ? map.localSkinCap : (sh != null ? sh.localSkinCap : -1f);
            eff.night = map.night ?? (sh != null ? sh.night : null);
            eff.heroes = Merge(map.heroes, sh != null ? sh.heroes : null, map.biome);
            eff.monsters = Merge(map.monsters, sh != null ? sh.monsters : null, map.biome);
            return eff;
        }

        static MapAtmosphereConfig.HarmonyProfile[] Merge(MapAtmosphereConfig.HarmonyProfile[] own, MapAtmosphereConfig.HarmonyProfile[] shr, MapAtmosphereConfig.HarmonyBiome biome)
        {
            var list = new List<MapAtmosphereConfig.HarmonyProfile>();
            if (own != null) list.AddRange(own);                       // a map-specific profile replaces the shared one of the same match
            if (shr != null)
                foreach (MapAtmosphereConfig.HarmonyProfile p in shr)
                {
                    if (p == null) continue;
                    bool overridden = false; foreach (MapAtmosphereConfig.HarmonyProfile o in list) if (o != null && o.match == p.match) overridden = true;
                    if (overridden) continue;
                    MapAtmosphereConfig.HarmonyProfile c = Clone(p);
                    if (biome != null) { c.tint = biome.tint; c.tintAmt = biome.tintAmt * c.tintMul; }
                    list.Add(c);
                }
            return list.ToArray();
        }

        static float haloBase = 1f, wingBase = 1f;

        /// <summary>Equipment glow = the map's final factor x the night factor (spec V2.1: weapon / wing glow x1 / 0.95 / 0.90 at 12 / 19 / 22-00).</summary>
        static void Refresh()
        {
            float g = current != null && current.night != null ? NightGlow : 1f;
            haloBase = current != null ? current.haloMul : 1f; wingBase = current != null ? current.wingGlow : 1f;
            Glow = haloBase * g; WingGlow = Mathf.Round(wingBase * g * 50f) / 50f;   // quantised: the wing sparkle rebuilds its gradient when this changes
            Material halo = FeelMaterials.EnhanceHalo;
            if (halo != null && halo.HasProperty("_Intensity")) halo.SetFloat("_Intensity", FeelConfig.EnhanceHaloIntensity * Glow);
        }
        static float NightGlow = 1f;

        /// <summary>Value at the clock hour from the three anchors 12:00 / 19:00 / 22:00-00:00 (dawn mirrors dusk).</summary>
        static float Three(float x, float[] a, float dflt)
        {
            if (a == null || a.Length < 3) return dflt;
            if (x >= 22f || x < 4f) return a[2];
            if (x < 6f) return Mathf.Lerp(a[2], a[1], (x - 4f) / 2f);
            if (x < 8f) return Mathf.Lerp(a[1], a[0], (x - 6f) / 2f);
            if (x < 16f) return a[0];
            if (x < 19f) return Mathf.Lerp(a[0], a[1], (x - 16f) / 3f);
            return Mathf.Lerp(a[1], a[2], (x - 19f) / 3f);
        }

        /// <summary>Every 0.25 s (MapEntityShade): night tint strength, hero floor, equipment glow and Player Light follow the clock; materials are re-set only when a value moved.</summary>
        public static void Tick()
        {
            if (current == null || current.night == null || Time.unscaledTime < nextTick) return;
            nextTick = Time.unscaledTime + 0.25f;
            IGameMap m = MapRegistry.Current;
            bool off = m == null || DayNightTime.Off || DayNightMapRules.Strength(m.Id) <= 0f;
            float h = off ? 12f : (float)DayNightTime.Hour;
            MapAtmosphereConfig.HarmonyNight n = current.night;
            float extra = Three(h, n.tintAmt, 0f), floor = Three(h, n.heroFloor, 1f), glow = Three(h, n.glow, 1f), pl = Three(h, n.playerLight, 1f);
            float key = Mathf.Round(extra * 400f) + Mathf.Round(glow * 100f) * 1000f + Mathf.Round(floor * 100f) * 1e6f + Mathf.Round(pl * 100f) * 1e9f;
            HeroFloor = floor; PlayerLight = pl;
            if (Mathf.Approximately(key, lastKey)) return;
            lastKey = key; nightExtra = extra; NightGlow = glow;
            foreach (KeyValuePair<string, Material> kv in heroMats) { int bar = kv.Key.IndexOf('|'); Set(kv.Value, Find(true, kv.Key.Substring(0, bar)), kv.Key.Substring(bar + 1)); }
            foreach (KeyValuePair<string, Material> kv in monster) Set(kv.Value, Find(false, kv.Key), "monster");
            Refresh();
        }

        /// <summary>Equipment-glow factor of the active map and clock (enhanced-item halo) and wing sparkle glow factor.</summary>
        public static float Glow = 1f, WingGlow = 1f;
        /// <summary>True on maps with a Harmony profile: the Entity Shade then sends the local source light to the shader (luminance-matched mix) instead of multiplying the colour.</summary>
        public static bool LocalActive { get { return current != null && !MapAtmosphereDebug.LayerOff("local-light"); } }   // A/B: `--atm-off local-light` = the R3 multiply tint (capped at 8 %)
        /// <summary>Player indicator ring alpha out of combat (Harmony V2.1: 0.75), 1 elsewhere.</summary>
        public static float RingIdleAlpha { get { return current != null && current.ringIdleAlpha >= 0f ? current.ringIdleAlpha : 1f; } }
    }
}
