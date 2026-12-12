using UnityEngine;
using ZenoniaProto.Rpg;

namespace ZenoniaProto
{
    /// <summary>
    /// Skill 8 Stellar Zero / Tinh Tú Tuyệt Không (Battlemage ultimate, spec skill 8, concept skill-vfx-preview-8-stellar-zero.png). Since 09/12
    /// (user: "kết thúc lẹ quá chưa kịp thấy cú đấm", "rơi 3 lần và lần cuối nhìn lực nhất") THREE painted fists fall, one per Strike of SkillTable
    /// (300 / 300 / 600 %, 3.5-tile circle, freeze 2 s on the 3rd; landing = each Strike AtMs, read here):
    ///  - 0-450 ms: violet charge aura round the hero + both gauntlet cores;
    ///  - 450 ms on: astral matrix at the point at the gameplay radius (cyan / gold rune rings);
    ///  - fists 1-2 (2.2 / 2.4 H, slightly off centre): appear 550 ms before landing, hang 250 ms (glow builds), fall 300 ms, stay on the ground 300 ms;
    ///    small impact each (flash, cyan ring, sparks, light shake);
    ///  - fist 3 (3.5 H, dead centre): appears 650 ms before, hangs 300 ms, falls 350 ms, stays 350 ms; the full impact: white flash, cyan shockwave
    ///    to the rim, 16 ice crystals, 30 star sparks, frost decal, gold star ring, freeze blocks, strong shake + short hit-stop; then all dissolves.
    /// </summary>
    public static class WizardStellarZeroFx
    {
        const float MatrixMs = 450f;

        public static void Cast(SkillContext ctx)
        {
            SkillEffect[] strikes = Strikes(ctx.Def);
            if (strikes.Length == 0) return;
            SkillEffect last = strikes[strikes.Length - 1];
            float H = BattlemageLook.H, r = last.Radius * ctx.Units, d = 2f * r, hit = last.AtMs, end = hit + 1050f;   // the centre cracks linger ~300 ms after the last fist fades (review P2)
            Vector2 centre = ctx.Ground ?? (ctx.Feet + ctx.Dir * last.Range * ctx.Units);
            ClericLightLook.Pal ice = BattlemageLook.Frost, gold = BattlemageLook.Star, astral = BattlemageLook.Astral, cryo = BattlemageLook.Cryo;
            HeroController hero = ctx.Body.Hero;
            float dim = ClericLightFx.DimFor(hero, null);
            WizardGauntletChargeFx.PlayAt(ctx, astral, 0.75f, 18, true, cryo, MatrixMs, false);
            ClericLightFx.Create("BmStellarAura", ctx.Feet, hero, MatrixMs + 300f, dim)
                .Ground(BattlemageLook.M(ClericLightLook.RuneRing, astral, ClericLightLook.Role.Arc), 0f, MatrixMs + 250f, 1.2f * H, 1.8f * H, 0.85f, ClericLightFx.Squash, 90f, 5).Reveal(200f).Arc(6f, 0f, 3).Env(60f, 200f)
                .Upright(BattlemageLook.Flash(astral), ClericLightFx.Band.Behind, false, 0f, MatrixMs + 200f, 0.8f * H, 1.8f * H, 1f * H, 2f * H, 0.5f, new Vector2(0f, 0.5f * H), -1).Env(200f, 150f).Kind(LayerKind.Glow);

            var fx = ClericLightFx.Create("BmStellarZero", centre, null, end, dim);
            fx.Ground(BattlemageLook.M(ClericLightLook.RuneRing, cryo, ClericLightLook.Role.Arc), MatrixMs, end, d * 0.3f, d / 0.955f, 0.85f, ClericLightFx.Squash, 20f, 6).Reveal(300f).Arc(3f, 0f, 3).Env(60f, 500f)
              .Ground(BattlemageLook.M(ClericLightLook.SigilStar, gold, ClericLightLook.Role.Line), MatrixMs + 80f, end, d * 0.2f, d * 0.72f, 0.8f, ClericLightFx.Squash, -25f, 7).Reveal(300f).Env(60f, 500f)
              .Ground(BattlemageLook.Fill(cryo), MatrixMs, end, d * 0.4f, d * 1.05f, 1f).Env(200f, 500f).Kind(LayerKind.Glow);

            // Fists 1 .. n-1: lighter slams a little off centre (inside the circle, which they hit whole).
            Vector2[] offs = { new Vector2(-0.32f, 0.12f), new Vector2(0.3f, -0.1f), new Vector2(0f, 0.25f) };
            for (int i = 0; i < strikes.Length - 1; i++)
            {
                float land = strikes[i].AtMs, size = 2.2f + 0.2f * i;
                Vector2 at = centre + new Vector2(offs[i % 3].x * r, offs[i % 3].y * r * (ClericLightFx.Deep ? 1f : ClericLightFx.Squash));
                WizardStellarFist.Launch(fx, at, new WizardStellarFist.Plan(land - 550f, land - 300f, land, 300f, size, 2.8f));
                SmallImpact(ctx, fx, at, land, r, ice, cryo, gold);
                WizardStellarIceBurst.Launch(fx, at, land, 0.45f * 1.4f * 3.5f * H, 0.6f);   // the final fist's burst at 45 %, alpha 0.6 (review P1)
            }

            // Fist 3: the full impact.
            WizardStellarFist.Launch(fx, centre, new WizardStellarFist.Plan(hit - 650f, hit - 350f, hit, 350f, 3.5f, 3.4f));
            WizardStellarIceBurst.Launch(fx, centre, hit, 1.4f * 3.5f * H, 1f);             // ice fan ~1.6 x the fist's width, under the knuckles
            fx.Ground(BattlemageLook.M(ElementLightLook.Snowflake, ice, ClericLightLook.Role.Glyph), hit, end, d * 0.8f, d, 0.28f, ClericLightFx.Squash, 0f, 4).Env(40f, 450f)
              .Ground(BattlemageLook.M(BattlemageLook.Crack, cryo, ClericLightLook.Role.Line), hit, end, d * 0.6f, d * 0.85f, 0.8f, ClericLightFx.Squash, 0f, 5).Turn(Random.value * 360f).Env(30f, 450f)
              .Ground(BattlemageLook.M(BattlemageLook.Crack, ice, ClericLightLook.Role.Line), hit, end, d * 0.3f, d * 0.45f, 0.45f, ClericLightFx.Squash, 0f, 5).Turn(Random.value * 360f).Env(30f, 250f) // centre crack: the fist's mark
              .Ground(BattlemageLook.Ring(cryo), hit, hit + 200f, 0.3f * H, d / 0.78f, 1f, ClericLightFx.Squash, 0f, 9).Env(0f, 90f)          // shockwave reaches the rim in 200 ms (review P1)
              .Ground(BattlemageLook.M(BattlemageLook.Shock, ice, ClericLightLook.Role.Line), hit + 20f, hit + 240f, 0.3f * H, d / 0.867f * 1.05f, 0.7f, ClericLightFx.Squash, 0f, 9).Env(0f, 110f).Kind(LayerKind.Detail)
              .Ground(BattlemageLook.Ring(gold), hit + 200f, hit + 600f, 0.4f * H, d / 0.78f * 1.08f, 0.85f, ClericLightFx.Squash, 0f, 10).Env(30f, 200f)      // second gold star ring
              .Upright(BattlemageLook.Flash(cryo), ClericLightFx.Band.Over, false, hit, hit + 260f, 0.6f * H, 3.4f * H, 0.6f * H, 3.4f * H, 0.95f, new Vector2(0f, 10f), 4)
              .Upright(BattlemageLook.Glyph(BattlemageLook.Star5, gold), ClericLightFx.Band.Over, false, hit + 10f, hit + 380f, 0.5f * H, 1.5f * H, 0.5f * H, 1.5f * H, 0.5f, new Vector2(0f, 10f), 5).Pop(150f).Kind(LayerKind.Detail);
            IceClusters(fx, hit, end, r);
            WizardLightSkills.Pulses(fx, ctx.Def.Id, hit, BattlemageLook.Flash(gold), 0.6f * H, 1.4f * H, new Vector2(0f, 12f), 0.6f, last.Finisher);
            Color star = gold.Light, snow = ice.Light;
            Vector2 c10 = centre + new Vector2(0f, 10f);
            float freezeMs = last.Status.Kind == StatusKind.Freeze ? last.Status.Ms : 0f;
            fx.At(hit, f => f.Ring(true, c10, 30, r * 2.2f, 2f, 3.6f, star, 0.6f))
              .At(hit + 30f, f => f.Ring(true, c10, 16, r * 1.6f, 2f, 3f, snow, 0.5f))
              .At(hit, f => WizardLightSkills.MonsterFlashes(centre, r, f.Dim, ice, ElementLightLook.Snowflake))
              .At(hit, f => { if (freezeMs > 0f) WizardFreezeOverlayFx.Around(centre, r + 6f, freezeMs, f.Dim); })
              .At(hit, f => WizardLightSkills.Punch(ctx, 0.5f, 80f))           // the strongest shake + a short hit-stop on the last fist
              .At(hit + 520f, f => Mist(f, centre, r, snow));                  // aftermath: a few frost motes drifting off (review P2)
        }

        /// <summary>
        /// The 3rd fist's ice: 16 shards in 6 uneven clusters (review P1: a ring of thin spikes read as a fence), 2/3 of them rising from the inner half
        /// of the circle and leaning 25-45 degrees outward, 40 % wider, blue faces #478BCB with bright edges #C9F7FF so they read as ice blocks on snow.
        /// </summary>
        static void IceClusters(ClericLightFx fx, float hit, float end, float r)
        {
            float H = BattlemageLook.H;
            Material shard = BattlemageLook.Glyph(ElementLightLook.IceShard, BattlemageLook.IceBlock);
            float[] ang = { 0.35f, 1.6f, 2.55f, 3.7f, 4.6f, 5.6f }, dist = { 0.32f, 0.42f, 0.78f, 0.38f, 0.8f, 0.45f };
            int[] count = { 4, 3, 2, 3, 2, 2 };
            // Heights first: the 3 longest shards are cut 20 % and fade out 200-380 ms after the hit, once the wave reached the rim (review round 2 P2:
            // the long front shards kept pulling the eye after the burst), so the centre crack reads in the aftermath.
            var h = new float[16];
            for (int g = 0, n = 0; g < 6; g++)
                for (int j = 0; j < count[g]; j++, n++) h[n] = (0.75f + 0.75f * ((n * 7) % 5) / 4f) * H * (j == 0 ? 1.15f : 0.85f);
            var order = new int[16];
            for (int i = 0; i < 16; i++) order[i] = i;
            System.Array.Sort(order, (x, y) => h[y].CompareTo(h[x]));
            for (int g = 0, n = 0; g < 6; g++)
                for (int j = 0; j < count[g]; j++, n++)
                {
                    bool longest = n == order[0] || n == order[1] || n == order[2];
                    float a = ang[g] + (j - (count[g] - 1) * 0.5f) * 0.22f, rr = r * (dist[g] + 0.06f * ((j * 5) % 3 - 1)), hh = longest ? h[n] * 0.8f : h[n];
                    float lean = (25f + 20f * ((n * 3) % 4) / 3f) * (Mathf.Cos(a) >= 0f ? -1f : 1f), t1 = longest ? hit + 380f : end - 120f;
                    Vector2 off = ClericLightFx.GroundRing(a, rr);
                    fx.Upright(shard, ClericLightFx.Band.Over, true, hit + 12f * g + 6f * j, t1, 0.31f * H, 0.45f * H, hh * 0.25f, hh, 0.95f, off + new Vector2(0f, -1f), 1)
                      .Floor().Turn(lean).Pop(130f).Env(10f, longest ? 180f : 400f).Dissolve().Kind(j == 0 ? LayerKind.Main : LayerKind.Detail);
                }
        }

        /// <summary>4-6 soft frost motes drifting ~0.3 H sideways off the impact.</summary>
        static void Mist(ClericLightFx f, Vector2 centre, float r, Color snow)
        {
            float H = BattlemageLook.H;
            int n = f.Count(5);
            for (int i = 0; i < n; i++)
            {
                Vector2 at = centre + ClericLightFx.GroundRing(i * 1.3f + 0.4f, r * Random.Range(0.15f, 0.6f)) + new Vector2(0f, 0.2f * H);
                f.Emit(false, at, new Vector2(Random.Range(-1f, 1f) * 0.3f * H, 0.08f * H), Random.Range(9f, 14f), BattlemageLook.A(snow, 0.35f), 0.9f);
            }
        }

        /// <summary>The skill's Strike effects in time order (one per falling fist).</summary>
        static SkillEffect[] Strikes(SkillDef def)
        {
            var list = new System.Collections.Generic.List<SkillEffect>();
            foreach (SkillEffect e in def.Effects) if (e.Kind == EffectKind.Strike) list.Add(e);
            list.Sort((a, b) => a.AtMs.CompareTo(b.AtMs));
            return list.ToArray();
        }

        /// <summary>A lighter fist's landing at `at`: flash, small cyan ring + shock line, crack, sparks, monster flashes, light shake.</summary>
        static void SmallImpact(SkillContext ctx, ClericLightFx fx, Vector2 at, float t, float r, ClericLightLook.Pal ice, ClericLightLook.Pal cryo, ClericLightLook.Pal gold)
        {
            float H = BattlemageLook.H;
            Vector2 lift = at - fx.Anchor + new Vector2(0f, 8f);
            fx.Upright(BattlemageLook.Flash(cryo), ClericLightFx.Band.Over, false, t, t + 200f, 0.5f * H, 2f * H, 0.5f * H, 2f * H, 0.85f, lift, 4)
              .Upright(BattlemageLook.Glyph(BattlemageLook.Star5, gold), ClericLightFx.Band.Over, false, t + 10f, t + 260f, 0.4f * H, 0.9f * H, 0.4f * H, 0.9f * H, 0.45f, lift, 5).Pop(120f).Kind(LayerKind.Detail);
            Vector2 ground = at - fx.Anchor;
            fx.Ground(BattlemageLook.Ring(cryo), t, t + 260f, 0.3f * H, r * 1.3f, 0.9f, ClericLightFx.Squash, 0f, 9, ground).Env(0f, 110f)
              .Ground(BattlemageLook.M(BattlemageLook.Crack, cryo, ClericLightLook.Role.Line), t, t + 600f, 0.5f * H, r * 0.8f, 0.6f, ClericLightFx.Squash, 0f, 5, ground).Turn(Random.value * 360f).Env(30f, 250f);
            Color snow = ice.Light;
            fx.At(t, f => f.Ring(true, at + new Vector2(0f, 8f), 12, r * 1.2f, 1.6f, 2.8f, snow, 0.45f))
              .At(t, f => WizardLightSkills.MonsterFlashes(at, r, f.Dim, ice, ElementLightLook.Snowflake, 6))
              .At(t, f => WizardLightSkills.Punch(ctx, 0.18f, 0f));
        }
    }
}
