using UnityEngine;
using Art = ZenoniaProto.BattlemageCelestialBarrageArt;

namespace ZenoniaProto
{
    /// <summary>
    /// BM07 Celestial Barrage V2 "Astral Meteor Storm", ONE meteor (23/12/2026; user: "nhìn hơi đơn điệu và chưa lực"; plan ChatGPT pham tan
    /// docs/.../Battlemage/sprites/bm07-barrage-fix-pham-tan.txt). Timed on the real hit T = BattlemageCelestialBarrageFx.ImpactMs(i) (cast clock):
    ///   T-320..-240  the head forms high above (scale 35 -> 100 %), the old orbit T02 flickers round it and is gone before the dive
    ///   T-240..T     dive on p = x^2.6 (strong acceleration), head pointed along the path, M02 tail stretches 0.6 -> 1.8 x with the speed
    ///   T-40..-10    head squeezed 80 % across / 130 % along; M03 compression V appears on the landing point, shrinks to it
    ///   T            head gone into a 25 ms flash; M04 splash bursts SIDEWAYS first (25 -> 115 % in 45 ms, 125 % wide / 80 % tall), M05 shockwave
    ///                rings out on the ground (120 ms; the last star rings twice), then M06 fragments / gold sparks fly, dust crawls along the ground
    ///   T+45..T+260  splash held, then dissolves top first
    /// Every star has its own fall angle / size so the six never look the same (Rhythm), the 6th falls nearly straight into the centre, biggest.
    /// </summary>
    public sealed class BattlemageCelestialBarrageMeteorFx : MonoBehaviour
    {
        /// <summary>Per star (6 = SkillTable.BmBarrageStars): fall angle from the screen vertical (deg, - = from the left), head size, blast size,
        /// screen shake factor (BattlemageCelestialBarrageFx.OnTick). Visual only: damage / radius never change.</summary>
        public static readonly float[] FallDeg = { -24f, 18f, -12f, 27f, -18f, -5f }, HeadScale = { 1f, 0.85f, 1.1f, 0.95f, 1.2f, 1.45f },
            BlastScale = { 1f, 0.85f, 1.1f, 0.95f, 1.2f, 1.55f }, Shake = { 1f, 0.75f, 1.1f, 0.9f, 1.25f, 1.75f };
        const float FormLead = 320f, DiveLead = 240f, GoneMs = 280f;

        BattlemageFxTimeline t;
        Vector2 land, sky;
        float hitMs, diameter, k, h, head, blast, lastAge, flow;
        bool last, burst;
        Transform ground;
        SpriteRenderer orbit, tail, meteor, compress, splash, shock, shock2;
        readonly MaterialPropertyBlock block = new MaterialPropertyBlock();
        ParticleSystem fragments, dust;

        /// <summary>Meteor `i` lands at `land` (blast circle `diameter`, units); `skyH` = fall height. `k` = crowd dim alpha.</summary>
        public static void Spawn(BattlemageFxTimeline t, int i, Vector2 land, float skyH, float diameter, float k, ParticleSystem fragments, ParticleSystem dust)
        {
            int j = Mathf.Clamp(i, 0, FallDeg.Length - 1);
            var go = new GameObject("BmBarrageMeteor" + i);
            go.transform.SetParent(t.transform, false);
            var m = go.AddComponent<BattlemageCelestialBarrageMeteorFx>();
            float a = FallDeg[j] * Mathf.Deg2Rad;
            m.t = t; m.land = land; m.sky = land + new Vector2(Mathf.Tan(a) * skyH, skyH); m.diameter = diameter; m.k = k;
            m.fragments = fragments; m.dust = dust; m.hitMs = BattlemageCelestialBarrageFx.ImpactMs(i); m.h = BattlemageLook.H;
            m.head = HeadScale[j]; m.blast = BlastScale[j]; m.last = j == FallDeg.Length - 1;
            m.ground = new GameObject("Ground").transform; m.ground.SetParent(go.transform, false);
            int g = GameConfig.OrderBase(land.y);
            m.shock = Art.Renderer(m.ground, "Shock", Art.MShock, 0); m.shock.sortingOrder = g - 2;   // ground: under the units on / in front of it
            m.shock2 = Art.Renderer(m.ground, "Shock2", Art.MShock, 0); m.shock2.sortingOrder = g - 1;
            m.splash = Art.Renderer(go.transform, "Splash", Art.MSplash, 0); m.splash.sortingOrder = g + 12; // stands on the landing row
            m.compress = Art.Renderer(go.transform, "Compress", Art.MCompress, -8);
            m.orbit = Art.Renderer(go.transform, "Orbit", Art.Orbit, -11);
            m.tail = Art.Renderer(go.transform, "Tail", Art.MTail, -10);
            m.meteor = Art.Renderer(go.transform, "Head", Art.MHead, -9);
        }

        static Vector3 Pic(Vector2 g, float height)
        {
            if (ClericLightFx.Deep) return new Vector3(g.x, g.y, 0f) + View25D.Tilt * new Vector3(0f, height * ClericLightFx.PictureRise, 0f);
            return new Vector3(g.x, g.y + height, 0f);
        }

        static Quaternion Face { get { return ClericLightFx.Deep ? View25D.Tilt : Quaternion.identity; } }

        void LateUpdate()
        {
            if (t == null) { Destroy(gameObject); return; }
            float age = t.AgeMs, T = hitMs;
            if (age > T + GoneMs + 40f) { Destroy(gameObject); return; }
            float dt = Mathf.Max(0f, age - lastAge); lastAge = age;
            bool on = FeelConfig.FxOn;
            ground.position = new Vector3(land.x, land.y, 0f);
            ground.rotation = Quaternion.identity;
            ground.localScale = new Vector3(1f, ClericLightFx.Deep ? 1f : ClericLightFx.Squash, 1f);
            DrawFall(age, dt, on);
            DrawImpact(age, on);
        }

        /// <summary>Form, dive (p = x^2.6), squeeze; head + tail along the path; compression V on the landing point the last 40 ms.</summary>
        void DrawFall(float age, float dt, bool on)
        {
            float T = hitMs;
            bool air = on && age >= T - FormLead && age < T;
            meteor.enabled = tail.enabled = orbit.enabled = air;
            compress.enabled = on && age >= T - 40f && age < T + 20f;
            Quaternion face = Face;
            if (compress.enabled)
            {
                float c = Mathf.Clamp01((age - (T - 40f)) / 60f);
                float cw = 1.6f * h * blast * Mathf.Lerp(1.2f, 0.6f, c);
                compress.transform.position = Pic(land, 0f);
                compress.transform.rotation = face * Quaternion.Euler(0f, 0f, Angle() + 90f);   // V tip points along the dive, into the ground
                Art.SetSize(compress.transform, Art.MCompressAspect, cw, cw / Art.MCompressAspect);
                Art.Apply(compress, block, 0f, 1f, 0.3f, 0f, 0f, Mathf.Sin(c * Mathf.PI) * 0.95f * k);
            }
            if (!air) return;

            float form = Art.Smooth((age - (T - FormLead)) / (FormLead - DiveLead));
            float x = Mathf.Clamp01((age - (T - DiveLead)) / DiveLead), p = Mathf.Pow(x, 2.6f), speed = 2.6f * Mathf.Pow(x, 1.6f); // speed 0..2.6
            // sky = land + (sideways offset, fall height): x slides across the ground, the height drops in the picture
            float gx = Mathf.Lerp(sky.x, land.x, p), height = (sky.y - land.y) * (1f - p);
            Vector3 at = Pic(new Vector2(gx, land.y), height);
            float ang = Angle();
            float squeeze = Art.Smooth((age - (T - 40f)) / 30f);

            // head: star at the lower end, flames trailing up the path
            float hw = 0.95f * h * head * Mathf.Lerp(0.35f, 1f, form) * Mathf.Lerp(1f, 0.8f, squeeze);
            float hh = hw / Art.MHeadAspect * Mathf.Lerp(1f, 1.3f / 0.8f, squeeze);
            meteor.transform.position = at;
            meteor.transform.rotation = face * Quaternion.Euler(0f, 0f, ang + 90f);
            Art.SetSize(meteor.transform, Art.MHeadAspect, hw, hh);
            Art.Apply(meteor, block, 0f, 1f, 0.25f * squeeze, 0f, 0f, form * k);

            // tail: behind the head along the path, longer with the speed, lilac flow sliding faster
            float tl = h * head * Mathf.Lerp(0.6f, 1.8f, Mathf.Clamp01(speed / 2.6f)) * (1f + 0.3f * squeeze);
            tail.enabled = x > 0f;
            tail.transform.position = at;
            tail.transform.rotation = meteor.transform.rotation;
            Art.SetSize(tail.transform, Art.MTailAspect, 0.75f * h * head, tl);
            flow -= (1f + 3f * speed) * dt * 0.001f;
            Art.Apply(tail, block, 0f, 1f, 0f, 0.3f, flow, Art.Smooth(x * 4f) * 0.9f * k);

            // the old orbit only flickers while the head forms, gone before the dive
            float oa = form * (1f - Art.Smooth((age - (T - DiveLead - 20f)) / 80f));
            orbit.enabled = oa > 0.01f;
            orbit.transform.position = at;
            orbit.transform.rotation = face * Quaternion.Euler(0f, 0f, -60f * age * 0.001f);
            Art.SetSize(orbit.transform, Art.OrbitAspect, 1.5f * h * head * form, 1.5f * h * head * form);
            Art.Apply(orbit, block, 0f, 1f, 0f, 0f, 0f, 0.6f * oa * k);
        }

        /// <summary>Direction of the dive in picture space (deg, 0 = +x).</summary>
        float Angle()
        {
            Vector2 d = (Vector2)Pic(land, 0f) - (Vector2)Pic(new Vector2(sky.x, land.y), sky.y - land.y);
            return Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg;
        }

        /// <summary>Splash sideways first, shockwave(s) on the ground, then fragments / sparks / dust.</summary>
        void DrawImpact(float age, bool on)
        {
            float d = age - hitMs;
            bool imp = on && d >= 0f && d < GoneMs;
            splash.enabled = imp;
            if (!imp) { shock.enabled = shock2.enabled = false; return; }
            if (!burst) { burst = true; Burst(); }
            Quaternion face = Face;
            float q = Mathf.Clamp01(d / 45f), pop = Mathf.Lerp(0.25f, 1.15f, 1f - (1f - q) * (1f - q));
            float settle = Mathf.Lerp(1f, 1f / 1.15f, Art.Smooth((d - 45f) / 80f));
            float sw = Mathf.Clamp(diameter * 0.75f, 2.2f * h, 3.8f * h) * blast * pop * settle;
            splash.transform.position = Pic(land, 0f);
            splash.transform.rotation = face;
            Art.SetSize(splash.transform, Art.MSplashAspect, sw * 1.25f, sw / Art.MSplashAspect * 0.8f);
            float flash = d < 25f ? 0.9f : Mathf.Lerp(0.9f, 0f, Mathf.Clamp01((d - 25f) / 60f));
            Art.Apply(splash, block, Art.Smooth((d - 110f) / 150f), 1f, flash, 0f, 0f, k);

            Ring(shock, d, 130f, 1f);
            if (last) Ring(shock2, d - 70f, 170f, 1.5f);
            else shock2.enabled = false;
        }

        /// <summary>A shockwave ring: radius 15 -> 100 % of the blast in `ms`, thinning (alpha) fast.</summary>
        void Ring(SpriteRenderer r, float d, float ms, float scale)
        {
            r.enabled = d >= 0f && d < ms;
            if (!r.enabled) return;
            float x = d / ms, m = 1f - (1f - x) * (1f - x);
            r.transform.localPosition = Vector3.zero;
            Art.SetRound(r.transform, Art.MShockAspect, diameter * blast * scale * Mathf.Lerp(0.15f, 1f, m));
            Art.Apply(r, block, 0f, 1f, 0.2f, 0f, 0f, (1f - x * x) * 0.95f * k);
        }

        /// <summary>Fragments (M06) out and up, gold sparks sideways, dust crawling along the ground (the 6th star throws about twice as much).</summary>
        void Burst()
        {
            Quaternion face = Face;
            Vector3 at = Pic(land, 0.15f * h);
            int frag = last ? 11 : 5, spark = last ? 7 : 4, dirt = last ? 8 : 5;
            if (fragments != null)
                for (int n = 0; n < frag; n++)
                {
                    float a = Random.Range(25f, 155f) * Mathf.Deg2Rad, sp = Random.Range(2.4f, last ? 5f : 3.8f) * h;
                    Art.Emit(fragments, at, face * new Vector3(Mathf.Cos(a) * sp, Mathf.Sin(a) * sp, 0f), Random.Range(0.12f, 0.2f) * h * blast, Random.Range(0.2f, last ? 0.45f : 0.38f), 1f, Random.value * 360f);
                }
            if (dust == null) return;
            for (int n = 0; n < spark; n++)
            {
                float s = n % 2 == 0 ? 1f : -1f;
                Art.Emit(dust, at, face * new Vector3(s * Random.Range(4f, 7f) * h, Random.Range(0.1f, 0.8f) * h, 0f), Random.Range(0.05f, 0.08f) * h, Random.Range(0.08f, 0.16f), 1f, 0f);
            }
            for (int n = 0; n < dirt; n++)
                Art.Emit(dust, Pic(land, 0.05f * h), face * new Vector3(Random.Range(-2.4f, 2.4f) * h, Random.Range(0f, 0.4f) * h, 0f), Random.Range(0.04f, 0.07f) * h, Random.Range(0.2f, 0.35f), 0.85f, Random.value * 360f);
        }
    }
}
