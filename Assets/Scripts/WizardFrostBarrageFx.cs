using UnityEngine;
using ZenoniaProto.Rpg;

namespace ZenoniaProto
{
    /// <summary>
    /// Skill 3 Frost Barrage / Liên Quyền Băng Vũ (Battlemage, spec skill 3, concept skill-vfx-preview-3-frost-barrage.png). SkillTable: Ground,
    /// circle of 2 tiles, 6 hits from 650 ms every 400 ms (the times are read from the Strike effect, never typed here), slow 25 %.
    ///  - 0-400 ms: targeting ring on the gameplay radius (#78D9FF) drawing itself in + a snowflake decal 2x radius (#A7E9FF, alpha 0.2); both
    ///    gauntlets charge (#59C9FF), the hero's rapid punches release at 400-650 ms (charge peaks on the first hit);
    ///  - each hit: an ice block (0.6 H, #C5F4FF) falls 180 ms before the hit onto a spot inside the area (decorative: the damage covers the whole
    ///    circle), bursts white 0.8 H with 10 fragments, 3 ice crystals stand up and melt 300 ms after;
    ///  - cold mist (#B9E8F7, alpha 0.12) over the area while it runs; the ring + frost decal dissolve over 500 ms after the last hit.
    /// </summary>
    public static class WizardFrostBarrageFx
    {
        const float LeadMs = 180f, MeltMs = 300f, TailMs = 500f;

        public static void Cast(SkillContext ctx)
        {
            SkillEffect strike = WizardLightSkills.Effect(ctx.Def, EffectKind.Strike);
            if (strike == null) return;
            ClericLightLook.Pal p = BattlemageLook.Frost;
            float H = BattlemageLook.H, r = strike.Radius * ctx.Units, d = 2f * r, first = strike.AtMs, step = Mathf.Max(1, strike.IntervalMs);
            int hits = Mathf.Max(1, strike.Hits);
            float last = first + (hits - 1) * step, end = last + TailMs;
            Vector2 centre = ctx.Ground ?? (ctx.Feet + ctx.Dir * strike.Range * ctx.Units);
            WizardGauntletChargeFx.Play(ctx, BattlemageLook.Cryo, 0.5f, 12, true, BattlemageLook.Cryo, false);
            float dim = ClericLightFx.DimFor(ctx.Body.Hero, null);
            var fx = ClericLightFx.Create("BmFrostBarrage", centre, null, end, dim);
            fx.Ground(BattlemageLook.M(ElementLightLook.Snowflake, BattlemageLook.Frost, ClericLightLook.Role.Glyph), 0f, end, d * 0.9f, d, 0.2f, ClericLightFx.Squash, 6f, 3).Env(200f, TailMs).Kind(LayerKind.Detail)
              .Ground(BattlemageLook.M(ElementLightLook.FrostRing, p, ClericLightLook.Role.Arc), 0f, end, d / 0.955f, d / 0.955f, 0.85f, ClericLightFx.Squash, 0f, 6).Reveal(260f).Arc(3f, 0f, 3).Env(60f, TailMs)
              .Ground(BattlemageLook.Fill(BattlemageLook.Steam), first - 100f, end, d * 0.9f, d * 1.05f, 0.6f).Env(200f, TailMs).Kind(LayerKind.Glow);
            Material block = BattlemageLook.Glyph(ElementLightLook.IceShard, BattlemageLook.Glacier), flash = BattlemageLook.Flash(p),
                shard = BattlemageLook.Glyph(ElementLightLook.IceShard, p), ring = BattlemageLook.Ring(p);
            Color frag = p.Light, mist = BattlemageLook.A(BattlemageLook.Steam.Main, 0.35f);
            for (int i = 0; i < hits; i++)
            {
                float t = first + i * step, dx, dy;
                SkillScatter.InDisc(ctx.Seed + 17, i, r * 0.6f, out dx, out dy); // decorative landing spot, same on every viewer
                Vector2 off = new Vector2(dx, dy * (ClericLightFx.Deep ? 1f : ClericLightFx.Squash)), at = centre + off; // a ground point (Floor on the 2.5D maps)
                fx.Upright(block, ClericLightFx.Band.Over, false, t - LeadMs, t + 60f, 0.6f * H, 0.6f * H, 1.1f * H, 1.1f * H, 0.95f, off + new Vector2(0f, 0.5f * H), 4).Floor(0.5f * H).Turn(180f).Drop(3f * H, LeadMs).Env(40f, 60f)
                  .Upright(flash, ClericLightFx.Band.Over, false, t, t + 180f, 0.3f * H, 0.8f * H, 0.3f * H, 0.8f * H, 0.9f, off + new Vector2(0f, 4f), 6).Floor(4f)
                  .Ground(ring, t, t + 260f, 0.2f * H, 1.2f * H, 0.8f, ClericLightFx.Squash, 0f, 8, off);
                for (int k = 0; k < 3; k++)                                // crystals standing up where it struck, melting after
                    fx.Upright(shard, ClericLightFx.Band.Over, true, t + 15f * k, t + MeltMs + 120f, 0.14f * H, 0.22f * H, 0.2f * H, (k == 1 ? 0.8f : 0.55f) * H, 0.9f, off + new Vector2((k - 1) * 0.2f * H, -1f), 3)
                      .Floor().Turn((k - 1) * -18f).Pop(110f).Env(0f, 160f).Dissolve().Kind(k == 1 ? LayerKind.Main : LayerKind.Detail);
                fx.At(t, f => f.Ring(true, at + new Vector2(0f, 5f), 10, 1.6f * BattlemageLook.H, 1.5f, 2.6f, frag, 0.35f))
                  .At(t + 40f, f => f.Puff(false, at, 4, 0.5f * BattlemageLook.H, 6f, 3f, 4.5f, mist, 0.9f));
            }
            Vector2 c0 = centre;
            fx.At(first, f => WizardLightSkills.MonsterFlashes(c0, r, f.Dim, p, ElementLightLook.Snowflake));
            fx.At(last, f => WizardLightSkills.MonsterFlashes(c0, r, f.Dim, p, ElementLightLook.Snowflake));
            for (int i = 0; i < hits; i++) fx.At(first + i * step, f => WizardLightSkills.Punch(ctx, 0.05f, 0f));
        }
    }
}
