using UnityEngine;
using ZenoniaProto.Rpg;
using Band = ZenoniaProto.ClericLightFx.Band;
using Role = ZenoniaProto.ClericLightLook.Role;

namespace ZenoniaProto
{
    /// <summary>
    /// BM08 Eclipse Cataclysm phase 3 "Sụp đổ", drawn on the Strike (SkillEffects.Strike at BmEclipseHitMs, BattlemageEclipseCataclysmFx.OnStrike)
    /// at the strike centre, sized from the effect's radius (4.5 tiles): the standing astral pillar (violet streaks pouring down, pale core, soft
    /// veil), a white-violet flash, a gold starburst, gold + violet shockwaves reaching the rim in ~280 ms, gold ground rays, 10 lavender crystals
    /// bursting out of the inner circle and gold / violet sparks.
    /// </summary>
    public static class BattlemageEclipseCataclysmImpact
    {
        const float OrbHeightH = 4.6f;

        public static void Play(SkillContext ctx, SkillEffect e, Vector2 centre)
        {
            float H = BattlemageLook.H, R = Mathf.Max(8f, e.Radius * ctx.Units), d = 2f * R, ph = (OrbHeightH + 0.3f) * H;
            ClericLightLook.Pal astral = BattlemageLook.Astral, gold = BattlemageLook.Star;
            float dim = ClericLightFx.DimFor(ctx.Body.Hero, null);
            Vector2 lift = new Vector2(0f, 0.5f * H);
            ClericLightFx fx = BattlemageEclipseCataclysmLook.Host(ctx, "BmEclipseImpact", centre, null, 1100f, dim);

            // the pillar standing on the centre (its foot on the ground, top in the orb), widening a little, then burning away
            fx.Upright(ClericLightLook.Column(astral), Band.Over, true, 0f, 800f, 3.2f * H, 3.8f * H, ph, ph, 0.6f, Vector2.zero, 1).Floor().Env(0f, 380f).Kind(LayerKind.Glow)
              .Upright(BattlemageEclipseCataclysmLook.Pillar(), Band.Over, true, 0f, 700f, 1.6f * H, 2.5f * H, ph, ph, 0.95f, Vector2.zero, 2).Floor().Env(0f, 340f).DissolveOut(300f)
              .Upright(ClericLightLook.Column(ClericLightLook.Spirit), Band.Over, true, 0f, 450f, 0.6f * H, 0.9f * H, ph, ph, 0.9f, Vector2.zero, 3).Floor().Env(0f, 260f);

            // flash + gold starburst at the foot
            fx.Upright(BattlemageLook.Flash(astral), Band.Over, false, 0f, 260f, 1f * H, 4.2f * H, 1f * H, 4.2f * H, 0.95f, lift, 4)
              .Upright(BattlemageLook.Glyph(BattlemageLook.Star5, gold), Band.Over, false, 10f, 420f, 0.6f * H, 2.2f * H, 0.6f * H, 2.2f * H, 0.7f, lift, 5).Pop(160f).Kind(LayerKind.Detail);

            // ground: shockwaves to the rim, star rays, a bright pool
            fx.Ground(BattlemageLook.Fill(gold), 0f, 500f, d * 0.6f, d, 1f).Env(20f, 300f).Kind(LayerKind.Glow)
              .Ground(BattlemageLook.Ring(gold), 0f, 280f, 0.4f * H, d / 0.78f, 1f, ClericLightFx.Squash, 0f, 9).Env(0f, 120f)
              .Ground(BattlemageLook.Ring(astral), 30f, 380f, 0.3f * H, d / 0.78f * 0.92f, 0.85f, ClericLightFx.Squash, 0f, 9).Env(0f, 160f)
              .Ground(BattlemageLook.M(BattlemageLook.Shock, astral, Role.Line), 20f, 300f, 0.3f * H, d / 0.867f * 1.05f, 0.7f, ClericLightFx.Squash, 0f, 9).Env(0f, 120f).Kind(LayerKind.Detail)
              .Ground(SkillLightMaterials.M("war-burst", gold, Role.Line), 0f, 520f, d * 0.4f, d * 0.95f, 0.8f, ClericLightFx.Squash, 0f, 7).Turn(Random.value * 360f).Env(20f, 300f);

            Crystals(fx, R);
            Vector2 c = centre + lift;
            fx.At(0f, f => f.Ring(true, c, 34, R * 2.2f, 2f, 3.8f, gold.Light, 0.65f))
              .At(20f, f => f.Ring(false, c, 20, R * 1.6f, 2f, 3.4f, BattlemageLook.A(astral.Light, 0.85f), 0.55f))
              .At(60f, f => f.Puff(true, centre, 16, R * 0.8f, 0.9f * H, 1.6f, 3f, BattlemageLook.A(gold.Core, 0.8f), 0.8f));
        }

        /// <summary>10 lavender crystal shards in 5 clusters on the inner half of the circle, leaning outward, popping up and burning away.</summary>
        static void Crystals(ClericLightFx fx, float R)
        {
            float H = BattlemageLook.H;
            Material shard = BattlemageLook.Glyph(ElementLightLook.IceShard, BattlemageLook.Astral);
            float[] ang = { 0.5f, 1.8f, 3.0f, 4.1f, 5.3f }, dist = { 0.38f, 0.5f, 0.42f, 0.55f, 0.35f };
            for (int g = 0, n = 0; g < 5; g++)
                for (int j = 0; j < 2; j++, n++)
                {
                    float a = ang[g] + (j - 0.5f) * 0.25f, rr = R * (dist[g] + 0.08f * j);
                    float hh = (0.8f + 0.35f * ((n * 7) % 4) / 3f) * H * (j == 0 ? 1.1f : 0.8f);
                    float lean = (22f + 18f * ((n * 3) % 4) / 3f) * (Mathf.Cos(a) >= 0f ? -1f : 1f);
                    Vector2 off = ClericLightFx.GroundRing(a, rr);
                    fx.Upright(shard, Band.Over, true, 15f + 14f * g + 8f * j, 950f, 0.3f * H, 0.42f * H, hh * 0.25f, hh, 0.92f, off + new Vector2(0f, -1f), 1)
                      .Floor().Turn(lean).Pop(130f).Env(10f, 360f).DissolveOut(260f).Kind(j == 0 ? LayerKind.Main : LayerKind.Detail);
                }
        }
    }
}
