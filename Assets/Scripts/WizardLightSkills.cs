using UnityEngine;
using ZenoniaProto.Rpg;

namespace ZenoniaProto
{
    /// <summary>
    /// Every Battlemage skill (Wizard class, 09/12/2026; spec docs/reference/wizard-redesign/battlemage-skill-set-chatgpt.txt, rules at the top of
    /// docs/sprite-rules.md: Particle System + mesh trail + shader quads, no painted frames). Render only: damage, statuses and shields stay in the
    /// skill data; every picture is timed on the SkillTable step it shows (AtMs read from the effects, never typed in the FX).
    ///  - Cryo Punch / Meteor Knuckle / Glacier Breaker: gauntlet charge here (WizardGauntletChargeFx), the real SkillBolt flight carries the
    ///    picture (BattlemageBoltArt subclasses via SkillBoltArt -> Bolt);
    ///  - Frost Barrage, Astral Guard, Absolute Frost, Thermal Overdrive, Stellar Zero: one Wizard*Fx file each;
    ///  - basic attack (gauntlet combo): WizardAttackLightFx (ComboProjectile, HeroFx).
    /// Multi-hit numbers (SkillHitSplit, client only): each impact flashes once per number (Pulses), in step with them.
    /// </summary>
    public static class WizardLightSkills
    {
        public const string CryoPunchId = "wizard.cryo-punch", MeteorKnuckleId = "wizard.meteor-knuckle", FrostBarrageId = "wizard.frost-barrage",
            GlacierBreakerId = "wizard.glacier-breaker", AstralGuardId = "wizard.astral-guard", AbsoluteFrostId = "wizard.absolute-frost",
            ThermalOverdriveId = "wizard.thermal-overdrive", StellarZeroId = "wizard.stellar-zero";

        /// <summary>True when this skill draws with the light FX (renders FX, shaders and masks ready).</summary>
        public static bool Handles(string skillId)
        {
            switch (skillId)
            {
                case CryoPunchId: case MeteorKnuckleId: case FrostBarrageId: case GlacierBreakerId: case AstralGuardId: case AbsoluteFrostId:
                case ThermalOverdriveId: case StellarZeroId:
                    return ElementLightLook.Active;
                default: return false;
            }
        }

        /// <summary>Cast start (SkillExecutor, every rendering side). Bolts draw from SkillBolt; their charge and the rest start here.</summary>
        public static void Cast(SkillContext ctx)
        {
            if (!ctx.View || !Handles(ctx.Def.Id)) return;
            switch (ctx.Def.Id)
            {
                case CryoPunchId: if (BattlemageHybridArt.Ready && WizardCryoPunchArt.Ready) WizardCryoPunchHybridFx.Cast(ctx); else WizardCryoPunchFx.Cast(ctx); break;
                case MeteorKnuckleId: if (BattlemageHybridArt.Ready && WizardMeteorKnuckleArt.Ready) WizardMeteorKnuckleHybridFx.Cast(ctx); else WizardMeteorKnuckleFx.Cast(ctx); break;
                case FrostBarrageId: if (WizardFrostBarrageHybridFx.Ready) WizardFrostBarrageHybridFx.Cast(ctx); else WizardFrostBarrageFx.Cast(ctx); break;
                case GlacierBreakerId: WizardGlacierBreakerFx.Cast(ctx); break;
                case AstralGuardId: WizardAstralGuardFx.Cast(ctx); break;
                case AbsoluteFrostId: if (!WizardAbsoluteFrost3DFx.TryCast(ctx)) WizardAbsoluteFrostFx.Cast(ctx); break; // 3D painted-crystal look (user 10/12); RO3 fallback
                case ThermalOverdriveId: WizardThermalOverdriveFx.Cast(ctx); break;
                case StellarZeroId: WizardStellarZeroFx.Cast(ctx); break;
            }
        }

        /// <summary>The flying picture of a Battlemage skill projectile (SkillBoltArt), null when this skill has none.</summary>
        public static ISkillBoltArt Bolt(SkillContext ctx, SkillEffect e, Vector2 pos, Vector2 dir)
        {
            if (!ElementLightLook.Active) return null;
            switch (ctx.Def.Id)
            {
                // hybrid sprite + trail + particle pilot (09/12/2026); the RO3 mask look stays as the fallback when the painted atlases are missing
                case CryoPunchId: return BattlemageHybridArt.Ready && WizardCryoPunchArt.Ready ? (ISkillBoltArt)new WizardCryoPunchHybridFx(ctx, e, pos, dir) : new WizardCryoPunchFx(ctx, e, pos, dir);
                case MeteorKnuckleId: return BattlemageHybridArt.Ready && WizardMeteorKnuckleArt.Ready ? (ISkillBoltArt)new WizardMeteorKnuckleHybridFx(ctx, e, pos, dir) : new WizardMeteorKnuckleFx(ctx, e, pos, dir);
                case GlacierBreakerId: return new WizardGlacierBreakerFx(ctx, e, pos, dir);
                default: return null;
            }
        }

        /// <summary>First effect of `kind` in the skill (null if none).</summary>
        public static SkillEffect Effect(SkillDef def, EffectKind kind)
        {
            foreach (SkillEffect e in def.Effects) if (e.Kind == kind) return e;
            return null;
        }

        /// <summary>
        /// One flash per damage number of the skill's multi-hit split (SkillHitSplit.For): `flash` quads of `d0 -> d1` units at `lift` over `fx`'s anchor,
        /// starting `t0` ms into the FX, StartDelayMs + i x IntervalMs apart, shrinking a little each time. Another player's cast: one flash only (rule 12).
        /// </summary>
        public static void Pulses(ClericLightFx fx, string skillId, float t0, Material flash, float d0, float d1, Vector2 lift, float alpha = 0.7f, bool finisher = false)
        {
            HitSplit s = SkillHitSplit.For(skillId);
            int n = fx.Own ? Mathf.Clamp(s.PartsFor(finisher), 1, SkillHitSplit.MaxHits) : 1; // finisher: the parts of a Finisher hit (Stellar Zero's 3rd fist)
            for (int i = 0; i < n; i++)
            {
                float t = t0 + s.StartDelayMs + i * s.IntervalMs, k = 1f - 0.12f * i;
                fx.Upright(flash, ClericLightFx.Band.Over, false, t, t + 110f, d0 * k, d1 * k, d0 * k, d1 * k, alpha * (i == 0 ? 1f : 0.8f), lift, 3 + i);
            }
        }

        /// <summary>A small flash + glyph on every live monster within `r` of `centre` (at most `max`, none for strangers' casts): who got hit.</summary>
        public static void MonsterFlashes(Vector2 centre, float r, float dim, ClericLightLook.Pal p, string glyphMask, int max = 10)
        {
            if (ClericLightFx.TierOf(dim) == FxTier.Far) return;
            int n = 0;
            foreach (Monster m in Monster.All)
            {
                if (m == null || m.IsDying || (m.Feet - centre).sqrMagnitude > r * r) continue;
                if (n++ >= max) break;
                ClericLightFx.Create("WizardHit", m.Center, null, 300f, dim)
                    .Upright(ElementLightLook.M(ClericLightLook.Core, p, ClericLightLook.Role.Flash), ClericLightFx.Band.Over, false, 0f, 170f, 5f, 13f, 5f, 13f, 0.75f, Vector2.zero)
                    .Upright(ElementLightLook.M(glyphMask, p, ClericLightLook.Role.Glyph), ClericLightFx.Band.Over, false, 0f, 280f, 7f, 13f, 7f, 13f, 0.9f, Vector2.zero, 1);
            }
        }

        /// <summary>Own screen punch of a big hit (choreographies used to bring it; SkillEffects skips it for skills that draw their own body).</summary>
        public static void Punch(SkillContext ctx, float shake, float hitStopMs)
        {
            if (!ctx.Body.IsLocal) return;
            if (shake > 0f) CameraFollow.SkillShake(shake);
            if (hitStopMs > 0f) GameClock.HitStop(hitStopMs);
        }
    }
}
