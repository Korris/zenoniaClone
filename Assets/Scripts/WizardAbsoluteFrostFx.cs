using UnityEngine;
using ZenoniaProto.Rpg;

namespace ZenoniaProto
{
    /// <summary>
    /// Skill 6 Absolute Frost / Băng Giới Tuyệt Đối (Battlemage, spec skill 6, concept skill-vfx-preview-6-absolute-frost.png). SkillTable:
    /// AroundSelf, two hits on a 3-tile circle round the caster: hit 1 at 500 ms (slow 35 %), hit 2 at 800 ms (freeze 1.5 s); times and radius
    /// read from the two Strike effects. Both rings stop exactly on the gameplay radius (rule 3: the picture shows the real area).
    ///  - 0-500 ms: both gauntlets raised and charging (#79E8FF cores 0.65 H), snowflake mosaic (#A7F1FF, alpha 0.25) opening under the feet;
    ///  - 500 ms slam: white flash 1.6 H, shockwave 1 (#55BEFF, thin) 0 -> radius in 250 ms, ground cracks (#93DDFF), camera punch (own);
    ///  - 800 ms: shockwave 2 (#C8F8FF, thicker) 0 -> radius, 12 ice crystal clusters (0.6-1.1 H, #7BD9FF) rise round the rim, frost mist;
    ///    frozen monsters get an ice block for 1.5 s (WizardFreezeOverlayFx);
    ///  - 1050-1800 ms: crystals and decals dissolve.
    /// </summary>
    public static class WizardAbsoluteFrostFx
    {
        const int Clusters = 12;

        public static void Cast(SkillContext ctx)
        {
            SkillEffect hit1 = null, hit2 = null;
            foreach (SkillEffect e in ctx.Def.Effects) if (e.Kind == EffectKind.Strike) { if (hit1 == null) hit1 = e; else hit2 = e; }
            if (hit1 == null) return;
            if (hit2 == null) hit2 = hit1;
            float H = BattlemageLook.H, r = hit1.Radius * ctx.Units, d = 2f * r, t1 = hit1.AtMs, t2 = hit2.AtMs, end = t2 + 1000f;
            ClericLightLook.Pal p = BattlemageLook.Frost, wave1 = new ClericLightLook.Pal("BmWave1", 0x55BEFF, 0xC8F8FF, 0xFFFFFF, 0x2A84A6, new Color(0.03f, 0.12f, 0.2f));
            WizardGauntletChargeFx.Play(ctx, BattlemageLook.Cryo, 0.65f, 14, true, BattlemageLook.Cryo, false);
            HeroController caster = ctx.Body.Hero;
            float dim = ClericLightFx.DimFor(caster, null);
            Vector2 feet = ctx.Feet;
            var fx = ClericLightFx.Create("BmAbsoluteFrost", feet, null, end, dim);
            fx.Ground(BattlemageLook.M(ElementLightLook.Snowflake, p, ClericLightLook.Role.Glyph), 0f, end, 0.5f * H, d, 0.3f, ClericLightFx.Squash, 8f, 3).Env(t1, 700f).Kind(LayerKind.Detail)
              .Ground(BattlemageLook.Fill(p), t1, end, d * 0.5f, d * 1.05f, 1f).Env(40f, 700f).Kind(LayerKind.Glow)
              .Ground(BattlemageLook.M(BattlemageLook.Crack, wave1, ClericLightLook.Role.Line), t1, end, d * 0.55f, d * 0.75f, 0.75f, ClericLightFx.Squash, 0f, 4).Turn(Random.value * 360f).Env(30f, 700f)
              // the two shockwaves: thin then thick band, each stopping on the radius
              .Ground(BattlemageLook.Ring(wave1), t1, t1 + 330f, 0.2f * H, d / 0.78f, 0.95f, ClericLightFx.Squash, 0f, 8).Env(0f, 120f)
              .Ground(BattlemageLook.M(ElementLightLook.FrostRing, p, ClericLightLook.Role.Arc), t1 + 200f, end, d / 0.955f, d / 0.955f, 0.85f, ClericLightFx.Squash, 0f, 6).Reveal(150f).Arc(4f, 0f, 2).Env(30f, 700f)
              .Ground(BattlemageLook.Ring(p), t2, t2 + 330f, 0.3f * H, d / 0.78f, 1f, ClericLightFx.Squash, 0f, 9).Env(0f, 120f)
              .Ground(BattlemageLook.M(BattlemageLook.Shock, p, ClericLightLook.Role.Line), t2, t2 + 300f, 0.3f * H, d / 0.867f, 0.7f, ClericLightFx.Squash, 0f, 9).Env(0f, 140f).Kind(LayerKind.Detail)
              .Upright(BattlemageLook.Flash(p), ClericLightFx.Band.Over, false, t1, t1 + 200f, 0.4f * H, 1.6f * H, 0.4f * H, 1.6f * H, 0.9f, new Vector2(0f, 4f), 3)
              .Upright(BattlemageLook.Flash(p), ClericLightFx.Band.Over, false, t2, t2 + 180f, 0.4f * H, 1.3f * H, 0.4f * H, 1.3f * H, 0.8f, new Vector2(0f, 4f), 3);

            // crystal clusters standing up round the rim at hit 2; far ones behind the caster, near ones in front (they sort with him)
            var body = ClericLightFx.Create("BmAbsoluteFrostCrystals", feet, null, end, dim);
            Material shard = BattlemageLook.Glyph(ElementLightLook.IceShard, BattlemageLook.Glacier);
            float a0 = Random.value * Mathf.PI * 2f;
            for (int i = 0; i < Clusters; i++)
            {
                float a = a0 + i * Mathf.PI * 2f / Clusters, rr = r * (i % 2 == 0 ? 0.92f : 0.78f), t0 = t2 + 12f * i, h = (i % 3 == 0 ? 1.1f : i % 3 == 1 ? 0.85f : 0.6f) * H;
                Vector2 off = ClericLightFx.GroundRing(a, rr);
                for (int k = 0; k < 2; k++)                                // a cluster = a tall crystal + a short one leaning out
                    body.Upright(shard, ClericLightFx.Band.Over, true, t0 + 30f * k, end - 80f, 0.2f * H, (k == 0 ? 0.3f : 0.22f) * H, h * 0.25f, h * (k == 0 ? 1f : 0.6f), 0.92f,
                            off + new Vector2((k == 0 ? -0.08f : 0.12f) * H, -1f), -1)
                        .Floor().Turn(k == 0 ? -6f : 22f).Pop(130f).Env(20f, 600f).Dissolve().Kind(k == 0 ? LayerKind.Main : LayerKind.Detail);
            }
            WizardLightSkills.Pulses(fx, ctx.Def.Id, t1, BattlemageLook.Flash(p), 0.5f * H, 1.1f * H, new Vector2(0f, 10f), 0.6f);
            WizardLightSkills.Pulses(fx, ctx.Def.Id, t2, BattlemageLook.Flash(p), 0.5f * H, 1.1f * H, new Vector2(0f, 10f), 0.6f);
            Color snow = p.Light, mist = BattlemageLook.A(BattlemageLook.Steam.Main, 0.35f);
            float freezeMs = hit2.Status.Kind == StatusKind.Freeze ? hit2.Status.Ms : 0f;
            fx.At(t1, f => f.Ring(true, feet + new Vector2(0f, 6f), 16, r * 2f, 2f, 3f, snow, 0.45f))
              .At(t1, f => WizardLightSkills.MonsterFlashes(feet, r, f.Dim, p, ElementLightLook.Snowflake))
              .At(t1, f => WizardLightSkills.Punch(ctx, 0.16f, 35f))
              .At(t2, f => f.Puff(false, feet, 16, r * 0.85f, 8f, 3f, 5f, mist, 1.1f))
              .At(t2, f => WizardLightSkills.Punch(ctx, 0.2f, 40f))
              .At(t2, f => { if (freezeMs > 0f) WizardFreezeOverlayFx.Around(feet, r + 6f, freezeMs, f.Dim); });
        }
    }
}
