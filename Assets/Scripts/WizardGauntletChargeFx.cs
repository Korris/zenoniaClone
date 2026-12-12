using UnityEngine;
using ZenoniaProto.Rpg;

namespace ZenoniaProto
{
    /// <summary>
    /// Battlemage wind-up at the gauntlets (spec "Charge" layers, docs/reference/wizard-redesign/battlemage-skill-set-chatgpt.txt): from the cast to the
    /// skill's release time (the AtMs of its first effect in SkillTable, so the glow peaks exactly when the projectile / slam leaves) a light core grows
    /// on the punching fist, particles are drawn into it, a thin ring turns under the feet; at release a flash + burst of sparks on the fist.
    /// One or two fists (two = both gauntlets, side by side in front of the chest); `second` = the other hand's palette (Thermal Overdrive: ice + fire).
    /// Follows the caster. Crowd LOD by ClericLightFx (another player's charge = core + flash only).
    /// </summary>
    public static class WizardGauntletChargeFx
    {
        /// <summary>Plays the charge; returns the fist point it used (world, at the cast frame).</summary>
        public static Vector2 Play(SkillContext ctx, ClericLightLook.Pal p, float coreH, int particles, bool twoFists = false, ClericLightLook.Pal second = null, bool ring = true)
        {
            return PlayAt(ctx, p, coreH, particles, twoFists, second, ReleaseMs(ctx.Def), ring);
        }

        /// <summary>Same with an explicit release time (a skill whose punches leave before its first damage event: Thermal Overdrive, Stellar Zero).</summary>
        public static Vector2 PlayAt(SkillContext ctx, ClericLightLook.Pal p, float coreH, int particles, bool twoFists, ClericLightLook.Pal second, float releaseMs, bool ring = true)
        {
            HeroController hero = ctx.Body.Hero;
            float release = Mathf.Max(120f, releaseMs), H = BattlemageLook.H, core = coreH * H;
            Vector2 feet = ctx.Feet, fist = HeroFx.WizardFist(feet, ctx.Dir);
            float dim = ClericLightFx.DimFor(hero, null);
            var fx = ClericLightFx.Create("BmCharge", feet, hero, release + 260f, dim);
            Vector2 side = new Vector2(-ctx.Dir.y, ctx.Dir.x) * 4f;
            Vector2 a = fist - feet + (twoFists ? side : Vector2.zero), b = fist - feet - side;
            Fist(fx, p, a, core, release);
            if (twoFists) Fist(fx, second ?? p, b, core, release);
            if (ring)
                fx.Ground(BattlemageLook.M(ClericLightLook.RuneRing, p, ClericLightLook.Role.Arc), 0f, release + 200f, 0.9f * H, 1.25f * H, 0.75f, ClericLightFx.Squash, 70f, 5)
                  .Reveal(Mathf.Min(220f, release * 0.6f)).Arc(5f, 0f, 2).Env(40f, 180f).Kind(LayerKind.Detail);
            Color c = p.Light, c2 = (second ?? p).Light;
            float lead = release * 0.75f;
            fx.At(0f, f => BattlemageLook.Converge(f, f.Anchor + a, Mathf.Max(1, twoFists ? particles / 2 : particles), 0.9f * H, lead, 1.4f, 2.6f, c, true));
            if (twoFists) fx.At(0f, f => BattlemageLook.Converge(f, f.Anchor + b, Mathf.Max(1, particles / 2), 0.9f * H, lead, 1.4f, 2.6f, c2, true));
            fx.At(release, f => f.Ring(true, f.Anchor + a, 6, 1.8f * H, 1.6f, 2.6f, c, 0.25f));
            return feet + a;
        }

        /// <summary>Core growing on one fist until `release`, then a short flash there.</summary>
        static void Fist(ClericLightFx fx, ClericLightLook.Pal p, Vector2 at, float core, float release)
        {
            fx.Upright(BattlemageLook.Flash(p), ClericLightFx.Band.Front, false, 0f, release + 40f, core * 0.25f, core, core * 0.25f, core, 0.85f, at, 3).Env(release * 0.8f, 60f)
              .Upright(BattlemageLook.Glyph(ClericLightLook.Star, p), ClericLightFx.Band.Front, false, release * 0.3f, release + 40f, core * 0.3f, core * 0.9f, core * 0.3f, core * 0.9f, 0.85f, at, 4).Env(release * 0.5f, 60f).Kind(LayerKind.Detail)
              .Upright(BattlemageLook.Flash(p), ClericLightFx.Band.Front, false, release, release + 160f, core * 0.6f, core * 1.8f, core * 0.6f, core * 1.8f, 0.9f, at, 5);
        }

        /// <summary>Release time of a skill: when its first effect fires (SkillTable AtMs, the spec's release event).</summary>
        public static float ReleaseMs(SkillDef def)
        {
            int ms = int.MaxValue;
            foreach (SkillEffect e in def.Effects) ms = Mathf.Min(ms, e.AtMs);
            return ms == int.MaxValue ? 0f : ms;
        }
    }
}
