using UnityEngine;

namespace ZenoniaProto
{
    /// <summary>Orthographic follow camera: smooth-damped, clamped to the map, with trauma-based screen shake (camera offset only).</summary>
    [RequireComponent(typeof(Camera))]
    public partial class CameraFollow : MonoBehaviour
    {
        const float SmoothTime = 0.09f;
        /// <summary>RO3 2.5D maps follow a little softer (camera loop round 1, ChatGPT: SmoothDamp 0.12 s).</summary>
        static float FollowTime { get { return View25D.Active && View25D.Profile.Ro3Look ? 0.12f : SmoothTime; } }
        static float trauma, punch, punchDecay = PunchDecayPerSecond;
        const float PunchZoom = 0.09f, PunchDecayPerSecond = 2.2f; // ultimate slam: orthographic size shrinks up to 9% then eases back
        float baseSize;

        public Transform Target;
        public float TargetYOffset = 10f; // aim at the torso, not the feet
        Camera cam;
        Vector2 velocity;
        Vector2 pos;

        /// <summary>Adds shake trauma (0..1, clamped). Offset grows with trauma squared and decays linearly. No-op when effects are off.</summary>
        public static void AddTrauma(float amount)
        {
            if (!NetMode.RendersFx) return; // headless server: no cosmetics
            if (!FeelConfig.FxOn) return;
            trauma = Mathf.Min(1f, trauma + amount);
        }

        /// <summary>Camera punch-in (0..1): a quick zoom pulse that eases back, for ultimate impacts. No-op when effects are off.</summary>
        public static void Punch(float amount)
        {
            if (!NetMode.RendersFx) return; // headless server: no cosmetics
            if (!FeelConfig.FxOn) return;
            punchDecay = PunchDecayPerSecond;
            punch = Mathf.Min(1f, punch + amount);
        }

        /// <summary>Punch-in by a wanted zoom fraction (0.05 = view shrinks 5 %) that eases back over `ms` (skill choreography). Capped at the ultimate punch (9 %).</summary>
        public static void ZoomPulse(float zoomFraction, float ms)
        {
            if (!NetMode.RendersFx || !FeelConfig.FxOn || zoomFraction <= 0f) return;
            punch = Mathf.Max(punch, Mathf.Min(1f, Mathf.Sqrt(zoomFraction / PunchZoom)));
            punchDecay = punch / Mathf.Max(0.05f, ms / 1000f);
        }

        // Skills call these instead of AddTrauma / Punch / ZoomPulse: no screen shake or zoom jolt while casting (user decision 2026-11-03,
        // skills are spammed now). Combo hits, getting hurt and boss deaths still shake. Flip FeelConfig.SkillCameraShake to bring it back.
        public static void SkillShake(float amount) { if (FeelConfig.SkillCameraShake) AddTrauma(amount); }
        public static void SkillPunch(float amount) { if (FeelConfig.SkillCameraShake) Punch(amount); }
        public static void SkillZoomPulse(float zoomFraction, float ms) { if (FeelConfig.SkillCameraShake) ZoomPulse(zoomFraction, ms); }

        static float kickPx, kickLeft, kickTotal;
        static bool kickDown; // KickDown: the picture jolts straight DOWN and eases back (ease-out cubic), no noise direction

        /// <summary>Short, exact screen kick: `px` screen pixels (at 720p) easing to 0 over `ms` (Warrior own slash 22/11: 1.8-2.2 px, 75-85 ms).
        /// Separate from the trauma model, whose small values were invisible. No-op when effects are off.</summary>
        public static void Kick(float px, float ms)
        {
            if (!NetMode.RendersFx || !FeelConfig.FxOn || px <= 0f || ms <= 0f) return;
            kickPx = Mathf.Max(kickLeft > 0f ? kickPx * (kickLeft / kickTotal) : 0f, px);
            kickTotal = kickLeft = ms / 1000f;
            kickDown = false;
        }

        /// <summary>A slam kick (Frost Barrage v4, ChatGPT 10/12/2026): the picture jolts DOWN `px` 720p pixels on the impact frame and eases back
        /// over `ms` (ease-out cubic), no sideways noise, nothing before the impact. Overlapping kicks keep the larger remaining one, capped at 7 px.</summary>
        public static void KickDown(float px, float ms)
        {
            if (!NetMode.RendersFx || !FeelConfig.FxOn || px <= 0f || ms <= 0f) return;
            float left = kickLeft > 0f ? kickPx * (kickDown ? Mathf.Pow(kickLeft / kickTotal, 3f) : kickLeft / kickTotal) : 0f;
            kickPx = Mathf.Min(7f, Mathf.Max(left, px));
            kickTotal = kickLeft = ms / 1000f;
            kickDown = true;
        }


        /// <summary>World units per 720p screen pixel at the follow target (ortho: view height; 2.5D perspective: at the target's distance).</summary>
        float UnitsPerPx()
        {
            if (cam.orthographic) return cam.orthographicSize * 2f / 720f;
            float d = Target != null ? Vector3.Distance(cam.transform.position, Target.position) : 30f;
            return 2f * d * Mathf.Tan(cam.fieldOfView * 0.5f * Mathf.Deg2Rad) / 720f;
        }

        public static void ResetState() { trauma = 0f; punch = 0f; punchDecay = PunchDecayPerSecond; kickLeft = 0f; kickDown = false; dirLeft = 0f; rumbleLeft = 0f; }

        public void Configure()
        {
            cam = GetComponent<Camera>();
            cam.orthographic = true;
            cam.orthographicSize = baseSize = FitToMap(DevStartConfig.CameraViewHeight() * 0.5f * CameraWheelZoom.Current, cam.aspect); // dev-start.json zoom; PC wheel zoom (1 elsewhere)
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.06f, 0.09f, 0.13f);
            cam.nearClipPlane = 0.1f;
            cam.farClipPlane = 50f;
            if (View25D.Active) View25DCamera.Configure(cam); // 2.5D map (View25D.Maps): tilted perspective view
            else if (!cam.orthographic) View25DCamera.Restore(cam);
            if (Target != null) { pos = Clamp(TargetPos()); velocity = Vector2.zero; Apply(pos); }
        }

        const float BossFrameNear = 140f, BossFrameFar = 260f; // hero-to-boss distance: full framing bias inside Near, none beyond Far
        const float BossFrameShare = 0.5f;                     // aim halfway between the hero and the middle of the boss's painted body

        Vector2 TargetPos()
        {
            // 2.5D profile with a look-at height (RO3 Feel): screen centre on the hero's chest instead of a ground point north of the feet
            // (turned with the player's camera yaw: the offset runs up the screen, View25D.LookAtGroundOffsetVec)
            Vector2 offset = cam != null && !cam.orthographic && View25D.LookAtGroundOffset > 0f ? View25D.LookAtGroundOffsetVec : new Vector2(0f, TargetYOffset);
            var aim = (Vector2)Target.position + offset;
            return aim + BossFraming(aim);
        }

        /// <summary>Near a live Wanted Boss the camera leans toward the middle of its painted body (5x a hero), so the whole boss and the ring of
        /// heroes around it fit on screen instead of the boss's head running off the top. Fades with distance; the hero always stays inside the
        /// middle 60 % of the view.</summary>
        Vector2 BossFraming(Vector2 aim)
        {
            Monster boss = Zone.Main != null ? Zone.Main.Wanted : null;
            if (boss == null || boss.IsDying || cam == null) return Vector2.zero;
            Vector2 mid = boss.Feet + new Vector2(0f, boss.DrawnHeight * 0.5f);
            float d = Vector2.Distance(boss.Feet, (Vector2)Target.position);
            float w = 1f - Mathf.Clamp01((d - BossFrameNear) / (BossFrameFar - BossFrameNear));
            if (w <= 0f) return Vector2.zero;
            Vector2 shift = (mid - aim) * (BossFrameShare * w);
            float halfH = cam.orthographicSize * 0.6f, halfW = halfH * cam.aspect;
            return new Vector2(Mathf.Clamp(shift.x, -halfW, halfW), Mathf.Clamp(shift.y, -halfH, halfH));
        }

        /// <summary>Largest orthographic half-height that keeps the view inside the current map (the wide default view on a small map such as
        /// Thornheart Chamber 24x16, or a narrow window): no empty void around the map.</summary>
        public static float FitToMap(float halfHeight, float aspect)
        {
            return Mathf.Min(halfHeight, MapFitHalf(aspect));
        }

        /// <summary>Widest half-height that still stays inside the map (no cap at the default view; infinite on RO3 2.5D maps, the forest border fills it).</summary>
        public static float MapFitHalf(float aspect)
        {
            if (View25D.Active && View25D.Profile.Ro3Look) return float.MaxValue;
            // Sunshore Beach 1 / 2 (13/12/2026, user after the split: "sao không zoom được nữa"; Beach 2 is 54 tiles wide): zoom out to the normal maximum,
            // the view is centred once wider than the map (Clamp) and SunshoreOutskirts draws the neighbour / mirrored ground past the left and right edges
            if (SunshoreBeachMap.Is(MapRegistry.Current)) return float.MaxValue;
            // Sweet Citadel 2 (15/12/2026, user: "ko zoom out đc map 2"; 48 tiles wide): same, SweetCitadel2Outskirts fills the sides
            if (SweetCitadel2Map.Is(MapRegistry.Current)) return float.MaxValue;
            // Christmas Harbor (18/12/2026, user: "zoom out"; 36x24 tiles stopped the wheel at ~1.5x): ChristmasHarborOutskirts fills all sides
            if (MapRegistry.Current is ChristmasHarbor3Map) return ChristmasHarbor3Map.OverviewHalf(aspect);
            if (MapRegistry.Current is ChristmasHarbor2Map) return ChristmasHarbor2Map.OverviewHalf(aspect);
            if (ChristmasHarborOutskirts.Is(MapRegistry.Current)) return float.MaxValue;
            return Mathf.Min(GameConfig.MapH * 0.5f, GameConfig.MapW * 0.5f / Mathf.Max(0.01f, aspect));
        }

        Vector2 Clamp(Vector2 p)
        {
            if (!cam.orthographic) return View25DCamera.Clamp(cam, p);
            float halfH = cam.orthographicSize;
            float halfW = halfH * cam.aspect;
            p.x = GameConfig.MapW <= halfW * 2f ? GameConfig.MapW * 0.5f : Mathf.Clamp(p.x, halfW, GameConfig.MapW - halfW);
            p.y = GameConfig.MapH <= halfH * 2f ? GameConfig.MapH * 0.5f : Mathf.Clamp(p.y, halfH, GameConfig.MapH - halfH);
            return p;
        }

        void Apply(Vector2 p)
        {
            if (!cam.orthographic) { View25DCamera.Place(cam, p); return; }
            transform.position = new Vector3(p.x, p.y, -10f);
        }

        void LateUpdate()
        {
            if (Target == null || cam == null) return;
            float dt = Time.deltaTime;
            if (punch > 0f)
            {
                punch = Mathf.Max(0f, punch - punchDecay * dt);
                cam.orthographicSize = baseSize * (1f - PunchZoom * punch * punch);
            }
            else cam.orthographicSize = baseSize = FitToMap(cam.orthographicSize, cam.aspect); // adopt any external zoom change while idle, never wider than the map
            Vector2 goal = Clamp(TargetPos());
            pos = Vector2.SmoothDamp(pos, goal, ref velocity, FollowTime, Mathf.Infinity, dt);
            Vector2 shown = pos;
            if (trauma > 0f)
            {
                trauma = Mathf.Max(0f, trauma - FeelConfig.TraumaDecayPerSecond * dt);
                float t = Time.unscaledTime * FeelConfig.ShakeFrequency;
                var noise = new Vector2(Mathf.PerlinNoise(t, 0.37f) * 2f - 1f, Mathf.PerlinNoise(7.91f, t) * 2f - 1f);
                shown += noise * (trauma * trauma * FeelConfig.MaxShakeUnits);
            }
            Vector2 impulse = Vector2.zero; // camera offset in 720p px (camera up = the picture jolts down)
            if (kickLeft > 0f)
            {
                kickLeft = Mathf.Max(0f, kickLeft - dt);
                float t = Time.unscaledTime * FeelConfig.ShakeFrequency * 1.6f, k = kickLeft / kickTotal;
                var n = new Vector2(Mathf.PerlinNoise(t, 3.1f) * 2f - 1f, Mathf.PerlinNoise(5.3f, t) * 2f - 1f);
                if (n.sqrMagnitude > 1e-4f) n.Normalize(); // full amplitude every frame, direction from the noise
                if (kickDown) impulse += new Vector2(0f, kickPx * k * k * k);
                else impulse += n * (kickPx * k);
            }
            float udt = Time.unscaledDeltaTime;
            if (dirLeft > 0f)
            {
                dirLeft = Mathf.Max(0f, dirLeft - udt);
                impulse -= dirKick * DirAmount();                      // camera moves against the wanted picture motion
            }
            if (rumbleLeft > 0f)
            {
                rumbleLeft = Mathf.Max(0f, rumbleLeft - udt);
                float t = Time.unscaledTime * 24f;
                var n = new Vector2(Mathf.PerlinNoise(t, 11.7f) * 2f - 1f, Mathf.PerlinNoise(13.9f, t) * 2f - 1f);
                impulse += n * (rumblePx * Sq(rumbleLeft / rumbleTotal));
            }
            if (impulse.sqrMagnitude > 0f) shown += Vector2.ClampMagnitude(impulse, MaxImpulsePx) * UnitsPerPx();
            Apply(shown);
        }
    }
}
