using System.Collections.Generic;
using UnityEngine;
using ZenoniaProto.Rpg;
using Band = ZenoniaProto.ClericLightFx.Band;
using Role = ZenoniaProto.ClericLightLook.Role;

namespace ZenoniaProto
{
    /// <summary>
    /// BM07 Celestial Barrage (board .../Battlemage/BM07_Celestial_Barrage.png): a magic circle of 3.5 tiles on the chosen spot; 6 stars fall one after
    /// another inside it. Gameplay = SkillTable (Strike Circle 3.5, 6 ticks of 90 % from BmBarrageFirstMs every BmBarrageGapMs: every monster INSIDE
    /// the circle takes each tick, no need to be under the star). Star i (= tick i) lands at the zone centre + SkillScatter.InDisc(ctx.Seed, i,
    /// BmBarrageScatterTiles * ctx.Units) (the same point on server and clients), so the falls can be drawn ahead of the impact with StarPoint.
    /// Timeline: 0 CastStart (mark) -> SummonMs StarsReady -> per star: impact - FallLeadMs EachStarDrop, impact EachStarHit (OnStar) -> Recover.
    /// Picture (light toolkit quads + particles, ClericLightFx, all hosted under ctx.BmFx):
    ///  1 "Định vị" 0 ms: the zone (scatter + blast = 3.5 tiles) as a gold rim ring + violet rune ring + soft pool, a gold crescent on its top;
    ///    a target sigil at each landing point at the blast radius (gold ring, violet star sigil, gold 4-point star), dim until its star falls.
    ///  2 "Triệu hồi" SummonMs: a gold star with a violet halo and a tilted orbit ellipse pops in 3.2 H above (and up-left of) each landing point,
    ///    gold motes streaming into it.
    ///  3 "Giáng sao" impact - FallLeadMs: the star streaks down onto its point (BattlemageCelestialBarrageFallingStar, violet trail); its sigil
    ///    flares; on the impact (OnStar): flash, gold 4-point star, gold + violet rings to the blast edge, gold ground rays, sparks, light shake.
    ///  4 "Dư âm" Recover: gold / violet motes drift down over the circle while the rings and sigils fade.
    /// </summary>
    public static class BattlemageCelestialBarrageFx
    {
        public const float SummonMs = 350f, FallLeadMs = 260f, RecoverAfterMs = 300f;
        const float SkyH = 3.2f; // hanging height of the stars, in hero heights

        static ClericLightLook.Pal Astral { get { return BattlemageLook.Astral; } }
        static ClericLightLook.Pal Gold { get { return BattlemageLook.Star; } }

        public static float ImpactMs(int i) { return SkillTable.BmBarrageFirstMs + i * SkillTable.BmBarrageGapMs; }

        /// <summary>Where star `i` lands (world units).</summary>
        public static Vector2 StarPoint(SkillContext ctx, SkillEffect zone, int i)
        {
            float dx, dy;
            SkillScatter.InDisc(ctx.Seed, i, SkillTable.BmBarrageScatterTiles * ctx.Units, out dx, out dy);
            return SkillAim.PlacedCentre(ctx, zone, ctx.Feet) + new Vector2(dx, dy);
        }

        /// <summary>Where star `i` hangs before it falls, relative to its landing point on the ground (up-left, as on the board).</summary>
        static Vector2 SkyShift(int i) { return new Vector2((-0.85f + 0.15f * (i % 3 - 1)) * BattlemageLook.H, 0f); }

        public static void Cast(SkillContext ctx)
        {
            int stars = SkillTable.BmBarrageStars;
            float recover = ImpactMs(stars - 1) + RecoverAfterMs;
            BattlemageFxTimeline t = ctx.BmFx = BattlemageFxTimeline.Begin(ctx, "CelestialBarrage", recover + 900f, false, ctx.Ground);
            // SFX CastStart: AK_SFX_BM07_mark (0.6 s)
            BattlemageSfx.Play(ctx, BattlemageSfx.BarrageMark);
            // VFX phases 1, 2 and 4 are laid out ahead on one timeline (same game clock as `t`); the falls are cued below, the bursts are OnStar.
            SkillEffect rain = RainOf(ctx.Def);
            // Hybrid VFX (23/12/2026, default): painted sprites + shader per real hit (BattlemageCelestialBarrageHybridFx); `--barrage-old` keeps the old picture
            bool hybrid = !BattlemageCelestialBarrageArt.UseOld;
            if (hybrid) BattlemageCelestialBarrageHybridFx.Cast(ctx, t, rain);
            ClericLightFx fx = !hybrid && rain != null && BattlemageEclipseCataclysmLook.Drawable ? Paint(ctx, rain, recover) : null;
            t.At(SummonMs, () =>
            {
                // SFX StarsReady: AK_SFX_BM07_summon (0.9 s)
                BattlemageSfx.Play(ctx, BattlemageSfx.BarrageSummon);
            });
            for (int i = 0; i < stars; i++)
            {
                int star = i;
                t.At(ImpactMs(star) - FallLeadMs, () =>
                {
                    // SFX EachStarDrop: AK_SFX_BM07_fall v01-v03 (0.5 s)
                    BattlemageSfx.Play(ctx, BattlemageSfx.BarrageFall, 0.7f);
                    // VFX phase 3: the star leaves the spot it hung at (painted until now) and streaks down onto its point over FallLeadMs
                    if (fx != null)
                        BattlemageCelestialBarrageFallingStar.Launch(t.transform, StarPoint(ctx, rain, star), SkyShift(star), SkyH * BattlemageLook.H, FallLeadMs, fx.Dim);
                });
            }
            t.At(recover, () =>
            {
                // SFX Recover: AK_SFX_BM07_fade (0.8 s)
                BattlemageSfx.Play(ctx, BattlemageSfx.BarrageFade);
            });
        }

        /// <summary>
        /// Damage tick `tick` (SkillEffects.Strike, 6 of them, every monster inside the 3.5 tile circle is hit): star `tick` lands now at StarPoint.
        /// `hit` = monsters inside the circle (empty = nobody). The hybrid impact picture is drawn by BattlemageCelestialBarrageStarFx on the same real
        /// hit time; every landing shakes the own caster's screen.
        /// </summary>
        public static void OnTick(SkillContext ctx, SkillEffect zone, Vector2 centre, List<Monster> hit, int tick)
        {
            // V2: every star shakes by its own weight (0.75 .. 1.75 x), the 6th = the finisher, strongest
            float shake = BattlemageCelestialBarrageArt.UseV2 ? BattlemageCelestialBarrageMeteorFx.Shake[Mathf.Clamp(tick, 0, BattlemageCelestialBarrageMeteorFx.Shake.Length - 1)] : 1f;
            BattlemageSkills.Punch(ctx, 0.14f * shake, hit.Count > 0 ? (tick == SkillTable.BmBarrageStars - 1 ? 45f : 30f) : 0f);
            if (BattlemageCelestialBarrageArt.UseOld && BattlemageEclipseCataclysmLook.Drawable) Burst(ctx, StarPoint(ctx, zone, tick));
            if (hit.Count == 0) return;
            // SFX EachStarHit: AK_SFX_BM07_impact v01-v03 (0.6 s), only when the star struck something
            BattlemageSfx.Play(ctx, BattlemageSfx.BarrageImpact, BattlemageSfx.HitVolume);
        }

        static SkillEffect RainOf(SkillDef def)
        {
            foreach (SkillEffect e in def.Effects) if (e.Kind == EffectKind.Strike) return e; // the zone's tick effect
            return null;
        }

        /// <summary>Phases 1, 2 and 4, timed from the cast (ms 0), around the rain centre.</summary>
        static ClericLightFx Paint(SkillContext ctx, SkillEffect rain, float recover)
        {
            float H = BattlemageLook.H, u = ctx.Units, zone = SkillTable.BmBarrageZoneTiles * u, dz = 2f * zone, db = 2f * (SkillTable.BmBarrageZoneTiles - SkillTable.BmBarrageScatterTiles) * u, end = recover + 800f;
            Vector2 centre = SkillAim.PlacedCentre(ctx, rain, ctx.Feet);
            HeroController hero = ctx.Body.Hero;
            float dim = ClericLightFx.DimFor(hero, null);

            // caster: a small violet flash at the raised staff
            BattlemageEclipseCataclysmLook.Host(ctx, "BmBarrageCast", ctx.Feet, hero, 500f, dim)
                .Upright(BattlemageLook.Flash(Astral), Band.Front, false, 0f, 450f, 0.4f * H, 1.1f * H, 0.4f * H, 1.1f * H, 0.6f, new Vector2(0.3f * H, 0.8f * H), 2).Kind(LayerKind.Glow);

            ClericLightFx fx = BattlemageEclipseCataclysmLook.Host(ctx, "BmCelestialBarrage", centre, null, end, dim);
            // phase 1: the zone
            fx.Ground(BattlemageLook.Fill(Astral), 0f, end, dz * 0.8f, dz * 1.02f, 0.9f).Env(200f, 600f).Kind(LayerKind.Glow)
              .Ground(BattlemageLook.Ring(Gold), 0f, end, dz * 0.9f / 0.78f, dz / 0.78f, 0.8f, ClericLightFx.Squash, 0f, 5).Reveal(320f).Env(60f, 600f)
              .Ground(BattlemageLook.M(ClericLightLook.RuneRing, Astral, Role.Arc), 60f, end, dz * 0.8f / 0.955f, dz * 0.92f / 0.955f, 0.6f, ClericLightFx.Squash, 14f, 5).Reveal(360f).Arc(2.2f, 0f, 3).Env(60f, 600f).Kind(LayerKind.Detail)
              .Ground(BattlemageEclipseCataclysmLook.Crescent(Gold), 200f, end, 0.4f * H, 0.8f * H, 0.9f, ClericLightFx.Squash, 0f, 8, ClericLightFx.GroundRing(Mathf.PI * 0.5f, zone)).Turn(0f).Pop(240f).Env(0f, 600f).Kind(LayerKind.Detail);

            int stars = SkillTable.BmBarrageStars;
            Vector2[] hang = new Vector2[stars];
            for (int i = 0; i < stars; i++)
            {
                Vector2 p = StarPoint(ctx, rain, i) - centre;
                float t0 = 60f + 70f * i, imp = ImpactMs(i), drop = imp - FallLeadMs, t1 = recover + 600f, peak = imp + 160f;
                // phase 1: target sigil at the blast radius, at ~55 % until its star falls, flares on the impact, then holds ~30 %
                fx.Ground(BattlemageLook.Ring(Gold), t0, t1, 0.4f * db, db / 0.78f, 0.85f, ClericLightFx.Squash, 0f, 6, p).Reveal(260f).Env(60f, 500f).Phases(drop - t0, peak - t0, 0.6f, 0.35f)
                  .Ground(BattlemageLook.M(ClericLightLook.SigilStar, Astral, Role.Line), t0 + 40f, t1, 0.5f * db, 0.82f * db, 0.8f, ClericLightFx.Squash, 40f, 7, p).Reveal(300f).Env(60f, 500f).Phases(drop - t0 - 40f, peak - t0 - 40f, 0.55f, 0.3f)
                  .Ground(BattlemageLook.Glyph(ClericLightLook.Star, Gold), t0 + 80f, t1, 0.15f * db, 0.34f * db, 0.9f, ClericLightFx.Squash, 0f, 8, p).Turn(0f).Pop(200f).Env(0f, 500f).Phases(drop - t0 - 80f, peak - t0 - 80f, 0.6f, 0.35f);
                // phase 2: the star crystallises SkyH up (stands over its real ground point on the 2.5D maps), until it starts to fall
                float sky = SkyH * H, a0 = SummonMs + 70f * i;
                hang[i] = p + SkyShift(i) + new Vector2(0f, sky);
                fx.Upright(BattlemageLook.Flash(Astral), Band.Over, false, a0, drop, 0.3f * H, 1.4f * H, 0.3f * H, 1.4f * H, 0.7f, hang[i], 1).Floor(sky).Pop(260f).Env(0f, 30f).Kind(LayerKind.Glow)
                  .Upright(BattlemageLook.Ring(Astral), Band.Over, false, a0 + 40f, drop, 0.6f * H, 1.6f * H, 0.2f * H, 0.45f * H, 0.65f, hang[i], 2).Floor(sky).Turn(-14f).Pop(300f).Env(0f, 30f).Kind(LayerKind.Detail)
                  .Upright(BattlemageLook.Glyph(ClericLightLook.Star, Gold), Band.Over, false, a0, drop, 0.2f * H, 0.9f * H, 0.2f * H, 0.9f * H, 0.95f, hang[i], 3).Floor(sky).Pop(220f).Env(0f, 30f);
            }
            Color gold = Gold.Light, violet = Astral.Light;
            fx.At(SummonMs, f => { for (int i = 0; i < stars; i++) BattlemageLook.Converge(f, centre + hang[i], 5, 0.9f * H, 320f, 1.4f, 2.6f, BattlemageLook.A(gold, 0.85f), true); });
            // phase 4: motes drifting down over the circle
            fx.At(recover, f =>
            {
                int n = f.Count(18);
                for (int i = 0; i < n; i++)
                {
                    Vector2 at = centre + ClericLightFx.GroundRing(Random.value * Mathf.PI * 2f, zone * Mathf.Sqrt(Random.value)) + new Vector2(0f, Random.Range(0.4f, 2.2f) * H);
                    f.Emit(i % 2 == 0, at, new Vector2(Random.Range(-3f, 3f), -Random.Range(6f, 12f)), Random.Range(1.6f, 3f), BattlemageLook.A(i % 3 == 0 ? gold : violet, 0.7f), Random.Range(0.9f, 1.4f));
                }
            });
            return fx;
        }

        /// <summary>One star's impact at `at` (blast = zone - scatter tiles): flash, gold star, rings to the blast edge, ground rays, sparks.</summary>
        static void Burst(SkillContext ctx, Vector2 at)
        {
            float H = BattlemageLook.H, br = Mathf.Max(8f, (SkillTable.BmBarrageZoneTiles - SkillTable.BmBarrageScatterTiles) * ctx.Units), d = 2f * br;
            Vector2 lift = new Vector2(0f, 0.35f * H);
            ClericLightFx fx = BattlemageEclipseCataclysmLook.Host(ctx, "BmBarrageStar", at, null, 700f, ClericLightFx.DimFor(ctx.Body.Hero, null));
            fx.Ground(BattlemageLook.Fill(Astral), 0f, 650f, d * 0.7f, d * 1.1f, 1f).Env(20f, 450f).Kind(LayerKind.Glow)
              .Ground(BattlemageLook.Ring(Gold), 0f, 260f, 0.3f * H, d / 0.78f, 0.95f, ClericLightFx.Squash, 0f, 9).Env(0f, 120f)
              .Ground(BattlemageLook.Ring(Astral), 40f, 380f, 0.3f * H, d * 0.9f / 0.78f, 0.8f, ClericLightFx.Squash, 0f, 8).Env(0f, 180f)
              .Ground(SkillLightMaterials.M("war-burst", Gold, Role.Line), 0f, 420f, d * 0.5f, d * 1.05f, 0.85f, ClericLightFx.Squash, 0f, 7).Turn(Random.value * 360f).Env(10f, 260f)
              .Upright(BattlemageLook.Flash(Astral), Band.Over, false, 0f, 220f, 0.5f * H, 2f * H, 0.5f * H, 2f * H, 0.9f, lift, 4)
              .Upright(BattlemageLook.Glyph(ClericLightLook.Star, Gold), Band.Over, false, 10f, 320f, 0.4f * H, 1.4f * H, 0.4f * H, 1.4f * H, 0.85f, lift, 5).Turn(0f).Pop(140f).Kind(LayerKind.Detail);
            Color gold = Gold.Light, violet = BattlemageLook.A(Astral.Light, 0.8f);
            fx.At(0f, f => f.Ring(true, at + lift, 12, br * 2.4f, 1.8f, 3.2f, gold, 0.45f))
              .At(0f, f => f.Ring(false, at + lift * 0.5f, 8, br * 1.6f, 2f, 3.2f, violet, 0.4f));
        }
    }
}
