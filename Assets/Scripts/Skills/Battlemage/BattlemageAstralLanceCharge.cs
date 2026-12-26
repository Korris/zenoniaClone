using UnityEngine;

namespace ZenoniaProto
{
    /// <summary>
    /// BM02 Astral Lance charge (Hybrid VFX, phase "Ngưng tụ", 0..BmLanceLaunchMs = 320 ms), driven by the cast timeline (ctx.BmFx.AgeMs, so it
    /// stays in step with the SkillTable launch): at the staff crystal
    ///   0..120    painted orbit ring (T04) fades / grows in 0.5 -> 1.0 x and turns slowly (face-on, it orbits the head of the staff);
    ///   40..200   painted gold crescent (T03) swings round the tip (opening towards the aim, +-25 deg) growing 0.6 -> 1.0 x;
    ///   60..300   a small spear (T01, 0.2 -> 0.75 x) extends from the staff tip forward (reveal tail -> tip), lilac flow; 25 ms flash at 300;
    ///   launch    everything fades in 110 ms (ring swells, crescent shrinks into the spear) while the flying spear takes over;
    /// painted gold stars (T06) are drawn in towards the tip all along. Follows the caster (the timeline host is on the feet).
    /// </summary>
    public sealed class BattlemageAstralLanceCharge : MonoBehaviour
    {
        const float Hh = BattlemageLook.H, FadeMs = 110f;

        BattlemageFxTimeline fx;
        SpriteRenderer ring, crescent, spear;
        MaterialPropertyBlock block;
        ParticleSystem stars;
        Vector2 tip, along;
        float aimDeg, launch, flow, lastAge, starDebt;

        public static void Spawn(SkillContext ctx, Vector2 tip, float screenDeg, float launchMs)
        {
            if (ctx.BmFx == null || !BattlemageAstralLanceArt.Ready) return;
            var go = new GameObject("BmAstralLanceCharge");
            go.transform.SetParent(ctx.BmFx.transform, false);
            var c = go.AddComponent<BattlemageAstralLanceCharge>();
            c.fx = ctx.BmFx; c.tip = tip; c.aimDeg = screenDeg; c.launch = launchMs;
            float a = screenDeg * Mathf.Deg2Rad;
            c.along = new Vector2(Mathf.Cos(a), Mathf.Sin(a));
            c.block = new MaterialPropertyBlock();
            c.ring = BattlemageAstralLanceArt.Renderer(go.transform, "Ring", BattlemageAstralLanceArt.Ring, -8);
            c.crescent = BattlemageAstralLanceArt.Renderer(go.transform, "Crescent", BattlemageAstralLanceArt.Crescent, -7);
            c.spear = BattlemageAstralLanceArt.Renderer(go.transform, "Spear", BattlemageAstralLanceArt.Spear, -9);
            c.stars = BattlemageAstralLanceArt.Particles(go.transform, "Stars", BattlemageAstralLanceArt.StarMat, 24, -6);
            c.lastAge = ctx.BmFx.AgeMs;
            c.LateUpdate();
        }

        void LateUpdate()
        {
            if (fx == null) { Destroy(gameObject); return; }
            float age = fx.AgeMs, dt = Mathf.Max(0f, (age - lastAge) * 0.001f);
            lastAge = age;
            if (age > launch + FadeMs) { Destroy(gameObject); return; }
            bool on = FeelConfig.FxOn;
            ring.enabled = crescent.enabled = spear.enabled = on;
            if (!on) return;
            flow -= 1.4f * dt;
            Vector3 feet = fx.transform.position, c = feet + new Vector3(tip.x, tip.y, 0f);
            float f = Mathf.Clamp01((age - launch) / FadeMs);          // 0 until the launch, then the hand-over fade
            float fadeOut = 1f - BattlemageAstralLanceArt.Smooth(f);

            // T04 ring: round the staff tip, turns slowly, swells while it fades at the launch
            float rIn = BattlemageAstralLanceArt.Smooth(age / 120f), rs = Mathf.Lerp(0.5f, 1f, rIn) * (1f + 0.25f * f) * 1.1f * Hh;
            Put(ring, c, Quaternion.Euler(0f, 0f, age * 0.22f), rs, rs * 0.85f);
            BattlemageAstralLanceArt.Apply(ring, block, 1f, 1f, 0f, 0f, 0f, 0f, rIn * fadeOut);

            // T03 crescent: swings +-25 deg round the tip, opening towards the aim, shrinks into the spear at the launch
            float cIn = BattlemageAstralLanceArt.Smooth((age - 40f) / 160f), cs = Mathf.Lerp(0.6f, 1f, cIn) * (1f - 0.3f * f) * 0.95f * Hh;
            Put(crescent, c + (Vector3)(along * 0.1f * Hh), Quaternion.Euler(0f, 0f, aimDeg + 25f * Mathf.Sin(age * 0.02f) * (1f - cIn * 0.5f)), cs, cs * 0.75f);
            BattlemageAstralLanceArt.Apply(crescent, block, 1f, 1f, 0f, 0f, 0f, 0f, Mathf.Clamp01(cIn * 1.4f) * fadeOut);

            // T01 small spear extending from the tip (pivot = its tip, so its tail stays near the staff: it grows forward)
            float sIn = BattlemageAstralLanceArt.Smooth((age - 60f) / 240f), sl = Mathf.Lerp(0.2f, 0.75f, sIn) * 2.75f * BattlemageAstralLanceArt.HeroH; // same length as the flying spear (user 23/12: it read tiny)
            Put(spear, c + (Vector3)(along * (0.2f + 0.9f * sIn) * Hh), Quaternion.Euler(0f, 0f, aimDeg), sl, sl / BattlemageAstralLanceArt.SpearAspect);
            BattlemageAstralLanceArt.Apply(spear, block, sIn, 1f, 0f, age > launch - 20f && age < launch + 5f ? 0.6f : 0f, 0.3f, flow, sIn * fadeOut);

            // T06 stars drawn in to the tip from a ring of ~1 H, ~60 / s while charging
            if (age < launch)
            {
                starDebt += dt * 55f;
                for (; starDebt >= 1f; starDebt -= 1f)
                {
                    float a = Random.Range(0f, Mathf.PI * 2f);
                    Vector3 off = new Vector3(Mathf.Cos(a), Mathf.Sin(a) * 0.8f, 0f) * Random.Range(0.7f, 1.1f) * Hh;
                    BattlemageAstralLanceArt.Emit(stars, c + off, -off * 4.5f, Random.Range(1.6f, 2.8f), 0.22f, 1f, Random.Range(0f, 360f));
                }
            }
        }

        static void Put(SpriteRenderer sr, Vector3 pos, Quaternion rot, float w, float h)
        {
            Transform t = sr.transform;
            t.position = pos; t.rotation = rot; t.localScale = new Vector3(w, h, 1f);
        }
    }
}
