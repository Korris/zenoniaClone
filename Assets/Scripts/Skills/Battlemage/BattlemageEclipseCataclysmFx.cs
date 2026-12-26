using System.Collections.Generic;
using UnityEngine;
using ZenoniaProto.Rpg;
using Band = ZenoniaProto.ClericLightFx.Band;
using Role = ZenoniaProto.ClericLightLook.Role;

namespace ZenoniaProto
{
    /// <summary>
    /// BM08 Eclipse Cataclysm (ultimate, board .../Battlemage/BM08_Eclipse_Cataclysm.png): a celestial seal opens on the chosen spot, a dark eclipse
    /// forms above and a giant pillar of astral magic crashes down: radius 4.5 tiles, 500 % in 5 ticks, launches (knock-up; bosses immune).
    /// Gameplay = SkillTable (tick 0: Finisher Circle strike at BmEclipseHitMs, 100 %, Launch; then 4 plain 100 % ticks every BmEclipseTickGapMs).
    /// Timeline: 0 CastStart (seal) -> BmEclipseFormMs EclipseForm -> BmEclipseHitMs Hit (OnStrike) -> AfterglowMs Recover.
    /// Picture (light toolkit quads + particles, ClericLightFx, all hosted under ctx.BmFx):
    ///  1 "Khai ấn" 0 ms: seal at the real radius (gold rim ring = the 4.5-tile edge, violet rune ring, gold star sigil, 4-point star in the centre,
    ///    4-point stars N / S on the rim, crescents E / W), drawing itself in; a small violet charge on the caster.
    ///  2 "Nhật thực" FormMs: 4.6 H above the centre a dark violet orb with a gold corona ring, a gold-lit crescent edge and two tilted orbit
    ///    ellipses pops in; gold / violet motes stream into it; the seal sits at ~60 % brightness.
    ///  3 "Sụp đổ" HitMs: a violet beam pours down from the orb in the last 140 ms and becomes the standing pillar on the hit (OnStrike: white-violet
    ///    flash, gold starburst, gold + violet shockwaves to the rim, ground star rays, 10 lavender crystals bursting out, sparks; camera slam).
    ///  4 "Dư chấn" AfterglowMs: a wide gold star ring spreads past the rim, motes rise over the circle, the seal fades out.
    /// </summary>
    public static class BattlemageEclipseCataclysmFx
    {
        /// <summary>Time the 4 extra damage ticks add after the slam (the held beam / burst lasts this much longer).</summary>
        public const float ExtraTicksMs = SkillTable.BmEclipseExtraTicks * SkillTable.BmEclipseTickGapMs;
        public const float AfterglowMs = SkillTable.BmEclipseHitMs + 450f + ExtraTicksMs;
        const float OrbHeightH = 4.6f, EndAfterMs = 1100f;

        static ClericLightLook.Pal Astral { get { return BattlemageLook.Astral; } }
        static ClericLightLook.Pal Gold { get { return BattlemageLook.Star; } }

        public static void Cast(SkillContext ctx)
        {
            BattlemageFxTimeline t = ctx.BmFx = BattlemageFxTimeline.Begin(ctx, "EclipseCataclysm", AfterglowMs + 1300f, false, ctx.Ground);
            // SFX CastStart: AK_SFX_BM08_seal (0.9 s)
            BattlemageSfx.Play(ctx, BattlemageSfx.EclipseSeal);
            // VFX phases 1, 2, the pillar's descent of 3 and 4 are laid out ahead on one timeline (same game clock as `t`); the impact is OnStrike.
            // 23/12/2026 Hybrid VFX (painted sprites + shader, BattlemageEclipseCataclysmHybrid) is the default; `--eclipse-old` (or missing art) = the old light-toolkit picture
            if (BattlemageEclipseCataclysmLook.Drawable) { if (!PaintHybrid(ctx)) Paint(ctx); }
            t.At(SkillTable.BmEclipseFormMs, () =>
            {
                // SFX EclipseForm: AK_SFX_BM08_eclipse (1.2 s)
                BattlemageSfx.Play(ctx, BattlemageSfx.EclipseForm);
            });
            t.At(AfterglowMs, () =>
            {
                // SFX Recover: AK_SFX_BM08_afterglow (1.2 s)
                BattlemageSfx.Play(ctx, BattlemageSfx.EclipseAfterglow);
            });
        }

        /// <summary>
        /// A damage tick (SkillEffects.Strike): tick 0 = the pillar lands at BmEclipseHitMs (`hit` = monsters inside 4.5 tiles, all launched);
        /// ticks 1..BmEclipseExtraTicks follow every BmEclipseTickGapMs (plain hits): only a lighter screen shake, the picture pulses by its own clock.
        /// </summary>
        public static void OnStrike(SkillContext ctx, SkillEffect e, Vector2 center, List<Monster> hit, int tick)
        {
            if (tick > 0)
            {
                BattlemageSkills.Punch(ctx, Mathf.Max(0.1f, 0.24f - 0.03f * tick), 0f); // lighter than the slam (0.5) and getting weaker
                return;
            }
            // SFX Hit: AK_SFX_BM08_beam_impact (1.15 s): the spell's own explosion, plays even when nothing was struck (lead's call)
            BattlemageSfx.Play(ctx, BattlemageSfx.EclipseBeamImpact, 1f);
            BattlemageEclipseCataclysmHybrid hy = ctx.BmFx != null ? ctx.BmFx.GetComponentInChildren<BattlemageEclipseCataclysmHybrid>() : null;
            if (hy != null) hy.Strike(ctx.BmFx.AgeMs); // new picture: the beam / burst / shockwave follow the real hit
            else if (BattlemageEclipseCataclysmLook.Drawable) BattlemageEclipseCataclysmImpact.Play(ctx, e, center);
            if (ctx.Body.IsLocal) { CameraFollow.KickDown(5f, 260f); CameraFollow.SkillZoomPulse(0.035f, 220f); } // the slam, own caster only
            if (hit.Count == 0) return;
            BattlemageSkills.Punch(ctx, 0.5f, 80f); // ultimate hit feel (own caster): shake + short hit-stop
        }

        static SkillEffect StrikeOf(SkillDef def)
        {
            foreach (SkillEffect e in def.Effects) if (e.Kind == EffectKind.Strike) return e;
            return null;
        }

        /// <summary>The hybrid picture (painted sprites + shader): caster charge as before, the seal / eclipse / beam / burst from BattlemageEclipseCataclysmHybrid,
        /// plus the gathering motes (gold at H-450, violet at H-100) streaming into the eclipse while it is held. False = not available, draw the old one.</summary>
        static bool PaintHybrid(SkillContext ctx)
        {
            SkillEffect e = StrikeOf(ctx.Def);
            if (e == null || !BattlemageEclipseCataclysmArt.Ready) return false;
            float H = BattlemageLook.H, R = e.Radius * ctx.Units, form = SkillTable.BmEclipseFormMs, hit = SkillTable.BmEclipseHitMs;
            Vector2 centre = ctx.Ground ?? (ctx.Feet + ctx.Dir * e.Range * ctx.Units);
            float dim = ClericLightFx.DimFor(ctx.Body.Hero, null);
            Charge(ctx, form, dim);
            ClericLightFx fx = BattlemageEclipseCataclysmLook.Host(ctx, "BmEclipseCataclysm", centre, null, hit + 900f + ExtraTicksMs, dim);
            if (BattlemageEclipseCataclysmHybrid.Spawn(fx, centre, R, hit) == null) return false;
            Vector2 at = centre + new Vector2(0f, OrbHeightH * H);
            float s = Mathf.Min(1f, hit / 700f);
            fx.At(hit - 450f * s, f => BattlemageLook.Converge(f, at, 14, 2.2f * H, 600f * s, 1.6f, 3f, BattlemageLook.A(Gold.Light, 0.85f), true))
              .At(hit - 200f * s, f => BattlemageLook.Converge(f, at, 12, 1.8f * H, 350f * s, 1.4f, 2.6f, BattlemageLook.A(Astral.Light, 0.8f), false));
            return true;
        }

        /// <summary>The caster's short violet charge (glow behind + a small rune ring at the feet) until the eclipse forms.</summary>
        static void Charge(SkillContext ctx, float form, float dim)
        {
            float H = BattlemageLook.H;
            BattlemageEclipseCataclysmLook.Host(ctx, "BmEclipseCharge", ctx.Feet, ctx.Body.Hero, form + 200f, dim)
                .Upright(BattlemageLook.Flash(Astral), Band.Behind, false, 0f, form + 200f, 0.8f * H, 1.8f * H, 1f * H, 2f * H, 0.55f, new Vector2(0f, 0.5f * H), -1).Env(150f, 200f).Kind(LayerKind.Glow)
                .Ground(BattlemageLook.M(ClericLightLook.RuneRing, Astral, Role.Arc), 0f, form + 150f, 1f * H, 1.6f * H, 0.8f, ClericLightFx.Squash, 90f, 5).Reveal(220f).Arc(6f, 0f, 3).Env(60f, 200f);
        }

        /// <summary>Phases 1, 2, the descending beam and 4, timed from the cast (ms 0).</summary>
        static void Paint(SkillContext ctx)
        {
            SkillEffect e = StrikeOf(ctx.Def);
            if (e == null) return;
            float H = BattlemageLook.H, R = e.Radius * ctx.Units;
            float form = SkillTable.BmEclipseFormMs, hit = SkillTable.BmEclipseHitMs, after = AfterglowMs, end = after + EndAfterMs;
            Vector2 centre = ctx.Ground ?? (ctx.Feet + ctx.Dir * e.Range * ctx.Units);
            float dim = ClericLightFx.DimFor(ctx.Body.Hero, null);

            // Caster: a short violet charge (glow behind + a small rune ring at the feet) until the eclipse forms.
            Charge(ctx, form, dim);

            ClericLightFx fx = BattlemageEclipseCataclysmLook.Host(ctx, "BmEclipseCataclysm", centre, null, end, dim);
            Seal(fx, R, hit, end);
            Eclipse(fx, centre, form, hit);
            Descent(fx, hit);
            Afterglow(fx, centre, R, after);
        }

        /// <summary>Phase 1: the seal on the ground at the gameplay radius; it dims to ~60 % while the eclipse charges, flares on the hit.</summary>
        static void Seal(ClericLightFx fx, float R, float hit, float end)
        {
            float H = BattlemageLook.H, d = 2f * R, outMs = 700f, flare = 260f;
            fx.Ground(BattlemageLook.Fill(Astral), 0f, end, d * 0.5f, d * 1.05f, 1f).Env(250f, outMs).Phases(hit, hit + flare, 0.6f, 0.55f).Kind(LayerKind.Glow)
              .Ground(BattlemageLook.Ring(Gold), 0f, end, d * 0.75f / 0.78f, d / 0.78f, 0.85f, ClericLightFx.Squash, 0f, 5).Reveal(420f).Env(60f, outMs).Phases(hit, hit + flare, 0.7f, 0.5f)
              .Ground(BattlemageLook.M(ClericLightLook.RuneRing, Astral, Role.Arc), 40f, end, d * 0.6f / 0.955f, d * 0.88f / 0.955f, 0.75f, ClericLightFx.Squash, 10f, 6).Reveal(480f).Arc(1.6f, 0f, 4).Env(60f, outMs).Phases(hit - 40f, hit + flare - 40f, 0.65f, 0.5f)
              .Ground(BattlemageLook.M(ClericLightLook.SigilStar, Gold, Role.Line), 120f, end, d * 0.4f, d * 0.62f, 0.7f, ClericLightFx.Squash, -8f, 7).Reveal(500f).Env(60f, outMs).Phases(hit - 120f, hit + flare - 120f, 0.65f, 0.5f)
              .Ground(BattlemageLook.M(ClericLightLook.Compass, Astral, Role.Line), 160f, end, d * 0.18f, d * 0.3f, 0.6f, ClericLightFx.Squash, 16f, 7).Reveal(400f).Env(60f, outMs).Kind(LayerKind.Detail)
              .Ground(BattlemageLook.Glyph(ClericLightLook.Star, Gold), 220f, end, 0.3f * H, 1.3f * H, 0.95f, ClericLightFx.Squash, 0f, 8).Turn(0f).Pop(260f).Env(0f, outMs).Phases(hit - 220f, hit + flare - 220f, 0.7f, 0.5f);
            // Cardinal marks of the board: big 4-point stars on the rim N / S, crescents just inside it W "(" / E ")".
            for (int k = 0; k < 2; k++)
            {
                float ts = 300f + 60f * k, tc = 330f + 60f * k;
                Vector2 ns = ClericLightFx.GroundRing(k == 0 ? Mathf.PI * 0.5f : -Mathf.PI * 0.5f, R * 0.97f);
                Vector2 ew = ClericLightFx.GroundRing(k == 0 ? Mathf.PI : 0f, R * 0.8f);
                fx.Ground(BattlemageLook.Glyph(ClericLightLook.Star, Gold), ts, end, 0.3f * H, 1.1f * H, 0.95f, ClericLightFx.Squash, 0f, 9, ns).Turn(0f).Pop(240f).Env(0f, outMs).Phases(hit - ts, hit + flare - ts, 0.75f, 0.5f)
                  .Ground(BattlemageEclipseCataclysmLook.Crescent(Gold), tc, end, 0.3f * H, 1.3f * H, 0.9f, ClericLightFx.Squash, 0f, 9, ew).Turn(k == 0 ? 0f : 180f).Pop(260f).Env(0f, outMs).Phases(hit - tc, hit + flare - tc, 0.75f, 0.5f);
            }
        }

        /// <summary>Phase 2: the eclipse 4.6 H above the centre (stands over the real ground point on the 2.5D maps), from FormMs to just after the hit.</summary>
        static void Eclipse(ClericLightFx fx, Vector2 centre, float form, float hit)
        {
            float H = BattlemageLook.H, oh = OrbHeightH * H, o1 = hit + 260f;
            Vector2 orb = new Vector2(0f, oh);
            fx.Upright(BattlemageLook.Flash(Gold), Band.Over, false, form, o1, 1f * H, 3.4f * H, 1f * H, 3.4f * H, 0.75f, orb, 0).Floor(oh).Pop(450f).Env(120f, 220f).Kind(LayerKind.Glow)
              .Upright(BattlemageLook.Ring(Astral), Band.Over, false, form + 80f, o1, 1.4f * H, 3.6f * H, 0.4f * H, 0.95f * H, 0.7f, orb, 1).Floor(oh).Turn(-10f).Pop(420f).Env(80f, 200f).Kind(LayerKind.Detail)
              .Upright(BattlemageLook.Ring(Gold), Band.Over, false, form + 20f, o1, 1.2f * H, 2.5f * H, 1.2f * H, 2.5f * H, 0.95f, orb, 2).Floor(oh).Pop(400f).Env(60f, 200f)
              .Upright(BattlemageEclipseCataclysmLook.Orb(), Band.Over, false, form + 40f, o1, 0.8f * H, 2f * H, 0.8f * H, 2f * H, 1f, orb, 3).Floor(oh).Pop(450f).Env(60f, 200f)
              .Upright(BattlemageEclipseCataclysmLook.Crescent(Gold), Band.Over, false, form + 120f, o1, 1f * H, 2.05f * H, 1f * H, 2.05f * H, 0.85f, orb, 4).Floor(oh).Turn(135f).Pop(400f).Env(80f, 200f)
              .Upright(BattlemageLook.Ring(Gold), Band.Over, false, form + 140f, o1, 1.8f * H, 3.1f * H, 0.35f * H, 0.7f * H, 0.55f, orb, 5).Floor(oh).Turn(12f).Pop(420f).Env(80f, 200f).Kind(LayerKind.Detail);
            Vector2 at = centre + orb;
            fx.At(form, f => BattlemageLook.Converge(f, at, 16, 1.8f * H, 700f, 1.6f, 3f, BattlemageLook.A(Gold.Light, 0.85f), true))
              .At(form + 450f, f => BattlemageLook.Converge(f, at, 12, 1.5f * H, 500f, 1.4f, 2.6f, BattlemageLook.A(Astral.Light, 0.8f), false))
              .At(hit - 140f, f => f.Ring(true, at, 12, 1.6f * H, 1.8f, 3f, Gold.Light, 0.4f));
        }

        /// <summary>Phase 3 lead-in: in the last 140 ms the beam pours down from the orb (its top stays at the orb, its foot drops to the ground).</summary>
        static void Descent(ClericLightFx fx, float hit)
        {
            float H = BattlemageLook.H, oh = OrbHeightH * H, t0 = hit - 140f;
            // centred quad: height 0.2 H -> oh while its centre drops oh -> oh / 2 on the same ease, so its top stays put
            fx.Upright(BattlemageEclipseCataclysmLook.Pillar(), Band.Over, false, t0, hit + 20f, 0.9f * H, 1.6f * H, 0.2f * H, oh, 0.95f, new Vector2(0f, oh), 2).Floor(oh).Rise(-0.5f * oh).Env(0f, 30f)
              .Upright(ClericLightLook.Column(ClericLightLook.Spirit), Band.Over, false, t0, hit + 20f, 0.3f * H, 0.6f * H, 0.2f * H, oh, 0.9f, new Vector2(0f, oh), 3).Floor(oh).Rise(-0.5f * oh).Env(0f, 30f);
        }

        /// <summary>Phase 4: the star shockwave spreads past the rim and fades; motes rise over the circle.</summary>
        static void Afterglow(ClericLightFx fx, Vector2 centre, float R, float after)
        {
            float H = BattlemageLook.H, d = 2f * R;
            fx.Ground(BattlemageLook.Ring(Gold), after, after + 720f, d * 0.5f, d / 0.78f * 1.1f, 0.75f, ClericLightFx.Squash, 0f, 10).Env(60f, 460f)
              .Ground(BattlemageLook.Ring(Astral), after + 80f, after + 820f, d * 0.3f, d / 0.78f, 0.65f, ClericLightFx.Squash, 0f, 10).Env(60f, 480f)
              .Ground(BattlemageLook.M(ClericLightLook.SigilStar, Gold, Role.Line), after, after + 900f, d * 0.62f, d * 0.8f, 0.4f, ClericLightFx.Squash, 20f, 7).Env(80f, 600f).Kind(LayerKind.Detail);
            Color gold = Gold.Light, violet = Astral.Light;
            fx.At(after, f =>
            {
                int n = f.Count(22);
                for (int i = 0; i < n; i++)
                {
                    Vector2 p = centre + ClericLightFx.GroundRing(Random.value * Mathf.PI * 2f, R * Mathf.Sqrt(Random.value)) + new Vector2(0f, Random.Range(0.1f, 0.6f) * H);
                    f.Emit(i % 2 == 0, p, new Vector2(Random.Range(-3f, 3f), Random.Range(8f, 16f)), Random.Range(1.6f, 3.2f), BattlemageLook.A(i % 3 == 0 ? violet : gold, 0.75f), Random.Range(0.8f, 1.3f));
                }
            });
        }
    }
}
