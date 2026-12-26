using System.Collections.Generic;
using UnityEngine;
using ZenoniaProto.Rpg;

namespace ZenoniaProto
{
    /// <summary>
    /// BM04 Moon Prison (board .../Battlemage/BM04_Moon_Prison.png): a lunar cage on the chosen spot, radius 2.5 tiles, holds every monster inside
    /// for 2 s (Stun; bosses: slowed instead). No damage. Gameplay = SkillTable (status-only Circle strike at BmPrisonLockMs, Stun BmPrisonHoldMs).
    /// Timeline: 0 CastStart (mark) -> BmPrisonLockMs FieldStart (rise, OnStrike) -> FieldActive loop BmPrisonHoldMs -> FieldEnd (release).
    /// Picture (light FX toolkit: ClericLightFx shader quads + particles; lunar violet + gold):
    ///  1 "Đánh dấu" 0 .. lock: a gold lunar rune ring draws itself in on the real radius at the chosen spot, violet star sigil inside, gold
    ///    crescents on its four compass points, gold stars between them;
    ///  2-4 from the lock: BattlemageMoonPrisonCageFx (crescent pillars rise, dome + moon hold, the barrier cracks into shards and stars).
    /// </summary>
    public static class BattlemageMoonPrisonFx
    {
        /// <summary>Lunar violet of the cage (deep violet rim: reads on snow and sand) and the Battlemage gold.</summary>
        internal static readonly ClericLightLook.Pal Lunar = new ClericLightLook.Pal("BmLunar", 0xC08BFF, 0xEBD9FF, 0xFFF8FF, 0x6A3FB8, new Color(0.12f, 0.06f, 0.22f));
        internal static ClericLightLook.Pal Gold { get { return BattlemageLook.Star; } }

        public static void Cast(SkillContext ctx)
        {
            ctx.BmFx = BattlemageFxTimeline.Begin(ctx, "MoonPrison", SkillTable.BmPrisonLockMs + SkillTable.BmPrisonHoldMs + 800f, false, ctx.Ground);
            // SFX CastStart: AK_SFX_BM04_mark (0.65 s)
            BattlemageSfx.Play(ctx, BattlemageSfx.PrisonMark);
            if (ElementLightLook.Active) Mark(ctx, ctx.Ground ?? ctx.Feet);
        }

        /// <summary>The cage locks (SkillEffects.Strike at BmPrisonLockMs). `hit` = monsters now held (empty: the cage still rises and holds).</summary>
        public static void OnStrike(SkillContext ctx, SkillEffect e, Vector2 center, List<Monster> hit)
        {
            BattlemageFxTimeline t = ctx.BmFx;
            // SFX FieldStart: AK_SFX_BM04_rise (0.85 s)
            BattlemageSfx.Play(ctx, BattlemageSfx.PrisonRise);
            // SFX FieldActive: AK_SFX_BM04_hold loop for the hold time
            AudioSource hold = BattlemageSfx.Loop(ctx, BattlemageSfx.PrisonHold, SkillTable.BmPrisonHoldMs / 1000f);
            // phases 2-4 on the cage's own clock (0 = now = the lock; release at BmPrisonHoldMs, same ms as the FieldEnd cue below)
            if (ElementLightLook.Active) BattlemageMoonPrisonCageFx.Build(ctx, e.Radius * ctx.Units, center, new List<Monster>(hit)); // copy: `hit` is reused
            if (t == null) return;
            float endAt = t.AgeMs + SkillTable.BmPrisonHoldMs;
            t.ExtendTo(endAt + 800f);
            t.At(endAt, () =>
            {
                BattlemageSfx.Stop(hold);
                // SFX FieldEnd: AK_SFX_BM04_release (0.65 s)
                BattlemageSfx.Play(ctx, BattlemageSfx.PrisonRelease);
            });
        }

        /// <summary>Phase 1 at the chosen spot: the rune ring is drawn in by the lock, then the cage's own ring takes over (short cross-fade).</summary>
        static void Mark(SkillContext ctx, Vector2 at)
        {
            float lockMs = SkillTable.BmPrisonLockMs, r = RadiusUnits(ctx), d = 2f * r, end = lockMs + 150f;
            var fx = ClericLightFx.Create("BmPrisonMark", at, null, end, ClericLightFx.DimFor(ctx.Body.Hero, null));
            fx.Ground(BattlemageLook.Fill(Lunar), 0f, end, d * 0.3f, d, 0.75f).Env(120f, 150f).Kind(LayerKind.Glow)
              .Ground(SkillLightMaterials.M(ClericLightLook.RuneRing, Gold, ClericLightLook.Role.Line), 0f, end, d / 0.96f, d / 0.96f, 0.95f, ClericLightFx.Squash, 0f, 6).Reveal(lockMs * 0.7f).Env(0f, 150f)
              .Ground(SkillLightMaterials.M(ClericLightLook.SigilStar, Lunar, ClericLightLook.Role.Line), 60f, end, d * 0.55f, d * 0.78f, 0.55f, ClericLightFx.Squash, 15f, 5).Reveal(lockMs * 0.7f).Env(0f, 150f).Kind(LayerKind.Detail);
            Markers(fx, r, 100f, end, 150f);
            Color gold = Gold.Light;
            fx.At(80f, f => f.Puff(true, at, 10, r, 12f, 1.5f, 2.8f, gold, 0.6f));
        }

        /// <summary>Gold crescents on the ring's four compass points + small gold stars on the diagonals (board phase 1 / range panel).</summary>
        internal static void Markers(ClericLightFx fx, float r, float t0, float t1, float outMs)
        {
            float H = BattlemageLook.H;
            Material moon = BattlemageLook.Glyph(ElementLightLook.SwirlIce, Gold), star = BattlemageLook.Glyph(ClericLightLook.Star, Gold);
            for (int k = 0; k < 8; k++)
            {
                bool crescent = k % 2 == 0;
                float s = (crescent ? 0.48f : 0.26f) * H, lift = crescent ? 0.28f * H : 0.15f * H;
                Vector2 off = ClericLightFx.GroundRing(k * Mathf.PI * 0.25f, r) + new Vector2(0f, lift);
                fx.Upright(crescent ? moon : star, ClericLightFx.Band.Over, false, t0 + 15f * k, t1, 0.15f * s, s, 0.15f * s, s, 0.95f, off, 4)
                  .Floor(lift).Turn(k == 4 ? 180f : 0f).Pop(150f).Env(0f, outMs).Kind(crescent ? LayerKind.Main : LayerKind.Detail);
            }
        }

        static float RadiusUnits(SkillContext ctx)
        {
            foreach (SkillEffect e in ctx.Def.Effects) if (e.Kind == EffectKind.Strike) return e.Radius * ctx.Units;
            return 2.5f * ctx.Units;
        }
    }
}
