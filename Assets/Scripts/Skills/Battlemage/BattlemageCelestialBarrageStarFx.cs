using UnityEngine;
using Art = ZenoniaProto.BattlemageCelestialBarrageArt;

namespace ZenoniaProto
{
    /// <summary>
    /// BM07 Celestial Barrage hybrid picture of ONE star (plan bm-hybrid-plan-pham-tan.txt, "Với mỗi hit H"), driven by the cast timeline clock
    /// (BattlemageFxTimeline.AgeMs) and the REAL hit time H = BattlemageCelestialBarrageFx.ImpactMs(i) (SkillTable BmBarrageFirstMs + i * BmBarrageGapMs):
    ///   (the ground magic circle T04 is ONE seal for the whole zone: BattlemageCelestialBarrageZoneFx; each star only blooms its ring T06 at H)
    ///   H - 350     summon: gold star T01 + orbit T02 pop in high above (SkyH up, up-left), orbit turning slowly
    ///   H - 200     dive: star + meteor tail T03 accelerate down (tail stretches with speed, pointed along the path, lilac flow), gold dust trail
    ///   H           star gone, 25 ms flash (shader, bright parts only, never a screen flash), impact T05 + ring T06 bloom (ease-out)
    ///   H + 150     impact held until here, then dissolves tip-first; everything gone at H + 330; shards (T07) + gold dust rise at H
    /// Secondary layers ride on the main one (tail + orbit are children of the star rig). Ground pieces sit under a root squashed by
    /// ClericLightFx.Squash on the flat view; uprights billboard with View25D.Tilt on the 2.5D maps (same placement as the old falling star).
    /// </summary>
    public sealed class BattlemageCelestialBarrageStarFx : MonoBehaviour
    {
        const float SummonLead = 350f, FallLead = 200f, FlashMs = 25f, HoldMs = 150f, GoneMs = 330f;

        BattlemageFxTimeline t;
        Vector2 land, from;
        float hitMs, skyH, diameter, k, h;
        bool burst;
        float flowOffset, lastAge, trailCarry;
        Transform ground, air;
        SpriteRenderer ring, impact, star, orbit, tail;
        MaterialPropertyBlock block = new MaterialPropertyBlock();
        ParticleSystem shards, dust;

        /// <summary>Star `i`: lands at `land` (blast circle `diameter`), hangs at `land + skyShift`, `skyH` up. `k` = crowd dim alpha factor.</summary>
        public static void Spawn(BattlemageFxTimeline t, int i, Vector2 land, Vector2 skyShift, float skyH, float diameter, float k, ParticleSystem shards, ParticleSystem dust)
        {
            var go = new GameObject("BmBarrageStar" + i);
            go.transform.SetParent(t.transform, false);
            var s = go.AddComponent<BattlemageCelestialBarrageStarFx>();
            s.t = t; s.land = land; s.from = land + skyShift; s.skyH = skyH; s.diameter = diameter; s.k = k; s.shards = shards; s.dust = dust;
            s.hitMs = BattlemageCelestialBarrageFx.ImpactMs(i); s.h = BattlemageLook.H;
            s.ground = new GameObject("Ground").transform; s.ground.SetParent(go.transform, false);
            s.air = new GameObject("Air").transform; s.air.SetParent(go.transform, false);
            s.ring = Art.Renderer(s.ground, "Ring", Art.Ring, -21);
            s.ring.sortingOrder = GameConfig.OrderBase(land.y) - 2;   // ground ring under the units standing on / in front of it (was FxOrder)
            s.orbit = Art.Renderer(s.air, "Orbit", Art.Orbit, -11);
            s.tail = Art.Renderer(s.air, "Tail", Art.Tail, -10);
            s.star = Art.Renderer(s.air, "Star", Art.Star, -9);
            s.impact = Art.Renderer(go.transform, "Impact", Art.Impact, -7);
        }

        /// <summary>Picture position of ground point `g` lifted `height` (world units); 2.5D maps lift along the camera-facing picture.</summary>
        static Vector3 Pic(Vector2 g, float height)
        {
            if (ClericLightFx.Deep) return new Vector3(g.x, g.y, 0f) + View25D.Tilt * new Vector3(0f, height * ClericLightFx.PictureRise, 0f);
            return new Vector3(g.x, g.y + height, 0f);
        }

        static Quaternion Face { get { return ClericLightFx.Deep ? View25D.Tilt : Quaternion.identity; } }

        void LateUpdate()
        {
            if (t == null) { Destroy(gameObject); return; }
            float age = t.AgeMs, H = hitMs;
            bool on = FeelConfig.FxOn;
            if (age > H + GoneMs + 40f) { Destroy(gameObject); return; }
            float dt = Mathf.Max(0f, age - lastAge); lastAge = age;
            Quaternion face = Face;

            // ground root: flat view squashes y (painted from above), deep maps use the real ground plane
            ground.position = new Vector3(land.x, land.y, 0f);
            ground.rotation = Quaternion.identity;
            ground.localScale = new Vector3(1f, ClericLightFx.Deep ? 1f : ClericLightFx.Squash, 1f);

            float gone = 1f - Art.Smooth((age - (H + HoldMs)) / (GoneMs - HoldMs)); // 1 until H + 150, 0 at H + 330
            DrawSeal(age, gone, on);
            DrawAir(age, dt, face, on);
            DrawImpact(age, gone, face, on);
        }

        /// <summary>T06 ring blooming from H (the big ground circle = BattlemageCelestialBarrageZoneFx, one for the whole zone).</summary>
        void DrawSeal(float age, float gone, bool on)
        {
            bool ringOn = on && age >= hitMs && age < hitMs + GoneMs;
            ring.enabled = ringOn;
            if (!ringOn) return;
            float p = Mathf.Clamp01((age - hitMs) / HoldMs), grow = 1f - (1f - p) * (1f - p) * (1f - p); // ease-out bloom
            Art.SetRound(ring.transform, Art.RingAspect, diameter * (0.4f + 0.6f * grow));
            Art.Apply(ring, block, 0f, 1f, 0f, 0f, 0f, 0.95f * gone * k);
        }

        /// <summary>T01 + T02 (summon, then dive) with T03 as its tail, until H.</summary>
        void DrawAir(float age, float dt, Quaternion face, bool on)
        {
            bool air_ = on && age >= hitMs - SummonLead && age < hitMs;
            star.enabled = orbit.enabled = tail.enabled = air_;
            if (!air_) return;
            float pop = Art.Smooth((age - (hitMs - SummonLead)) / 150f);       // condenses over 150 ms
            float p = Mathf.Clamp01((age - (hitMs - FallLead)) / FallLead);    // dive progress
            float e = p * p * (0.55f + 0.45f * p);                              // accelerating
            Vector2 g = Vector2.Lerp(from, land, e);
            float height = skyH * (1f - e);
            air.position = Pic(g, height);
            air.rotation = face;

            float sc = (0.5f + 0.5f * pop) * (1f + 0.15f * e);
            Art.SetSize(star.transform, Art.StarAspect, 1.0f * h * sc, 1.0f * h * sc);
            star.transform.localRotation = Quaternion.Euler(0f, 0f, 5f * Mathf.Sin(age * 0.012f)); // a slight wobble, never a spin
            Art.Apply(star, block, 0f, 1f, 0f, 0f, 0f, pop * k);

            Art.SetSize(orbit.transform, Art.OrbitAspect, 1.5f * h * sc, 1.5f * h * sc);
            orbit.transform.localRotation = Quaternion.Euler(0f, 0f, -35f * (age - (hitMs - SummonLead)) * 0.001f);
            Art.Apply(orbit, block, 0f, 1f, 0f, 0f, 0f, pop * Mathf.Lerp(0.75f, 0.25f, e) * k);

            // tail: hangs behind the dive path (picture space), grows and speeds its lilac flow with the speed, ends 40 ms before H
            if (p <= 0f) { tail.enabled = false; return; }
            Vector2 d = ((Vector2)Pic(from, skyH) - (Vector2)Pic(land, 0f));
            float ang = Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg - 90f;
            Art.SetSize(tail.transform, Art.TailAspect, 0.5f * h * (1f - 0.2f * e), h * (0.9f + 1.9f * e));
            tail.transform.localRotation = Quaternion.Euler(0f, 0f, ang);
            flowOffset -= (1f + 3.2f * e) * dt * 0.001f;
            float tailA = Art.Smooth(p * 5f) * (1f - Art.Smooth((age - (hitMs - 40f)) / 40f));
            Art.Apply(tail, block, 0f, 1f, 0f, 0.3f, flowOffset, 0.92f * tailA * k);
            EmitTrail(air.position, dt);
        }

        /// <summary>Gold dust shed along the dive (about 40 per second).</summary>
        void EmitTrail(Vector3 at, float dt)
        {
            if (dust == null) return;
            trailCarry += dt * 0.04f;
            while (trailCarry >= 1f)
            {
                trailCarry -= 1f;
                Vector3 v = Face * new Vector3(Random.Range(-1.5f, 1.5f), Random.Range(0f, 2f), 0f);
                Art.Emit(dust, at + new Vector3(Random.Range(-0.1f, 0.1f) * h, Random.Range(-0.1f, 0.1f) * h, 0f), v, Random.Range(0.035f, 0.06f) * h, Random.Range(0.35f, 0.6f), 0.85f, Random.value * 360f);
            }
        }

        /// <summary>T05 bursting from the landing point: 25 ms flash, ease-out bloom, held to H + 150, then dissolves tip-first.</summary>
        void DrawImpact(float age, float gone, Quaternion face, bool on)
        {
            bool imp = on && age >= hitMs && age < hitMs + GoneMs;
            impact.enabled = imp;
            if (!imp) return;
            if (!burst) { burst = true; Burst(face); }
            float q = Mathf.Clamp01((age - hitMs) / 70f), pop = 1f - (1f - q) * (1f - q);
            float w = Mathf.Clamp(diameter * 0.6f, 1.6f * h, 3f * h) * (0.55f + 0.45f * pop);
            impact.transform.position = Pic(land, 0f);
            impact.transform.rotation = face;
            Art.SetSize(impact.transform, Art.ImpactAspect, w, w / Art.ImpactAspect);
            float flash = age < hitMs + FlashMs ? 0.9f : Mathf.Lerp(0.9f, 0f, Mathf.Clamp01((age - hitMs - FlashMs) / 60f));
            Art.Apply(impact, block, Art.Smooth((age - (hitMs + HoldMs)) / (GoneMs - HoldMs)), 1f, flash, 0f, 0f, k);
        }

        /// <summary>Shards (T07) and gold dust rising at the landing point.</summary>
        void Burst(Quaternion face)
        {
            if (shards == null) return;
            Vector3 at = Pic(land, 0.25f * h);
            for (int n = 0; n < 7; n++)
                Art.Emit(shards, at, face * new Vector3(Random.Range(-2.2f, 2.2f) * h, Random.Range(1.8f, 3.6f) * h, 0f), Random.Range(0.08f, 0.14f) * h, Random.Range(0.5f, 0.85f), 1f, Random.value * 360f);
            for (int n = 0; n < 12; n++)
                Art.Emit(dust, at, face * new Vector3(Random.Range(-2.6f, 2.6f) * h, Random.Range(0.8f, 3.2f) * h, 0f), Random.Range(0.03f, 0.055f) * h, Random.Range(0.6f, 1.1f), 0.9f, Random.value * 360f);
        }
    }
}
