using UnityEngine;
using ZenoniaProto.Rpg;

namespace ZenoniaProto
{
    /// <summary>
    /// Skill 4 Glacier Breaker / Phá Băng Quyền (Battlemage, spec skill 4, concept skill-vfx-preview-4-glacier-breaker.png). SkillTable: piercing
    /// projectile released at 450 ms, 7 tiles at 18 tiles/s, 1.2 tiles wide, freeze 1 s on every monster passed.
    ///  - 0-350 ms: both gauntlets charge (#70DFFF cores 0.55 H, motes drawn in); 250-450 ms two compression rings (0.8 / 1.2 H, #A5F4FF) close
    ///    in on the fists; 450 ms white flash, double punch;
    ///  - flight: a long white-cyan ice lance (core #E9FBFF 0.55 H wide, outer energy #378EFF 1.2 H), main trail ~2.5 H (#68CFFF), side sparks
    ///    ~25 / s fanning out sideways, ground cracks (#8DDCFF, 0.9 H) along the path lasting 600 ms;
    ///  - each monster pierced: flash, snowflake, shards, and an ice block for the freeze (WizardFreezeOverlayFx, shatters after 1 s).
    /// Not a fist: a wide piercing stream (spec: "khác Cryo Punch").
    /// </summary>
    public sealed class WizardGlacierBreakerFx : BattlemageBoltArt
    {
        static float H { get { return BattlemageLook.H; } }
        readonly ClericLightFx cracks;
        Vector2 lastCrack;
        float nextSpark;

        public static void Cast(SkillContext ctx)
        {
            ClericLightLook.Pal p = BattlemageLook.Glacier;
            Vector2 fist = WizardGauntletChargeFx.Play(ctx, p, 0.55f, 14, true, p);
            float release = WizardGauntletChargeFx.ReleaseMs(ctx.Def);
            var fx = ClericLightFx.Create("BmGlacierRings", ctx.Feet, ctx.Body.Hero, release + 200f, ClericLightFx.DimFor(ctx.Body.Hero, null));
            Vector2 off = fist - ctx.Feet;
            Material ring = BattlemageLook.Ring(BattlemageLook.Frost);
            fx.Upright(ring, ClericLightFx.Band.Front, false, release - 200f, release, 1.2f * H, 0.3f * H, 1.2f * H, 0.3f * H, 0.85f, off, 6).Env(40f, 20f)
              .Upright(ring, ClericLightFx.Band.Front, false, release - 160f, release, 0.8f * H, 0.2f * H, 0.8f * H, 0.2f * H, 0.9f, off, 7).Env(40f, 20f)
              .Upright(BattlemageLook.Flash(BattlemageLook.Frost), ClericLightFx.Band.Front, false, release, release + 160f, 0.4f * H, 1.3f * H, 0.4f * H, 1.3f * H, 0.95f, off, 8);
        }

        public WizardGlacierBreakerFx(SkillContext ctx, SkillEffect e, Vector2 pos, Vector2 dir)
            : base(ctx, e, pos, dir, BattlemageLook.Glacier, ElementLightLook.IceShard, 0.55f * BattlemageLook.H, 1.5f * BattlemageLook.H,
                   1.2f * BattlemageLook.H, 0.5f * BattlemageLook.H, 0.8f * BattlemageLook.H, 0.18f)
        {
            cracks = ClericLightFx.Create("BmGlacierCracks", pos, null, e.Range * ctx.Units / Mathf.Max(1f, e.Speed * ctx.Units) * 1000f + 700f, Dim);
            lastCrack = pos;
            Host.Upright(BattlemageLook.Ring(BattlemageLook.Frost), ClericLightFx.Band.Over, false, 0f, 260f, 0.5f * H, 1.4f * H, 0.5f * H, 1.4f * H, 0.8f, Vector2.zero, 1);
        }

        protected override void OnTick(Vector2 at, Vector2 dir)
        {
            Vector2 ground = at - new Vector2(0f, Lift);
            if ((ground - lastCrack).sqrMagnitude >= 0.6f * H * 0.6f * H && ClericLightFx.TierOf(Dim) != FxTier.Far)
            {
                lastCrack = ground;                                        // a crack decal along the path, lasting 600 ms
                float t = cracks.AgeMs, ang = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg;
                cracks.Ground(BattlemageLook.M(BattlemageLook.Crack, Pal, ClericLightLook.Role.Line), t, t + 600f, 0.8f * H, 0.95f * H, 0.7f, ClericLightFx.Squash, 0f, 3, ground - cracks.Anchor)
                      .Turn(ang + Random.Range(-20f, 20f)).Env(30f, 260f);
            }
            if (!Own || Host.AgeMs < nextSpark) return;
            nextSpark = Host.AgeMs + 40f;                                  // side sparks fanning out (~25 / s)
            Vector2 side = new Vector2(-dir.y, dir.x) * (Random.value < 0.5f ? 1f : -1f);
            Host.Emit(true, at - dir * 4f, side * Random.Range(20f, 34f) - dir * 6f, Random.Range(1.4f, 2.4f), Pal.Light, 0.3f);
        }

        protected override void OnPierce(Vector2 at)
        {
            Vector2 ground = at - new Vector2(0f, Lift);
            var fx = ClericLightFx.Create("BmGlacierHit", ground, null, 360f, Dim);
            Vector2 up = at - ground;
            fx.Upright(BattlemageLook.Flash(Pal), ClericLightFx.Band.Over, false, 0f, 160f, 0.3f * H, 0.9f * H, 0.3f * H, 0.9f * H, 0.9f, up, 6)
              .Upright(BattlemageLook.Glyph(ElementLightLook.Snowflake, Pal), ClericLightFx.Band.Over, false, 0f, 300f, 0.3f * H, 0.8f * H, 0.3f * H, 0.8f * H, 0.9f, up, 5).Pop(100f);
            WizardLightSkills.Pulses(fx, Ctx.Def.Id, 10f, BattlemageLook.Flash(Pal), 0.3f * H, 0.7f * H, up, 0.7f);
            Color c = Pal.Light;
            fx.At(0f, f => f.Ring(true, at, 7, 1.8f * H, 1.6f, 2.6f, c, 0.3f));
            if (Fx.Status.Kind == StatusKind.Freeze) WizardFreezeOverlayFx.Nearest(ground, Fx.Status.Ms, Dim);
            WizardLightSkills.Punch(Ctx, 0.07f, 0f);
        }

        protected override void OnEnd(Vector2 ground, Vector2 at, bool hit, bool blast)
        {
            Color c = Pal.Light;                                           // the stream breaks up at the end of its range
            ClericLightFx.Create("BmGlacierEnd", at, null, 300f, Dim)
                .Upright(BattlemageLook.Flash(Pal), ClericLightFx.Band.Over, false, 0f, 220f, 0.5f * H, 0.2f * H, 0.5f * H, 0.2f * H, 0.6f, Vector2.zero)
                .At(0f, f => f.Ring(true, at, 6, 1.2f * H, 1.4f, 2.2f, c, 0.3f));
        }
    }
}
