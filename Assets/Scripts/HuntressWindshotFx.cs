using UnityEngine;
using ZenoniaProto.Rpg;

namespace ZenoniaProto
{
    /// <summary>
    /// Windveil Huntress's ranged attack "Crescent Windshot" (05/12/2026, Galecrest Frontier; each ranged monster has its own look, sprite-rules 05/12). Design by ChatGPT
    /// (Tan Pham, chat "Thiết kế map kế tiếp", docs/reference/world-design/galecrest-frontier/galecrest-frontier-design-chatgpt.txt 6.2): a thin, wide, HOLLOW crescent blade of wind,
    /// its convex edge forward and both points swept back, held square to its flight (no roll, unlike the Justicar's seal; no particle tail, unlike the cog / spore comets),
    /// turquoise #50DCC0 rim with a white #E9FFF8 cutting edge, a translucent middle; two short trails off its points. On a hit (or a wall) it bursts into a flat pressure ring
    /// and sharp air shards gone in 220 ms; out of reach it frays away. Wind-up at the bow (Charge): wind motes stream in from the two bow tips and the crescent forms.
    /// Mesh ribbons (ArcRibbonFx) + shader quads + particles, no sprite frames. Picture only: flight, hit box and damage stay MonsterProjectile's. Client / offline only.
    /// </summary>
    public sealed class HuntressWindshotFx : MonoBehaviour
    {
        const float H = 20f;                 // hero height, the design's unit
        const float Lift = 12f;              // drawn at bow / hero chest height above the ground line it flies on
        const float HalfAngle = 78f;         // crescent arc half angle: points swept back
        const float Span = 1.0f * H;         // across the flight (design 0.65 H; 0.75 H first, ChatGPT in-game review: +25-35 % to read at the play zoom)
        const float TailMs = 150f;
        static readonly float R = Span * 0.5f / Mathf.Sin(HalfAngle * Mathf.Deg2Rad);
        static readonly ClericLightLook.Pal Gale = new ClericLightLook.Pal("HuntGale", 0x50DCC0, 0xA8F2E2, 0xE9FFF8, 0x2C8F80, new Color(0.12f, 0.36f, 0.32f));
        static readonly ClericLightLook.Pal Edge = new ClericLightLook.Pal("HuntEdge", 0xBDF7EC, 0xE9FFF8, 0xFFFFFF, 0x6FCDBE, new Color(0.3f, 0.42f, 0.4f));
        static readonly ClericLightLook.Pal Deep = new ClericLightLook.Pal("HuntDeep", 0x1F6F66, 0x2F8F84, 0x56BFB0, 0x124843, new Color(0.03f, 0.1f, 0.09f)); // dark under-rim: reads on yellow grass / cream dirt

        ClericLightFx host;
        Vector2 dir, side;
        float speed, maxTravel, flown, endU = 1f;
        bool ended;
        readonly System.Collections.Generic.List<ArcRibbonFx> blade = new System.Collections.Generic.List<ArcRibbonFx>();

        static bool Ready { get { return NetMode.RendersFx && FeelConfig.FxOn && WarriorLightLook.Ready; } }

        /// <summary>True for the profile this look belongs to.</summary>
        public static bool For(MonsterRangedProfile p) { return p == MonsterRangedProfile.CrescentWindshot; }

        /// <summary>A point of the crescent (k = -1 .. 1 from one point to the other through the middle) when the blade is `at` along the flight (ground offset from the host anchor).</summary>
        Vector2 CrescentPoint(float k, float at)
        {
            float a = k * HalfAngle * Mathf.Deg2Rad;
            return dir * (at - R + R * Mathf.Cos(a)) + side * (R * Mathf.Sin(a));
        }

        /// <summary>Builds the blade on the projectile object `go` (launched from `from`, flying `angleDeg`). Null when the light toolkit is unusable (the caller falls back).</summary>
        public static HuntressWindshotFx Create(GameObject go, MonsterRangedProfile profile, Vector2 from, float angleDeg)
        {
            if (!Ready) return null;
            var s = go.AddComponent<HuntressWindshotFx>();
            float rad = angleDeg * Mathf.Deg2Rad;
            s.dir = new Vector2(Mathf.Cos(rad), Mathf.Sin(rad));
            s.side = new Vector2(-s.dir.y, s.dir.x);
            s.speed = profile.ProjectileSpeed; s.maxTravel = profile.MaxTravel;
            float flightMs = profile.MaxTravel / Mathf.Max(1f, profile.ProjectileSpeed) * 1000f;
            s.host = ClericLightFx.Create("HuntWindshot", from, null, flightMs + TailMs + 700f, 1f);
            HuntressWindshotFx self = s;
            // The blade: each half is a ribbon from its point (thin tail) to the middle (wide, hot head), drawn whole at once (1 ms sweep) and kept for the flight;
            // the path follows the shot every frame (flown). Three layers: dark under-rim, turquoise body, white cutting edge a little ahead.
            for (int half = -1; half <= 1; half += 2)
            {
                float sign = half;
                ArcRibbonFx.PathFn path = u => ArcRibbonFx.P(self.CrescentPoint(sign * (1f - u), self.flown), 1f, Lift);
                ArcRibbonFx.PathFn edgePath = u => ArcRibbonFx.P(self.CrescentPoint(sign * (1f - u) * 0.96f, self.flown + 0.04f * H), 1f, Lift);
                s.Blade(path, flightMs, 0.44f * H, Deep, 0.6f, -1);
                s.Blade(path, flightMs, 0.34f * H, Gale, 0.85f, 0);
                s.Blade(edgePath, flightMs, 0.1f * H, Edge, 1f, 1);
            }
            // Short wind trails off the two points: helix-free straight lines along the flight, swept at the shot's speed, stopping where it ends (endU).
            for (int half = -1; half <= 1; half += 2)
            {
                Vector2 tip = self.CrescentPoint(half, 0f);
                float reach = s.maxTravel;
                ArcRibbonFx.PathFn trail = u => ArcRibbonFx.P(tip + self.dir * (Mathf.Min(u, self.endU) * reach), 1f, Lift);
                ArcRibbonFx t = ArcRibbonFx.Add(s.host, trail, 0f, flightMs, TailMs, 0.07f * H, Gale, 0.7f, RibbonSort.Over, -2);
                if (t != null) t.Linear();
            }
            s.Place();
            return s;
        }

        void Blade(ArcRibbonFx.PathFn path, float flightMs, float width, ClericLightLook.Pal pal, float alpha, int order)
        {
            ArcRibbonFx r = ArcRibbonFx.Add(host, path, 0f, 1f, flightMs + 400f, width, pal, alpha, RibbonSort.Over, order);
            if (r != null) blade.Add(r);
        }

        void LateUpdate()
        {
            float dt = GameClock.Dt;
            if (dt > 0f && !ended)
            {
                flown = Mathf.Min(maxTravel, flown + speed * dt);
                // a few air wisps shed off the points (sparse: the blade must stay a clean shape, no comet tail)
                if (host != null && Random.value < dt * 10f)
                {
                    Vector2 p = host.Anchor + Flat(CrescentPoint(Random.value < 0.5f ? -1f : 1f, flown));
                    host.Emit(false, p, -dir * 10f + side * Random.Range(-4f, 4f), Random.Range(1.4f, 2f), Gale.Light, 0.16f);
                }
            }
            Place();
        }

        /// <summary>Ground offset + chest lift as a picture offset (particle form).</summary>
        static Vector2 Flat(Vector2 ground) { Vector3 p = ArcRibbonFx.P(ground, 1f, Lift); return new Vector2(p.x, p.y + p.z); }

        void Place() { }

        /// <summary>The shot ended at world `at`: pressure ring + air shards on a hit / wall, a fray when it ran out of reach. The blade goes, the point trails stop there and fade.</summary>
        public void End(MonsterShotEnd how, Vector2 at)
        {
            if (host == null || ended) return;
            ended = true;
            endU = Mathf.Clamp01(flown / Mathf.Max(1f, maxTravel));
            foreach (ArcRibbonFx r in blade) if (r != null) Destroy(r.gameObject);
            blade.Clear();
            Vector2 off = at - host.Anchor + new Vector2(0f, ClericLightFx.Deep ? 0f : Lift);
            float t = host.AgeMs, lift = ClericLightFx.Deep ? Lift : 0f;
            Vector2 world = host.Anchor + off + new Vector2(0f, lift);
            if (how == MonsterShotEnd.Expired)
            {
                for (int i = 0; i < 8; i++) // the blade frays into wisps
                    host.Emit(false, world + side * Random.Range(-0.35f, 0.35f) * H, dir * 8f + Random.insideUnitCircle * 6f, Random.Range(1.4f, 2.2f), Gale.Light, 0.22f);
                return;
            }
            // flat pressure ring (wide and low: a disc of air seen from the camera), white core flash, sharp shards, all gone by 220 ms (design)
            host.Upright(ClericLightLook.M(ClericLightLook.Band, Gale, ClericLightLook.Role.Line), ClericLightFx.Band.Over, false, t, t + 220f, 0.3f * H, 1.4f * H, 0.12f * H, 0.55f * H, 0.9f, off + new Vector2(0f, lift), 6)
                .Floor(lift).Env(0f, 120f);
            host.Upright(WarriorLightLook.Flash(Gale), ClericLightFx.Band.Over, false, t, t + 60f, 0.3f * H, 0.7f * H, 0.3f * H, 0.7f * H, 0.65f, off + new Vector2(0f, lift), 7).Floor(lift).Env(0f, 40f);
            float fwd = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg;
            MechanicLightBursts.Sparks(host, world, 10, 60f, fwd, 150f, Edge.Light, 0.2f, 3.2f);   // air shards thrown forward / sideways
            MechanicLightBursts.Sparks(host, world, 5, 40f, fwd + 180f, 120f, Gale.Light, 0.18f, 2.6f);
        }

        /// <summary>Wind-up at the Huntress's bow: starts now and ends `windupMs` later (the shot leaves at the end). `hand` = picture offset of the bow grip from her feet,
        /// `facingX` = -1 / 0 / 1 (the bow stands across the facing).</summary>
        public static ClericLightFx Charge(Vector2 feet, Vector2 hand, Vector2 forward, float windupMs)
        {
            if (!Ready) return null;
            float k = windupMs / 550f; // the design's beats were laid on a 550 ms windup
            var fx = ClericLightFx.Create("HuntCharge", feet, null, windupMs + 120f, 1f);
            Vector2 across = new Vector2(-forward.y, forward.x);
            if (across.sqrMagnitude < 0.01f) across = Vector2.up;
            across = across.normalized;
            Vector2 tipA = hand + across * 0.45f * H, tipB = hand - across * 0.45f * H; // the two bow tips (the bow is about her height: half above, half below the grip)
            if (Mathf.Abs(forward.x) > 0.5f) { tipA = hand + new Vector2(0f, 0.5f * H); tipB = hand - new Vector2(0f, 0.35f * H); }
            for (int i = 0; i < 7; i++) // 0-420 ms: wind motes stream from the bow tips to the string
                fx.At(i * 60f * k, f =>
                {
                    foreach (Vector2 tip in new[] { tipA, tipB })
                    {
                        Vector2 from = tip + Random.insideUnitCircle * 2f;
                        f.Emit(false, f.Anchor + from, (hand - from) * 5f, Random.Range(1.4f, 2.2f), Gale.Light, 0.2f);
                    }
                });
            fx.Upright(WarriorLightLook.Flash(Gale), ClericLightFx.Band.Over, false, 0f, windupMs, 0.2f * H, 0.8f * H, 0.2f * H, 0.8f * H, 0.55f, hand, 3).Env(windupMs * 0.6f, 30f)  // turquoise glow gathering on the string
              .Upright(ClericLightLook.M(ClericLightLook.Band, Gale, ClericLightLook.Role.Line), ClericLightFx.Band.Over, false, 300f * k, windupMs, 0.9f * H, 0.35f * H, 0.9f * H, 0.35f * H, 0.8f, hand, 4).Env(60f * k, 0f) // a ring of wind closing on the arrow point
              .Upright(WarriorLightLook.Flash(Edge), ClericLightFx.Band.Over, false, windupMs - 50f, windupMs + 30f, 0.2f * H, 0.5f * H, 0.2f * H, 0.5f * H, 0.9f, hand, 6).Env(0f, 40f); // white flash as it leaves
            return fx;
        }
    }
}
