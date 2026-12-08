using UnityEngine;
using ZenoniaProto.Rpg;

namespace ZenoniaProto
{
    /// <summary>
    /// The two ranged attacks of Celestial Archery Grounds (05/12/2026, Sagittarius dungeon; each ranged monster has its own look, sprite-rules 05/12). Design by ChatGPT (pham tan,
    /// chat "Thiết kế dungeon Sagittarius", docs/reference/world-design/celestial-archery-grounds/celestial-archery-grounds-design-chatgpt.txt), after seeing every ranged shot in the game:
    ///  - Astral Quillkeeper "Astral Needle": a long THIN metal needle (0.65 tile) with a copper-orange glowing core, dead straight, no spin, no wobble, a straight hair-thin trail;
    ///    on a hit 4-6 small metal splinters burst out. Nothing round (no orb / spore / seal), nothing curved (no crescent), no particle comet.
    ///  - Asterion's plain attack "Ballista Bolt": a heavy gold-bronze bolt, white steel head, a V-shaped tail (two fins), a wide faint gold wake; on a hit bronze shards,
    ///    short white rays and a flat shock ring.
    /// Mesh ribbons (ArcRibbonFx) + shader quads + particles, no sprite frames. Picture only: flight, hit box and damage stay MonsterProjectile's. Client / offline only.
    /// </summary>
    public sealed class CelestialShotFx : MonoBehaviour
    {
        const float H = 20f;                 // hero height, the design's unit
        const float Lift = 12f;              // drawn at chest height above the ground line it flies on
        static readonly ClericLightLook.Pal Copper = new ClericLightLook.Pal("NeedleCopper", 0xF09A4A, 0xFFC27A, 0xFFF1D6, 0x8A4A1E, new Color(0.3f, 0.14f, 0.04f));
        static readonly ClericLightLook.Pal Steel = new ClericLightLook.Pal("NeedleSteel", 0x5E6670, 0x9AA3AD, 0xE8EEF2, 0x2C3238, new Color(0.05f, 0.06f, 0.07f));   // dark metal rim: reads on pale stone
        static readonly ClericLightLook.Pal Rust = new ClericLightLook.Pal("NeedleRust", 0x7A3E1A, 0xA45A2A, 0xE08A4A, 0x4A2410, new Color(0.08f, 0.03f, 0.01f));   // dark brown-orange rim (ChatGPT review: needle must pop on yellow grass / beige stone)
        static readonly ClericLightLook.Pal Bronze = new ClericLightLook.Pal("BoltBronze", 0xE7B65C, 0xFFE09A, 0xFFF8E6, 0x8C6224, new Color(0.3f, 0.2f, 0.05f));
        static readonly ClericLightLook.Pal Wake = new ClericLightLook.Pal("BoltWake", 0xF4D58C, 0xFFF0C4, 0xFFFFFF, 0xB08A3C, new Color(0.25f, 0.2f, 0.08f));

        ClericLightFx host;
        Vector2 dir, side;
        float speed, maxTravel, flown, endU = 1f;
        bool ended, bolt;
        readonly System.Collections.Generic.List<ArcRibbonFx> body = new System.Collections.Generic.List<ArcRibbonFx>();

        static bool Ready { get { return NetMode.RendersFx && FeelConfig.FxOn && WarriorLightLook.Ready; } }

        /// <summary>True for the profiles this look belongs to.</summary>
        public static bool For(MonsterRangedProfile p) { return p == MonsterRangedProfile.AstralNeedle || p == MonsterRangedProfile.AsterionBolt; }

        /// <summary>Builds the needle / bolt on the projectile object `go` (launched from `from`, flying `angleDeg`). Null when the light toolkit is unusable (the caller falls back).</summary>
        public static CelestialShotFx Create(GameObject go, MonsterRangedProfile profile, Vector2 from, float angleDeg)
        {
            if (!Ready) return null;
            var s = go.AddComponent<CelestialShotFx>();
            float rad = angleDeg * Mathf.Deg2Rad;
            s.dir = new Vector2(Mathf.Cos(rad), Mathf.Sin(rad));
            s.side = new Vector2(-s.dir.y, s.dir.x);
            s.speed = profile.ProjectileSpeed; s.maxTravel = profile.MaxTravel;
            s.bolt = profile == MonsterRangedProfile.AsterionBolt;
            float flightMs = profile.MaxTravel / Mathf.Max(1f, profile.ProjectileSpeed) * 1000f;
            s.host = ClericLightFx.Create(s.bolt ? "AsterionBolt" : "AstralNeedle", from, null, flightMs + 900f, 1f);
            CelestialShotFx self = s;
            if (!s.bolt)
            {
                // the needle: 0.65 tile (~10 units) long, a dark steel shaft with the copper core inside it and a white-hot point
                float len = 16f;   // design 0.65 tile; first in-game shots: a hair line on the yellow grass => 1 tile, thicker (Justicar lesson: design sizes vanish at the play zoom)
                s.Shaft(u => ArcRibbonFx.P(self.dir * (self.flown - len + len * u), 1f, Lift), flightMs, 0.42f * H, Rust, 1f, -1);   // review: +30 % width, dark brown-orange rim, ivory core
                s.Shaft(u => ArcRibbonFx.P(self.dir * (self.flown - len * 0.85f + len * 0.85f * u), 1f, Lift), flightMs, 0.22f * H, Copper, 1f, 0);
                s.Shaft(u => ArcRibbonFx.P(self.dir * (self.flown - len * 0.6f + len * 0.65f * u), 1f, Lift), flightMs, 0.1f * H, Wake, 1f, 1);
                // hair-thin straight trail swept at the needle's speed
                ArcRibbonFx t = ArcRibbonFx.Add(s.host, u => ArcRibbonFx.P(self.dir * (Mathf.Min(u, self.endU) * self.maxTravel), 1f, Lift), 0f, flightMs, 140f, 0.08f * H, Copper, 0.9f, RibbonSort.Over, -2);
                if (t != null) t.Linear();
            }
            else
            {
                // the bolt: a 1.3 H bronze shaft, a white steel head, two tail fins swept back in a V
                float len = 1.6f * H;
                s.Shaft(u => ArcRibbonFx.P(self.dir * (self.flown - len + len * u), 1f, Lift), flightMs, 0.34f * H, Steel, 0.95f, -1);
                s.Shaft(u => ArcRibbonFx.P(self.dir * (self.flown - len + len * u), 1f, Lift), flightMs, 0.2f * H, Bronze, 1f, 0);
                s.Shaft(u => ArcRibbonFx.P(self.dir * (self.flown - 0.28f * H + 0.32f * H * u), 1f, Lift), flightMs, 0.32f * H, Wake, 1f, 1);
                for (int k = -1; k <= 1; k += 2)
                {
                    float sign = k;
                    s.Shaft(u => ArcRibbonFx.P(self.dir * (self.flown - len + 0.3f * H * u) + self.side * (sign * 0.28f * H * (1f - u)), 1f, Lift), flightMs, 0.13f * H, Bronze, 0.95f, 0);
                }
                ArcRibbonFx t = ArcRibbonFx.Add(s.host, u => ArcRibbonFx.P(self.dir * (Mathf.Min(u, self.endU) * self.maxTravel), 1f, Lift), 0f, flightMs, 220f, 0.36f * H, Wake, 0.5f, RibbonSort.Over, -2);
                if (t != null) t.Linear();
            }
            return s;
        }

        void Shaft(ArcRibbonFx.PathFn path, float flightMs, float width, ClericLightLook.Pal pal, float alpha, int order)
        {
            ArcRibbonFx r = ArcRibbonFx.Add(host, path, 0f, 1f, flightMs + 400f, width, pal, alpha, RibbonSort.Over, order);
            if (r != null) body.Add(r);
        }

        void LateUpdate()
        {
            float dt = GameClock.Dt;
            if (dt > 0f && !ended) flown = Mathf.Min(maxTravel, flown + speed * dt);
        }

        /// <summary>The shot ended at world `at`: splinters (needle) / shards + rays + shock ring (bolt) on a hit or a wall; out of reach it just fades.</summary>
        public void End(MonsterShotEnd how, Vector2 at)
        {
            if (host == null || ended) return;
            ended = true;
            endU = Mathf.Clamp01(flown / Mathf.Max(1f, maxTravel));
            foreach (ArcRibbonFx r in body) if (r != null) Destroy(r.gameObject);
            body.Clear();
            float lift = ClericLightFx.Deep ? Lift : 0f;
            Vector2 off = at - host.Anchor + new Vector2(0f, ClericLightFx.Deep ? 0f : Lift) + new Vector2(0f, lift);
            Vector2 world = host.Anchor + off;
            float t = host.AgeMs, fwd = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg;
            if (how == MonsterShotEnd.Expired)
            {
                for (int i = 0; i < 4; i++) host.Emit(false, world, dir * 10f + Random.insideUnitCircle * 5f, Random.Range(1.2f, 1.8f), (bolt ? Bronze : Copper).Light, 0.2f);
                return;
            }
            if (!bolt)
            {
                MechanicLightBursts.Sparks(host, world, 6, 70f, fwd + 180f, 140f, Copper.Light, 0.22f, 2.4f);   // 4-6 metal splinters burst back / sideways
                MechanicLightBursts.Sparks(host, world, 3, 50f, fwd, 90f, Steel.Light, 0.18f, 2f);
                host.Upright(WarriorLightLook.Flash(Copper), ClericLightFx.Band.Over, false, t, t + 70f, 0.2f * H, 0.5f * H, 0.2f * H, 0.5f * H, 0.8f, off, 7).Floor(lift).Env(0f, 50f);
                return;
            }
            host.Upright(ClericLightLook.M(ClericLightLook.Band, Bronze, ClericLightLook.Role.Line), ClericLightFx.Band.Over, false, t, t + 260f, 0.4f * H, 1.8f * H, 0.16f * H, 0.7f * H, 0.85f, off, 6)
                .Floor(lift).Env(0f, 140f);                                                                                   // flat shock ring
            host.Upright(WarriorLightLook.Flash(Wake), ClericLightFx.Band.Over, false, t, t + 80f, 0.4f * H, 1.0f * H, 0.4f * H, 1.0f * H, 0.8f, off, 7).Floor(lift).Env(0f, 50f);
            MechanicLightBursts.Sparks(host, world, 12, 80f, fwd + 180f, 160f, Bronze.Light, 0.26f, 3f);                     // bronze shards
            MechanicLightBursts.Sparks(host, world, 6, 110f, fwd, 70f, Wake.Core, 0.14f, 2.2f);                              // short white rays
        }

        /// <summary>Wind-up at the launcher (Quillkeeper's U frame / Asterion's ballista): copper / bronze light gathers in thin converging lines and a glow; ends `windupMs` later
        /// (the shot leaves at the end). `hand` = picture offset of the launch point from the feet.</summary>
        public static ClericLightFx Charge(Vector2 feet, Vector2 hand, Vector2 forward, float windupMs, bool asterion)
        {
            if (!Ready) return null;
            ClericLightLook.Pal pal = asterion ? Bronze : Copper;
            float size = asterion ? 1.6f : 1f;
            var fx = ClericLightFx.Create(asterion ? "AsterionCharge" : "NeedleCharge", feet, null, windupMs + 120f, 1f);
            for (int i = 0; i < 6; i++) // thin motes drawn straight into the launch point
                fx.At(i * windupMs / 8f, f =>
                {
                    for (int k = 0; k < 2; k++)
                    {
                        Vector2 from = hand + Random.insideUnitCircle.normalized * 0.5f * H * size;
                        f.Emit(false, f.Anchor + from, (hand - from) * 6f, Random.Range(1.2f, 1.8f) * size, pal.Light, 0.18f);
                    }
                });
            fx.Upright(WarriorLightLook.Flash(pal), ClericLightFx.Band.Over, false, 0f, windupMs, 0.15f * H * size, 0.6f * H * size, 0.15f * H * size, 0.6f * H * size, 0.6f, hand, 3).Env(windupMs * 0.6f, 30f)
              .Upright(WarriorLightLook.Flash(Wake), ClericLightFx.Band.Over, false, windupMs - 50f, windupMs + 30f, 0.2f * H * size, 0.45f * H * size, 0.2f * H * size, 0.45f * H * size, 0.9f, hand, 6).Env(0f, 40f);
            return fx;
        }
    }
}
