using UnityEngine;
using ZenoniaProto.Rpg;

namespace ZenoniaProto
{
    /// <summary>
    /// Moon Eel's ranged attack "Pearl Pulse" (Lunar Reef Temple, 05/12/2026; each ranged monster has its own look, sprite-rules 05/12). ChatGPT design (pham tan, chat
    /// "Thiết kế Lunar Reef Temple", docs/reference/world-design/lunar-reef-temple/lunar-reef-temple-design-chatgpt.txt D), after seeing every ranged shot in the game:
    /// a chain of THREE HOLLOW elliptical water-pressure rings flying straight, no solid core (not an orb / spore / seal / crescent / needle / bolt); the rings breathe a little
    /// as they fly; rim pearl cream #F5E6CB, refraction jade #A8E5D7, a thin deep-teal outline so it reads on pale sand; on a hit / wall the rings burst into 6 white bubbles (180 ms).
    /// Mesh ribbons (ArcRibbonFx closed ellipses that follow the projectile) + particles, no sprite frames. Picture only: flight, hit box and damage stay MonsterProjectile's.
    /// </summary>
    public sealed class PearlPulseShotFx : MonoBehaviour
    {
        const float H = 20f;                 // hero height, the design's unit
        const float Lift = 12f;              // drawn at chest height above the ground line it flies on
        static readonly ClericLightLook.Pal Rim = new ClericLightLook.Pal("PulseRim", 0xC5F8FF, 0xE6FCFF, 0xFFFFFF, 0x6FA8B4, new Color(0.15f, 0.3f, 0.33f));   // review 1: rim #C5F8FF a0.9
        static readonly ClericLightLook.Pal Jade = new ClericLightLook.Pal("PulseJade", 0x39C8E8, 0x9BE7F7, 0xF0FDFF, 0x1E7A92, new Color(0.05f, 0.25f, 0.3f));      // second rim #39C8E8 a0.55
        static readonly ClericLightLook.Pal Deep = new ClericLightLook.Pal("PulseDeep", 0x2F6F78, 0x4C8E96, 0x8FC4C8, 0x173C42, new Color(0.03f, 0.08f, 0.09f));

        ClericLightFx host;
        Vector2 dir, side;
        float speed, maxTravel, flown;
        bool ended;
        readonly System.Collections.Generic.List<ArcRibbonFx> body = new System.Collections.Generic.List<ArcRibbonFx>();

        static bool Ready { get { return NetMode.RendersFx && FeelConfig.FxOn && WarriorLightLook.Ready; } }

        public static bool For(MonsterRangedProfile p) { return p == MonsterRangedProfile.PearlPulse; }

        /// <summary>The ring k (0 = front) of the chain: a closed ellipse narrow along the flight, tall across it, breathing.</summary>
        Vector3 RingPoint(int k, float u)
        {
            float spacing = 0.27f * H, r = (0.38f - 0.04f * k) * H * (1f + 0.1f * Mathf.Sin(Time.time * 9f + k * 1.9f));   // review 1: rings 0.65-0.85 tile, 0.25-0.35 tile apart
            Vector2 c = dir * (flown - k * spacing);
            float a = u * Mathf.PI * 2f;
            Vector2 g = c + dir * (Mathf.Cos(a) * r * 0.38f) + side * (Mathf.Sin(a) * r);
            return ArcRibbonFx.P(g, 1f, Lift);
        }

        public static PearlPulseShotFx Create(GameObject go, MonsterRangedProfile profile, Vector2 from, float angleDeg)
        {
            if (!Ready) return null;
            var s = go.AddComponent<PearlPulseShotFx>();
            float rad = angleDeg * Mathf.Deg2Rad;
            s.dir = new Vector2(Mathf.Cos(rad), Mathf.Sin(rad));
            s.side = new Vector2(-s.dir.y, s.dir.x);
            s.speed = profile.ProjectileSpeed; s.maxTravel = profile.MaxTravel;
            float flightMs = profile.MaxTravel / Mathf.Max(1f, profile.ProjectileSpeed) * 1000f;
            s.host = ClericLightFx.Create("PearlPulse", from, null, flightMs + 700f, 1f);
            PearlPulseShotFx self = s;
            for (int k = 0; k < 3; k++)
            {
                int ring = k;
                float a = 1f - 0.18f * k;
                s.Ring(u => self.RingPoint(ring, u), flightMs, 0.26f * H, Deep, 0.5f * a, -1);   // outline: reads on the teal reef
                s.Ring(u => self.RingPoint(ring, u), flightMs, 0.2f * H, Jade, 0.55f * a, 0);    // second rim #39C8E8
                s.Ring(u => self.RingPoint(ring, u), flightMs, 0.12f * H, Rim, 0.9f * a, 1);     // main rim #C5F8FF, 2-3 px at the play zoom
            }
            // review 1: a small glowing jade pearl at the head of the chain (0.2 tile)
            for (int w = 0; w < 2; w++)
            {
                float wid = w == 0 ? 0.32f * H : 0.18f * H;
                s.Ring(u => ArcRibbonFx.P(self.dir * (self.flown + 0.05f * H) + self.side * ((u - 0.5f) * wid * 0.6f), 1f, Lift), flightMs, wid, w == 0 ? Jade : Rim, w == 0 ? 0.8f : 1f, 2 + w);
            }
            return s;
        }

        void Ring(ArcRibbonFx.PathFn path, float flightMs, float width, ClericLightLook.Pal pal, float alpha, int order)
        {
            ArcRibbonFx r = ArcRibbonFx.Add(host, path, 0f, 1f, flightMs + 400f, width, pal, alpha, RibbonSort.Over, order);
            if (r != null) body.Add(r);
        }

        void LateUpdate()
        {
            float dt = GameClock.Dt;
            if (dt > 0f && !ended) flown = Mathf.Min(maxTravel, flown + speed * dt);
        }

        /// <summary>The shot ended at world `at`: the rings burst into 6 white bubbles + a soft jade pop (hit / wall); out of reach they just thin out.</summary>
        public void End(MonsterShotEnd how, Vector2 at)
        {
            if (host == null || ended) return;
            ended = true;
            foreach (ArcRibbonFx r in body) if (r != null) Destroy(r.gameObject);
            body.Clear();
            float lift = ClericLightFx.Deep ? Lift : 0f;
            Vector2 off = at - host.Anchor + new Vector2(0f, ClericLightFx.Deep ? 0f : Lift) + new Vector2(0f, lift);
            Vector2 world = host.Anchor + off;
            float t = host.AgeMs;
            int n = how == MonsterShotEnd.Expired ? 3 : 6;
            for (int i = 0; i < n; i++)
            {
                Vector2 v = Random.insideUnitCircle.normalized * Random.Range(18f, 34f) + new Vector2(0f, 10f);
                host.Emit(false, world + Random.insideUnitCircle * 3f, v, Random.Range(1.6f, 2.6f), Rim.Core, 0.18f);
            }
            if (how == MonsterShotEnd.Expired) return;
            host.Upright(ClericLightLook.M(ClericLightLook.Band, Jade, ClericLightLook.Role.Line), ClericLightFx.Band.Over, false, t, t + 180f, 0.4f * H, 1.76f * H, 0.4f * H, 1.76f * H, 0.9f, off, 6)   // review 1: bursts to 1.1 tiles in 150-200 ms
                .Floor(lift).Env(0f, 120f);                                                                   // the pressure ring bursting outward
            host.Upright(WarriorLightLook.Flash(Rim), ClericLightFx.Band.Over, false, t, t + 60f, 0.25f * H, 0.6f * H, 0.25f * H, 0.6f * H, 0.6f, off, 7).Floor(lift).Env(0f, 40f);
        }

        /// <summary>Wind-up at the eel's mouth: small jade rings contract into it and a pearl glow swells; ends `windupMs` later (the shot leaves at the end).</summary>
        public static ClericLightFx Charge(Vector2 feet, Vector2 mouth, float windupMs)
        {
            if (!Ready) return null;
            var fx = ClericLightFx.Create("PulseCharge", feet, null, windupMs + 120f, 1f);
            for (int i = 0; i < 3; i++)
            {
                float t0 = i * windupMs / 3.5f;
                fx.Upright(ClericLightLook.M(ClericLightLook.Band, Jade, ClericLightLook.Role.Line), ClericLightFx.Band.Over, false, t0, t0 + windupMs * 0.4f, 0.9f * H, 0.2f * H, 0.9f * H, 0.2f * H, 0.7f, mouth, 3);
            }
            fx.Upright(WarriorLightLook.Flash(Rim), ClericLightFx.Band.Over, false, 0f, windupMs, 0.1f * H, 0.45f * H, 0.1f * H, 0.45f * H, 0.6f, mouth, 4).Env(windupMs * 0.6f, 30f)
              .Upright(WarriorLightLook.Flash(Jade), ClericLightFx.Band.Over, false, windupMs - 50f, windupMs + 30f, 0.2f * H, 0.5f * H, 0.2f * H, 0.5f * H, 0.9f, mouth, 6).Env(0f, 40f);
            return fx;
        }
    }
}
