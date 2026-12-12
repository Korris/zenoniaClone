using UnityEngine;

namespace ZenoniaProto
{
    /// <summary>
    /// "World Atmosphere &amp; Lighting V1" entry (11/12/2026, trial on galecrestFrontier; ChatGPT is art director, the look lives in
    /// Resources/Data/maps/atmosphere/&lt;mapId&gt;.json, see MapAtmosphereConfig). WorldBuilder.Rebuild calls Build last: no config = no-op.
    ///  - grade: the ground chunks and occluder pieces get the shader AtmosphereMapSprite (saturation / contrast), heroes, monsters, FX, UI are untouched;
    ///  - sway: occluder pieces lean their top (shader, random phase / period per piece, the base row never moves);
    ///  - layers: MapAtmosphereLayer pools (air particles, cloud shadows, shafts...) following the day / night clock through Night.
    /// Skipped in the 2.5D / 3D test views and on a headless server (no rendering).
    /// </summary>
    public static class MapAtmosphere
    {
        /// <summary>Contact-shadow alpha multiplier of the current map (GroundShadowBlobs); 1 without a config or with --no-atmosphere.</summary>
        public static float ContactAlphaMul = 1f;

        public static float PortalBeamMul = 1f, PortalNightGroundMul = 1f, NightWindMul = 1f;
        /// <summary>Contact shadow alpha multiplier right now (config x the night factor), refreshed every frame by MapWindGust.</summary>
        public static float ContactAlphaNow = 1f;
        public static Color? ContactTint;
        public static MapAtmosphereConfig.PortalProfile Portal; public static float PortalPoolMul = 1f, PlayerLightMul = 1f, PortalBeamNightMul = 1f;   // per map (config): portal pool in the day / night grade, Player Light base
        /// <summary>The grade material of the ground chunks (MapHeatHaze copies it for its local quads).</summary>
        public static Material GroundMaterial;
        /// <summary>World points light specks gather round: tree sprites and portal exits of the current map (empty = anywhere).</summary>
        public static readonly System.Collections.Generic.List<Vector2> NearAnchors = new System.Collections.Generic.List<Vector2>();

        static bool? off;
        /// <summary>`--no-atmosphere`: every atmosphere feature off (map grade, ambient profile, shadows, layers) for before / after captures.</summary>
        public static bool Disabled
        {
            get
            {
                if (off == null) off = System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "--no-atmosphere") >= 0;
                return off.Value;
            }
        }

        /// <summary>The screen grade of map `id` at `hour`: the global day / night palette, or the map's own ambient profile over it (no double darkening).</summary>
        public static DayNightGrade GradeFor(string id, double hour)
        {
            DayNightGrade g = DayNightPalette.At(hour).Scaled(DayNightMapRules.Strength(id));
            DayNightGrade own;
            return !Disabled && MapAtmosphereAmbient.TryGrade(id, hour, g, out own) ? own : g;
        }

        /// <summary>0 = day, 1 = full night on the current map (DayNightPalette.Lights, scaled by the map's day / night strength).</summary>
        public static float Night
        {
            get
            {
                IGameMap m = MapRegistry.Current;
                if (m == null || DayNightTime.Off) return 0f;
                return Mathf.Clamp01(DayNightPalette.At(DayNightTime.Hour).Scaled(DayNightMapRules.Strength(m.Id)).Lights);
            }
        }

        public static void Build(Transform mapRoot, IGameMap map)
        {
            if (!NetMode.RendersFx || View25D.Active || Map3D.Active) return;
            MapAtmosphereStats.Ensure(); // dev-only logger (--atm-stats), also for the atmosphere-OFF baseline
            MapAtmosphereConfig cfg = Disabled ? null : MapAtmosphereConfig.Load(map.Id);
            MapAtmosphereAmbient.Set(map.Id, cfg);
            EntityHarmony.Apply(cfg);
            SurfaceShadows.Set(cfg != null ? cfg.shadowSurfaces : null);
            ContactAlphaMul = cfg != null ? cfg.contactShadowAlphaMul : 1f;
            Portal = cfg != null && !MapAtmosphereDebug.PortalLegacy ? cfg.portal : null; PortalBeamNightMul = cfg != null ? cfg.portalBeamNightMul : 1f; PortalPoolMul = cfg != null ? cfg.portalPoolMul : 1f; PlayerLightMul = cfg != null ? cfg.playerLightMul : 1f;
            PortalBeamMul = cfg != null ? cfg.portalBeamMul : 1f; PortalNightGroundMul = cfg != null ? cfg.portalNightGroundMul : 1f;
            NearAnchors.Clear(); GroundMaterial = null;
            Color ct; ContactTint = cfg != null && !string.IsNullOrEmpty(cfg.contactShadowTint) && ColorUtility.TryParseHtmlString(cfg.contactShadowTint, out ct) ? ct : (Color?)null;
            NightWindMul = 1f; MapWindGust.NightGust = 1f; MapWindGust.ContactNight = 1f; ContactAlphaNow = ContactAlphaMul;
            if (cfg == null) return;
            Debug.Log("[ZenoniaProto] atmosphere on: " + map.Id + " (" + cfg.layers.Length + " layers, " + (cfg.canopyShadows != null ? cfg.canopyShadows.Length : 0) + " canopy shadows)");
            var root = new GameObject("Atmosphere").transform;
            root.SetParent(mapRoot, false);
            ApplyGrade(mapRoot, cfg, map);
            foreach (SpriteRenderer sr in mapRoot.GetComponentsInChildren<SpriteRenderer>(true))
                if (cfg.swayMatch.Length > 0 && sr.sprite != null && sr.transform.parent == mapRoot && sr.name.Contains(cfg.swayMatch)) NearAnchors.Add((Vector2)sr.transform.position + Vector2.up * 8f);
            if (cfg.nearPoints != null) for (int k = 0; k + 1 < cfg.nearPoints.Length; k += 2) NearAnchors.Add(new Vector2(cfg.nearPoints[k], GameConfig.MapH - cfg.nearPoints[k + 1]));
            foreach (PortalExit e in MapPortalExits.Of(map)) NearAnchors.Add(new Vector2(e.AnchorTx * GameConfig.TileUnits, GameConfig.MapH - e.AnchorTy * GameConfig.TileUnits));
            MapCanopyShadows.Create(root, cfg, mapRoot);
            MapHeatHaze.Create(root, cfg);
            MapCityLights.Create(root, cfg, map);
            MapDungeonLights.Create(root, cfg, mapRoot);
            MapDungeonAir.Create(root, cfg, mapRoot);
            MapDungeonSanctuary.Create(root, cfg);
            MapLocalLights.Create(root, cfg);
            MapWindGust.NightGust = cfg.nightGustMul; MapWindGust.ContactNight = cfg.contactNightMul; NightWindMul = cfg.nightWindMul;
            MapWindGust.IntervalMin = cfg.gustMin; MapWindGust.IntervalMax = cfg.gustMax; MapWindGust.DurMin = cfg.gustDurMin; MapWindGust.DurMax = cfg.gustDurMax;
            root.gameObject.AddComponent<MapWindGust>();
            MapAtmosphereStats.Ensure();
            MapEntityShade.Create(root, cfg);
            var rect = new Rect(0f, 0f, GameConfig.MapW, GameConfig.MapH);
            for (int i = 0; i < cfg.layers.Length; i++)
                if (cfg.layers[i] != null && cfg.layers[i].enabled && cfg.layers[i].count > 0 && !MapAtmosphereDebug.LayerOff(cfg.layers[i].name)) MapAtmosphereLayer.Create(root, cfg, cfg.layers[i], rect, i * 7919 + 13);
        }

        /// <summary>Swaps the ground / occluder material for the grade shader; the occluder pieces also get their sway parameters.</summary>
        static void ApplyGrade(Transform mapRoot, MapAtmosphereConfig cfg, IGameMap map)
        {
            var propNames = new System.Collections.Generic.HashSet<string>();
            foreach (MapProp p in map.Props) propNames.Add(p.Type);
            Shader sh = Resources.Load<Shader>("Shaders/AtmosphereMapSprite");
            if (sh == null || !sh.isSupported) { Debug.LogWarning("[ZenoniaProto] AtmosphereMapSprite shader missing: no map grade / sway"); return; }
            var ground = new Material(sh) { name = "AtmosphereGround" };
            float cw = GameConfig.MapW / Mathf.Max(1, map.GroundChunkCols), ch = GameConfig.MapH / Mathf.Max(1, map.GroundChunkRows);
            ground.SetVector("_UvPerUnit", new Vector4(1f / cw, 1f / ch, 0f, 0f)); // heat haze: map UV per world unit (all chunks are the same size)
            var occ = new Material(sh) { name = "AtmosphereOccluders" };
            GroundMaterial = ground;
            foreach (Material m in new[] { ground, occ })
            {
                m.SetFloat("_Saturation", cfg.grade.saturation); m.SetFloat("_Contrast", cfg.grade.contrast); m.SetFloat("_Pivot", cfg.grade.pivot);
                m.SetFloat("_Exposure", Mathf.Pow(2f, cfg.grade.exposureEv)); m.SetFloat("_HiComp", cfg.grade.highlightCompress);
                m.SetFloat("_YellowSat", cfg.grade.yellowSat); m.SetFloat("_GreenSat", cfg.grade.greenSat);
                m.SetFloat("_OrangeSat", cfg.grade.orangeSat); m.SetFloat("_RedSat", cfg.grade.redSat); m.SetFloat("_BlueSat", cfg.grade.blueSat); m.SetFloat("_CyanSat", cfg.grade.cyanSat);
            }
            if (cfg.dungeon != null)   // Rootburrow_IndoorAmbient: brightness x tint on the map art only, entities / FX / HUD untouched
            {
                Color at; ColorUtility.TryParseHtmlString(cfg.dungeon.ambTint, out at);
                Color am = Color.Lerp(Color.white, at, cfg.dungeon.ambStrength) * cfg.dungeon.ambBrightness * MapAtmosphereDebug.AmbientMul; am.a = 1f;
                ground.SetColor("_Ambient", am); occ.SetColor("_Ambient", am);
            }
            float amp = Mathf.Tan(cfg.sway.degrees * Mathf.Deg2Rad);
            occ.SetFloat("_SwayAmp", amp); occ.SetFloat("_SwayStart", cfg.sway.startFrac);
            var owner = mapRoot.gameObject.AddComponent<MaterialOwner>(); // destroys the instances with the map
            owner.Mats = new[] { ground, occ };
            var rng = new System.Random(map5(mapRoot.name));
            foreach (SpriteRenderer sr in mapRoot.GetComponentsInChildren<SpriteRenderer>(true))
            {
                if (sr.sprite == null) continue;
                bool tree = cfg.swayMatch.Length > 0 && sr.name.Contains(cfg.swayMatch) && sr.transform.parent == mapRoot;
                if (sr.name.StartsWith("Ground", System.StringComparison.Ordinal)) sr.sharedMaterial = ground;
                else if (sr.transform.parent == mapRoot && !tree && propNames.Contains(sr.name)) sr.sharedMaterial = ground; // other props: same grade, no sway
                else if (tree || sr.name.StartsWith("Occ_", System.StringComparison.Ordinal))
                {
                    sr.sharedMaterial = occ;
                    if (amp <= 0f) continue;
                    var mpb = new MaterialPropertyBlock();
                    sr.GetPropertyBlock(mpb);
                    mpb.SetFloat("_SwayH", sr.sprite.bounds.size.y);
                    mpb.SetFloat("_SwayPhase", (float)rng.NextDouble() * 6.2832f);
                    mpb.SetFloat("_SwayPeriod", Mathf.Lerp(cfg.sway.periodMin, cfg.sway.periodMax, (float)rng.NextDouble()));
                    sr.SetPropertyBlock(mpb);
                }
            }
        }

        static int map5(string s) { int h = 17; foreach (char c in s) h = h * 31 + c; return h; }

        sealed class MaterialOwner : MonoBehaviour
        {
            public Material[] Mats;
            void OnDestroy() { if (Mats != null) foreach (Material m in Mats) if (m != null) Destroy(m); }
        }
    }
}
