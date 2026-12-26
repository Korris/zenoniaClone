using System.Collections.Generic;
using UnityEngine;
using ZenoniaProto.Rpg;

namespace ZenoniaProto
{
    /// <summary>
    /// Dispatch of the Astral Kin Battlemage skills BM01-BM08 (class id "wizard", SkillTable.Wizard.cs, live when SkillTable.BattlemageSet ==
    /// AstralKin). Gameplay (damage, status, blink, shield) stays in the skill data + SkillRun / SkillEffects; this class only hands each sim event to
    /// the skill's FX file (Assets/Scripts/Skills/Battlemage/Battlemage*Fx.cs) on the view side:
    ///  - Cast            SkillExecutor, cast frame (ms 0)                       -> &lt;Skill&gt;Fx.Cast(ctx)
    ///  - Strike          SkillEffects.Strike, each Strike step                  -> OnStrike(ctx, e, centre, hit)   (BM01, BM03, BM04, BM06 pulse, BM08)
    ///  - Strike (BM07)   each of the 6 ticks of the circle                    -> BattlemageCelestialBarrageFx.OnTick(ctx, e, centre, hit, i)
    ///  - Blink           SkillEffects.Motion                                   -> BattlemagePhaseStepFx.OnBlink(ctx, from, dest)
    ///  - Projectile      SkillBolt via SkillBoltArt                            -> BattlemageAstralLanceFx (ISkillBoltArt: Tick / Hit / End)
    /// `hit` = the monsters inside the shape at that moment (before the damage lands; on a client replay: the proxies there), empty on a miss.
    /// The old Ice Fist set dispatches through WizardLightSkills by its own ids, so the two never mix.
    /// </summary>
    public static class BattlemageSkills
    {
        public const string ArcaneCleaveId = "wizard.arcane-cleave", AstralLanceId = "wizard.astral-lance", FrostNovaId = "wizard.frost-nova",
            MoonPrisonId = "wizard.moon-prison", PhaseStepId = "wizard.phase-step", RuneWardId = "wizard.rune-ward",
            CelestialBarrageId = "wizard.celestial-barrage", EclipseCataclysmId = "wizard.eclipse-cataclysm";

        static readonly List<Monster> HitList = new List<Monster>(24);
        static readonly bool SetLive = SkillTable.BattlemageSet == BattlemageSkillSet.AstralKin; // readonly, not const: no unreachable-code warning

        /// <summary>True for the 8 Astral Kin skill ids while that set is live (an old-set id, e.g. wizard.frost-nova of the old Wizard, never reaches here).</summary>
        public static bool Handles(string skillId)
        {
            if (!SetLive) return false;
            switch (skillId)
            {
                case ArcaneCleaveId: case AstralLanceId: case FrostNovaId: case MoonPrisonId:
                case PhaseStepId: case RuneWardId: case CelestialBarrageId: case EclipseCataclysmId:
                    return true;
                default: return false;
            }
        }

        /// <summary>Cast start (SkillExecutor, after SkillRun.Begin; every side, art + sound only where the cast renders).</summary>
        public static void Cast(SkillContext ctx)
        {
            if (ctx == null || !ctx.View || !Handles(ctx.Def.Id)) return;
            switch (ctx.Def.Id)
            {
                case ArcaneCleaveId: BattlemageArcaneCleaveFx.Cast(ctx); break;
                case AstralLanceId: BattlemageAstralLanceFx.Cast(ctx); break;
                case FrostNovaId: BattlemageFrostNovaFx.Cast(ctx); break;
                case MoonPrisonId: BattlemageMoonPrisonFx.Cast(ctx); break;
                case PhaseStepId: BattlemagePhaseStepFx.Cast(ctx); break;
                case RuneWardId: BattlemageRuneWardFx.Cast(ctx); break;
                case CelestialBarrageId: BattlemageCelestialBarrageFx.Cast(ctx); break;
                case EclipseCataclysmId: BattlemageEclipseCataclysmFx.Cast(ctx); break;
            }
        }

        /// <summary>
        /// SkillEffects.Strike for these skills: finds who is inside the shape, lets the authority deal the damage / status, then hands the event to
        /// the skill's FX (view side). Replaces the generic StrikeArt + SkillSfx impact.
        /// </summary>
        public static void Strike(SkillContext ctx, SkillEffect e, Vector2 center, int hitIndex)
        {
            List<Monster> hit = InShape(e, center, ctx.Dir);
            if (ctx.Authority) SkillDamage.Area(ctx.Dmg, e, center, ctx.Dir, ctx.Def.DefShare(e));
            if (!ctx.View) return;
            switch (ctx.Def.Id)
            {
                case ArcaneCleaveId: BattlemageArcaneCleaveFx.OnStrike(ctx, e, center, hit); break;
                case FrostNovaId: BattlemageFrostNovaFx.OnStrike(ctx, e, center, hit); break;
                case MoonPrisonId: BattlemageMoonPrisonFx.OnStrike(ctx, e, center, hit); break;
                case RuneWardId: BattlemageRuneWardFx.OnStrike(ctx, e, center, hit); break;
                // Eclipse: effect 0 = the launching slam (tick 0), effect 1 = the plain follow-up ticks (tick 1 + hitIndex)
                case EclipseCataclysmId: BattlemageEclipseCataclysmFx.OnStrike(ctx, e, center, hit, e.Status.Kind == StatusKind.Launch ? 0 : 1 + hitIndex); break;
                // Celestial Barrage: every tick hits all monsters inside the circle; star `hitIndex` is the picture of this tick
                case CelestialBarrageId: BattlemageCelestialBarrageFx.OnTick(ctx, e, center, hit, hitIndex); break;
            }
        }

        /// <summary>SkillEffects.Rain for these skills: no Astral Kin skill is a Rain any more (Celestial Barrage became a circle of Strike ticks); plain blast, no picture.</summary>
        public static void RainDrop(SkillContext ctx, SkillEffect blast, int drop, Vector2 at)
        {
            if (ctx.Authority) SkillDamage.Area(ctx.Dmg, blast, at, ctx.Dir);
        }

        /// <summary>SkillEffects.Motion (Blink) for these skills: the caster left `from` and stands at `dest` now.</summary>
        public static void Blink(SkillContext ctx, Vector2 from, Vector2 dest)
        {
            if (ctx.View && ctx.Def.Id == PhaseStepId) BattlemagePhaseStepFx.OnBlink(ctx, from, dest);
        }

        /// <summary>The flying picture of a projectile skill (SkillBoltArt), null when the skill has none.</summary>
        public static ISkillBoltArt Bolt(SkillContext ctx, SkillEffect e, Vector2 pos, Vector2 dir, Transform parent)
        {
            return ctx.Def.Id == AstralLanceId ? new BattlemageAstralLanceFx(ctx, e, pos, dir, parent) : null;
        }

        /// <summary>
        /// Live monsters whose box overlaps the effect's shape at `center` facing `dir` (same test as SkillDamage.Area, run on every side, before the
        /// damage). A Pct 0 status strike keeps its Count nearest. The list is reused: copy it to keep it past the call.
        /// </summary>
        public static List<Monster> InShape(SkillEffect e, Vector2 center, Vector2 dir)
        {
            HitList.Clear();
            if (dir.sqrMagnitude < 0.0001f) dir = Vector2.down; else dir.Normalize();
            float u = GameConfig.TileUnits;
            IReadOnlyList<Monster> all = Monster.All;
            for (int i = 0; i < all.Count; i++)
            {
                Monster m = all[i];
                if (m == null || m.IsDying) continue;
                Rect b = m.Box;
                if (SkillGeometry.Hits(e.Shape, center.x, center.y, dir.x, dir.y, e.Radius * u, e.AngleDeg, e.Length * u, e.Width * u, b.xMin, b.yMin, b.xMax, b.yMax))
                    HitList.Add(m);
            }
            int limit = e.Shape == AreaShape.Single ? 1 : e.Pct <= 0f && e.Status.Kind != StatusKind.None ? Mathf.Max(1, e.Count) : int.MaxValue;
            if (HitList.Count > limit)
            {
                HitList.Sort((a, c) => (a.Center - center).sqrMagnitude.CompareTo((c.Center - center).sqrMagnitude));
                HitList.RemoveRange(limit, HitList.Count - limit);
            }
            return HitList;
        }

        /// <summary>Own screen punch of a big hit (local caster only): shake 0..1, hit-stop ms.</summary>
        public static void Punch(SkillContext ctx, float shake, float hitStopMs)
        {
            if (!ctx.Body.IsLocal) return;
            if (shake > 0f) CameraFollow.SkillShake(shake);
            if (hitStopMs > 0f) GameClock.HitStop(hitStopMs);
        }
    }
}
