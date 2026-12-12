using UnityEngine;
using ZenoniaProto.Rpg;

namespace ZenoniaProto
{
    /// <summary>
    /// Skill 1 Cryo Punch / Băng Quyền (Battlemage, spec skill 1, concept skill-vfx-preview-1-cryo-punch.png). SkillTable: projectile released at
    /// 250 ms, 6 tiles at 12 tiles/s, 0.8 tile wide, first monster only, slow 20 % 2 s.
    ///  - 0-250 ms: cyan charge on the punching fist (12 motes drawn in, WizardGauntletChargeFx), flash at release;
    ///  - flight: round energy fist 0.65 H (#BDF5FF body, #459FFF soft outline glow), cyan trail 0.45 H wide ~1.5 H long (#57CFFF);
    ///  - impact (+0-350 ms): white flash 0.9 H, a fan of 5 ice crystals standing up and dissolving, 8 ice shards flying out, small ring;
    ///  - slow (+0-2000 ms): a frost-mist ring 0.65 H with snow motes where the monster was struck (single target, no AoE / freeze picture).
    /// </summary>
    public sealed class WizardCryoPunchFx : BattlemageBoltArt
    {
        static float H { get { return BattlemageLook.H; } }

        public static void Cast(SkillContext ctx) { WizardGauntletChargeFx.Play(ctx, BattlemageLook.Cryo, 0.5f, 12); }

        public WizardCryoPunchFx(SkillContext ctx, SkillEffect e, Vector2 pos, Vector2 dir)
            : base(ctx, e, pos, dir, BattlemageLook.Cryo, BattlemageLook.Fist, 0.65f * BattlemageLook.H, 0.65f * BattlemageLook.H,
                   1.05f * BattlemageLook.H, 0.3f * BattlemageLook.H, 0.45f * BattlemageLook.H, 0.16f)
        {
            Host.Upright(BattlemageLook.Flash(Pal), ClericLightFx.Band.Over, false, 0f, 140f, 4f, 0.8f * H, 4f, 0.8f * H, 0.8f, Vector2.zero);
        }

        protected override void OnTick(Vector2 at, Vector2 dir)
        {
            if (!Own || Host.AgeMs < next) return;
            next = Host.AgeMs + 40f;                                      // cold mist shed behind the fist
            Host.Emit(false, at - dir * 6f + Random.insideUnitCircle * 2.5f, -dir * 8f + new Vector2(0f, 4f), Random.Range(1.6f, 2.6f), BattlemageLook.A(Pal.Light, 0.7f), 0.35f);
        }
        float next;

        protected override void OnEnd(Vector2 ground, Vector2 at, bool hit, bool blast)
        {
            if (!hit) { Fizzle(at); return; }
            Impact(Ctx, ground, at, Pal, Dim, 1f);
            if (Fx.Status.Kind == StatusKind.Slow) SlowMist(ground, Fx.Status.Ms, Pal, Dim);
            WizardLightSkills.Punch(Ctx, 0.08f, 0f);
        }

        /// <summary>Ice punch impact at `at` (head height over `ground`): flash, crystal fan, shards, ring, one flash per damage number. Shared with the combo.</summary>
        public static void Impact(SkillContext ctx, Vector2 ground, Vector2 at, ClericLightLook.Pal p, float dim, float scale)
        {
            float h = H * scale;
            var fx = ClericLightFx.Create("BmPunchHit", ground, null, 520f, dim);
            Vector2 up = at - ground;
            Material shard = BattlemageLook.Glyph(ElementLightLook.IceShard, p);
            fx.Ground(BattlemageLook.Fill(p), 0f, 420f, 0.6f * h, 1.4f * h, 1f).Kind(LayerKind.Glow)
              .Ground(BattlemageLook.Ring(p), 0f, 320f, 0.3f * h, 1.5f * h, 0.85f, ClericLightFx.Squash, 0f, 8)
              .Upright(BattlemageLook.Flash(p), ClericLightFx.Band.Over, false, 0f, 180f, 0.3f * h, 0.9f * h, 0.3f * h, 0.9f * h, 0.9f, up, 6)
              .Upright(BattlemageLook.Glyph(ElementLightLook.Snowflake, p), ClericLightFx.Band.Over, false, 0f, 300f, 0.35f * h, 0.75f * h, 0.35f * h, 0.75f * h, 0.9f, up, 5).Pop(110f).Kind(LayerKind.Detail);
            for (int i = 0; i < 5; i++)                                    // crystal fan bursting up from the hit (concept: the impact crystals)
            {
                float a = (i - 2) * 22f, len = (i == 2 ? 0.95f : 0.65f) * h;
                fx.Upright(shard, ClericLightFx.Band.Over, true, 10f * i, 380f, 0.12f * h, 0.24f * h, len * 0.3f, len, 0.92f, new Vector2((i - 2) * 0.12f * h, -1f), 3)
                  .Turn(-a).Pop(120f).Env(0f, 160f).Dissolve().Kind(i % 2 == 0 ? LayerKind.Main : LayerKind.Detail);
            }
            if (ctx != null) WizardLightSkills.Pulses(fx, ctx.Def.Id, 20f, BattlemageLook.Flash(p), 0.35f * h, 0.8f * h, up, 0.7f);
            Color c = p.Light, m = BattlemageLook.A(p.Main, 0.9f);
            fx.At(0f, f => f.Ring(true, at, 8, 2.2f * h, 1.8f, 3f, c, 0.35f))
              .At(30f, f => f.Ring(false, at, 6, 1.4f * h, 1.6f, 2.4f, m, 0.4f));
        }

        /// <summary>Frost mist ring + snow where a slowed monster stands, for the slow's duration.</summary>
        public static void SlowMist(Vector2 ground, float ms, ClericLightLook.Pal p, float dim)
        {
            var fx = ClericLightFx.Create("BmSlowMist", ground, null, ms, dim);
            fx.Ground(BattlemageLook.Fill(p), 0f, ms, 0.65f * H, 0.7f * H, 0.8f).Env(150f, 300f).Kind(LayerKind.Glow)
              .Ground(BattlemageLook.M(ElementLightLook.FrostRing, p, ClericLightLook.Role.Line), 0f, ms, 0.6f * H, 0.66f * H, 0.6f, ClericLightFx.Squash, 25f, 6).Env(150f, 300f);
            Color snow = p.Light;
            for (float t = 200f; t < ms; t += 500f) fx.At(t, f => f.Puff(true, f.Anchor + new Vector2(0f, 8f), 2, 6f, 6f, 1.2f, 2f, snow, 0.6f));
        }

        void Fizzle(Vector2 at)
        {
            Color c = Pal.Light;
            ClericLightFx.Create("BmPunchFizzle", at, null, 240f, Dim)
                .Upright(BattlemageLook.Flash(Pal), ClericLightFx.Band.Over, false, 0f, 180f, 7f, 3f, 7f, 3f, 0.55f, Vector2.zero)
                .At(0f, f => f.Puff(true, at, 3, 3f, 8f, 1.4f, 2f, c, 0.3f));
        }
    }
}
