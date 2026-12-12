using System.Collections.Generic;
using UnityEngine;

namespace ZenoniaProto
{
    /// <summary>
    /// Day / night cycle on screen (07/12/2026): a screen grade (Shaders/DayNightGrade) added to the gameplay camera after BloomEffect, so the
    /// overlay HUD, IMGUI name tags and windows are drawn later and never darken. The hour comes from DayNightTime (shared UTC clock), the
    /// colours from DayNightPalette, the per-map strength from DayNightMapRules (dungeons none, lava milder with its glow kept).
    /// At night soft light pools stand round the local hero and every portal light. Ctrl+F7 / Ctrl+Shift+F7: test clock (DayNightTime).
    /// </summary>
    [RequireComponent(typeof(Camera))]
    public class DayNightCycle : MonoBehaviour
    {
        const int MaxLights = 8;
        const float HeroLightRadius = 58f * 1.10f, HeroLightLift = 14f, PortalLightRadius = 44f;
        static readonly Color PoolColor = new Color(1f, 0.886f, 0.741f, 1f); // #FFE2BD (Player Light V1.1, 12/12)
        const float HeroLightBase = 0.65f, HeroLightNearMul = 0.45f;   // Player Light V1.1: x0.65 of the old strength, x0.45 more next to any local light source (campfire, fire bowls, lamps)

        static readonly int TintId = Shader.PropertyToID("_Tint"), LiftId = Shader.PropertyToID("_Lift"), SatId = Shader.PropertyToID("_Saturation"),
            LightAmountId = Shader.PropertyToID("_LightAmount"), WarmKeepId = Shader.PropertyToID("_WarmKeep"), AspectId = Shader.PropertyToID("_Aspect"),
            LightsId = Shader.PropertyToID("_Lights"), LightCountId = Shader.PropertyToID("_LightCount"), LightColorId = Shader.PropertyToID("_LightColor");

        Camera cam;
        Material mat;
        DayNightGrade grade = DayNightGrade.Neutral;
        float warmKeep;
        readonly Vector4[] lights = new Vector4[MaxLights];
        int lightCount;
        IGameMap portalsOf;
        readonly List<Vector2> portalSpots = new List<Vector2>();
        float labelUntil, heroLightMul = 0.65f;

        /// <summary>Hour on screen now (captures and logs).</summary>
        public static double CurrentHour { get { return DayNightTime.Hour; } }

        public static void Attach(Camera camera)
        {
            if (camera == null || DayNightTime.Off) return;
            if (camera.GetComponent<DayNightCycle>() == null) camera.gameObject.AddComponent<DayNightCycle>();
        }

        void OnEnable()
        {
            cam = GetComponent<Camera>();
            if (mat != null) return;
            Shader s = Resources.Load<Shader>("Shaders/DayNightGrade");
            if (s == null || !s.isSupported) { Debug.LogWarning("[ZenoniaProto] DayNightGrade shader missing: no day / night"); enabled = false; return; }
            mat = new Material(s) { hideFlags = HideFlags.HideAndDontSave };
        }

        void OnDestroy() { if (mat != null) Destroy(mat); }

        void Update()
        {
            HandleKeys();
            IGameMap map = MapRegistry.Current;
            string id = map != null ? map.Id : "";
            grade = MapAtmosphere.GradeFor(id, DayNightTime.Hour);
            warmKeep = DayNightMapRules.WarmGlowKeep(id);
            GatherLights(map);
        }

        void HandleKeys()
        {
            if (ReleaseBuild.IsRelease || !Input.GetKeyDown(KeyCode.F7)) return;
            bool ctrl = Input.GetKey(KeyCode.LeftControl) || Input.GetKey(KeyCode.RightControl);
            if (!ctrl) return; // plain F7 is the touch-controls toggle
            bool shift = Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift);
            if (shift) DayNightTime.ResetToShared(); else DayNightTime.Nudge(1.0);
            labelUntil = Time.realtimeSinceStartup + 2.5f;
            Debug.Log("[ZenoniaProto] day/night " + DayNightClock.Format(DayNightTime.Hour) + " (" + DayNightPalette.PhaseName(DayNightTime.Hour) + ")");
        }

        void OnGUI()
        {
            if (Time.realtimeSinceStartup > labelUntil) return;
            double h = DayNightTime.Hour;
            GUI.Label(new Rect(Screen.width * 0.5f - 90f, 120f, 180f, 24f), "Time " + DayNightClock.Format(h) + "  " + DayNightPalette.PhaseName(h));
        }

        /// <summary>Viewport-space light pools: the local hero (chest height) and each portal light of the map on screen.</summary>
        void GatherLights(IGameMap map)
        {
            lightCount = 0;
            if (grade.Lights <= 0.01f || cam == null) return;
            HeroController hero = LocalPlayer.Hero;
            if (hero != null && !hero.IsDead && !MapAtmosphereDebug.NoPlayerLight)
            {
                float baseMul = HeroLightBase * MapAtmosphere.PlayerLightMul * EntityHarmony.PlayerLight;
                float want = baseMul * Mathf.Lerp(1f, HeroLightNearMul, MapLocalLights.NearLightProximity(hero.transform.position));   // beside a local light the hero's own pool gives way
                float range = baseMul * (1f - HeroLightNearMul);
                heroLightMul = Mathf.MoveTowards(heroLightMul, want, range * Time.deltaTime / (want < heroLightMul ? 0.65f : 0.80f));   // 0.65 s in, 0.8 s out
                AddLight(View25D.Above(hero.transform.position.x, hero.transform.position.y, HeroLightLift), HeroLightRadius, heroLightMul);
            }
            if (map != portalsOf) CachePortals(map);
            foreach (Vector2 p in portalSpots) AddLight(new Vector3(p.x, p.y, 0f), PortalLightRadius, 0.85f * (MapAtmosphere.Portal != null ? Mathf.Lerp(MapAtmosphere.Portal.poolDay, MapAtmosphere.Portal.poolNight, MapAtmosphere.Night) : Mathf.Lerp(1f, MapAtmosphere.PortalPoolMul, MapAtmosphere.Night)));
        }

        void AddLight(Vector3 world, float radius, float strength)
        {
            if (lightCount >= MaxLights) return;
            Vector3 v = cam.WorldToViewportPoint(world);
            if (v.z <= 0f) return;
            float r = Mathf.Abs(cam.WorldToViewportPoint(world + cam.transform.up * radius).y - v.y);
            if (v.x < -r * 2f || v.x > 1f + r * 2f || v.y < -r || v.y > 1f + r) return; // off screen
            lights[lightCount++] = new Vector4(v.x, v.y, r, strength);
        }

        void CachePortals(IGameMap map)
        {
            portalsOf = map;
            portalSpots.Clear();
            if (map == null) return;
            foreach (PortalExit e in MapPortalExits.Of(map))
                portalSpots.Add(new Vector2(e.AnchorTx * GameConfig.TileUnits, GameConfig.MapH - e.AnchorTy * GameConfig.TileUnits));
        }

        void OnRenderImage(RenderTexture src, RenderTexture dst)
        {
            if (mat == null || IsNeutral(grade)) { Graphics.Blit(src, dst); return; }
            float b = grade.Brightness;
            mat.SetVector(TintId, new Vector4(grade.R * b, grade.G * b, grade.B * b, 1f));
            mat.SetVector(LiftId, new Vector4(grade.Lift * 0.6f, grade.Lift * 0.75f, grade.Lift, 0f)); // a cool lift: the darks go blue, not grey
            mat.SetFloat(SatId, grade.Saturation);
            mat.SetFloat(LightAmountId, grade.Lights);
            mat.SetFloat(WarmKeepId, warmKeep);
            mat.SetFloat(AspectId, (float)src.width / Mathf.Max(1, src.height));
            mat.SetVectorArray(LightsId, lights);
            mat.SetInt(LightCountId, lightCount);
            mat.SetColor(LightColorId, PoolColor);
            Graphics.Blit(src, dst, mat);
        }

        static bool IsNeutral(DayNightGrade g)
        {
            return Mathf.Abs(g.R - 1f) + Mathf.Abs(g.G - 1f) + Mathf.Abs(g.B - 1f) + Mathf.Abs(g.Brightness - 1f) + Mathf.Abs(g.Saturation - 1f) + g.Lift < 0.004f;
        }
    }
}
