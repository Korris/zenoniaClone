using UnityEngine;
using ZenoniaProto.Rpg;

namespace ZenoniaProto
{
    /// <summary>
    /// Cryo Punch V2 impact "Glacial Detonation" (ChatGPT design, docs/reference/vfx-hybrid-recipe/cryo-punch-glass-vs-hybrid-chatgpt.md section 4):
    /// one big detonation + two smaller pulses for the 3 damage numbers (SkillHitSplit), not three blasts. Times from T = the real contact:
    ///  T+15 white-cyan flash 1.5 H; painted 16-frame detonation flipbook (HYBRID) peaking at 3.2 H, ~280 ms; air shock ring 2.8 H / 150 ms and
    ///  ground shock ring 3.4 H / 240 ms; GLASS shards: 9 big 0.30-0.55 H (350-450 ms), 14 medium 0.12-0.25 H, 16 small 0.04-0.09 H, spinning
    ///  180-360 deg/s, ~65 % flying on along the punch; 7 frost mist clusters; frost decal 2.4 H (GLASS frost disc + crack) gone by T+750;
    ///  hit 2 pulse 1.6 H, hit 3 pulse 0.9 H; kick 5.5 px + shake 0.22 on the hit, 0.06 on hit 2, no hit-stop (local player only).
    /// Since V2.1 (user 10/12: "cú đấm nổ lan ra chứ sao dính có 1 mục tiêu") the detonation is real area damage (SkillTable ImpactRadius
    /// CryoPunchBlastTiles): the ground shock ring ends on that edge, frost on every monster caught. Range end = the same detonation.
    /// </summary>
    public static class WizardCryoPunchDetonation
    {
        static float H { get { return BattlemageLook.H; } }
        static float lastShake = -10f;

        public static void Play(SkillContext ctx, SkillEffect e, Vector2 boltPos, Vector2 screenDir, float dim, bool hit, bool blast)
        {
            // SkillBolt flies at feet + 6: the blast stands on the ground = the damage centre (ground rings / decal / slow); the painted burst is
            // pushed 0.3 H on along the punch (r1: a 3.2 H blast on a target 2 H away swallowed the caster)
            Vector2 g = boltPos + new Vector2(0f, -6f), burst = g + screenDir * 0.3f * H;
            // V2.1 (user 10/12): the fist detonates over SkillTable.CryoPunchBlastTiles: the ground shock ring ends exactly on that edge
            float area = blast ? Mathf.Max(8f, e.ImpactRadius * ctx.Units) : 0f;
            float deg = Mathf.Atan2(screenDir.y, screenDir.x) * Mathf.Rad2Deg, k = hit || blast ? 1f : 0.6f;
            Vector2 chest = new Vector2(0f, 0.62f * H);
            float blastD = 3.2f * H / 0.95f * k, ringD = area > 0f ? 2f * area : 3.4f * H * k;                                           // painted blast spans ~95 % of its cell at the peak
            var fx = ClericLightFx.Create("BmCryoBlast", g, null, 900f, dim);
            // r2 review: the caster must read through the blast. Aiming up the blast stands behind her; aiming down / close it covered her face:
            // whenever the caster is behind the blast's foot or inside its reach, every upright piece sorts just behind the caster
            HeroController caster = ctx.Body.Hero;
            int behind = int.MinValue;
            if (caster != null && (caster.Position.y < g.y - 2f || (caster.Position - burst).magnitude < 0.55f * blastD))
            {
                behind = GameConfig.OrderBase(caster.Position.y) - 14;
                fx.OverAt(behind);
            }
            Vector2 push = burst - g;
            // white flash 15-40 ms (r2 / r4 reviews: shorter, so the crystal faces read again)
            fx.Upright(BattlemageLook.Flash(BattlemageLook.Cryo), ClericLightFx.Band.Over, false, 15f, 40f, 0.8f * H * k, 1.5f * H * k, 0.8f * H * k, 1.5f * H * k, 0.85f, push + chest, 9)
              .Upright(BattlemageHybridArt.IceCell(BattlemageHybridArt.Sparkle, 0.8f), ClericLightFx.Band.Over, false, 15f, 60f, 0.4f * H * k, 1.1f * H * k, 0.4f * H * k, 1.1f * H * k, 0.9f, push + chest, 10).Pop(25f)
              // air shock ring (camera-facing) and the ground shock ring 0.4 H -> the AoE edge in ~110 ms, alpha 0.8 -> 0 by 220 ms
              .Upright(BattlemageHybridArt.IceCell(BattlemageHybridArt.IceRing, 0.8f), ClericLightFx.Band.Over, false, 10f, 160f, 0.5f * H * k, 2.8f * H * k, 0.5f * H * k, 2.8f * H * k, 0.5f, push + chest, 8).Env(0f, 90f)
              .Ground(BattlemageHybridArt.IceCell(BattlemageHybridArt.IceRing, 0.8f), 0f, 220f, 0.4f * H, ringD, 0.8f, ClericLightFx.Squash, 0f, 6).Turn(0f).Env(0f, 110f)
              // frost left on the ground: GLASS frost disc + painted crack (2.3-2.4 H), gone by T+750
              .Ground(HybridFxAssets.GlassCell(BattlemageHybridArt.GroundV2Atlas, 2, BattlemageHybridArt.GroundDisc, 0.75f), 30f, 750f, 1.9f * H * k, 2.35f * H * k, 0.9f, ClericLightFx.Squash, 0f, 2).Env(60f, 320f)
              .Ground(BattlemageHybridArt.IceCell(BattlemageHybridArt.IceCrack, 0.4f), 40f, 750f, 1.7f * H * k, 2.1f * H * k, 0.6f, ClericLightFx.Squash, 0f, 3).Env(60f, 300f);
            if (hit) Pulses(fx, ctx.Def.Id, push + chest);
            Flipbook(fx, push + new Vector2(0f, WizardCryoPunchArt.BlastFoot * blastD), blastD, screenDir);

            Material glass = WizardCryoPunchArt.ShardGlass;
            int sg = WizardCryoPunchArt.ShardGrid;
            var big = new HybridFxEmitter(fx, "CryoShardsBig", glass, sg, WizardCryoPunchArt.BigShard0, Mathf.Min(4, WizardCryoPunchArt.BigShards), HybridFxEmitter.Anim.Pick,
                HybridFxEmitter.Shape.Billboard, 160f, 1.2f, orderOffset: 8, max: 16);
            var mid = new HybridFxEmitter(fx, "CryoShardsMid", glass, sg, WizardCryoPunchArt.BigShard0, WizardCryoPunchArt.BigShards, HybridFxEmitter.Anim.Pick,
                HybridFxEmitter.Shape.Billboard, 180f, 1.4f, orderOffset: 7, max: 24);
            var small = new HybridFxEmitter(fx, "CryoShardsSmall", glass, sg, WizardCryoPunchArt.SmallShard0, WizardCryoPunchArt.SmallShards, HybridFxEmitter.Anim.Pick,
                HybridFxEmitter.Shape.Billboard, 200f, 1.8f, orderOffset: 7, max: 24);
            var mist = new HybridFxEmitter(fx, "CryoMist", BattlemageHybridArt.IceSheet, BattlemageHybridArt.Grid, BattlemageHybridArt.FrostMist, 1, HybridFxEmitter.Anim.Pick, grow: true, orderOffset: -2, max: 10);
            if (behind != int.MinValue)
                foreach (HybridFxEmitter em in new[] { big, mid, small, mist })
                    em.Ps.GetComponent<ParticleSystemRenderer>().sortingOrder = behind + 2;
            fx.At(20f, f =>
              {
                  Spray(big, burst, chest, deg, 9, 0.3f, 0.47f, 70f, 130f, 0.35f, 0.45f, k);    // r2 review: biggest group -15 %
                  Spray(mid, burst, chest, deg, 14, 0.12f, 0.25f, 80f, 150f, 0.22f, 0.35f, k);
                  Spray(small, burst, chest, deg, 16, 0.04f, 0.09f, 90f, 170f, 0.12f, 0.25f, k);
              })
              .At(60f, f => mist.Burst(7, g, new Vector2(0f, 0.3f * H), 90f, 90f, 10f, 26f, 0.55f * H * k, 0.8f * H * k, new Color(0.9f, 0.97f, 1f, 0.22f), 0.4f, 0.5f, 30f));
            if (e.Status.Kind == StatusKind.Slow)
            {
                if (area <= 0f) { if (hit) SlowFrost(g, e.Status.Ms, dim); }
                else
                {
                    int n = 0;                                                            // frost on every monster the detonation caught (max 6)
                    foreach (Monster m in Monster.All)
                        if (m != null && !m.IsDying && (m.Feet - g).sqrMagnitude <= (area + 6f) * (area + 6f) && n++ < 6) SlowFrost(m.Feet, e.Status.Ms, dim);
                }
            }
            if (ctx.Body.IsLocal && FeelConfig.FxOn)
            {
                // r2 review: kick 6 px / 120 ms + trauma 0.25, NO hit-stop / freeze. Spamming (test CD 0, user hates stutter): trauma adds up in
                // CameraFollow, so only one shake per 450 ms; the kick never stacks (it keeps the larger remaining one)
                CameraFollow.Kick(hit || blast ? 6f : 3f, 120f);
                float now = Time.unscaledTime;
                if (now - lastShake > 0.45f)
                {
                    lastShake = now;
                    CameraFollow.SkillShake(hit || blast ? 0.25f : 0.1f);
                }
            }
        }

        // r2 review playback of the 16 painted frames: F1-3 in 20 ms, F4-6 in 60, F7-10 in 80, F11-16 in 120 (280 ms): a punch bursting, not ice growing
        static readonly float[] FrameStart = BuildFrameStarts();
        static float[] BuildFrameStarts()
        {
            float[] groupMs = { 20f, 60f, 80f, 120f };
            int[] groupN = { 3, 3, 4, 6 };
            var t = new float[WizardCryoPunchArt.BlastFrames + 1];
            int i = 0;
            float at = 0f;
            for (int gi = 0; gi < 4; gi++)
                for (int j = 0; j < groupN[gi]; j++) { t[i++] = at; at += groupMs[gi] / groupN[gi]; }
            t[i] = at;
            return t;
        }

        /// <summary>The detonation flipbook as one quad per painted frame (Band.Over: follows OverAt), stretched 1.15 x along the punch and
        /// 0.9 x across it until T+80, back to 1:1 by T+140 (r2 review: momentum, the punch bursts on along its line).</summary>
        static void Flipbook(ClericLightFx fx, Vector2 off, float d, Vector2 screenDir)
        {
            bool across = Mathf.Abs(screenDir.x) >= Mathf.Abs(screenDir.y);      // punch mostly sideways on screen: stretch the width
            for (int i = 0; i < WizardCryoPunchArt.BlastFrames; i++)
            {
                float t0 = FrameStart[i], t1 = FrameStart[i + 1] + 4f, s = t0 < 80f ? 1f : Mathf.Clamp01((t0 - 80f) / 60f);
                float along = Mathf.Lerp(1.15f, 1f, s), side = Mathf.Lerp(0.9f, 1f, s);
                float w = d * (across ? along : side), h = d * (across ? side : along);
                fx.Upright(WizardCryoPunchArt.BlastCell(i), ClericLightFx.Band.Over, false, t0, t1, w, w, h, h, i >= 13 ? 0.8f : 1f, off, 6)
                  .Env(0f, i == WizardCryoPunchArt.BlastFrames - 1 ? 30f : 0f);
            }
        }

        /// <summary>65 % of the shards fly on along the punch (cone +-35 deg), the rest spread to the sides (+-90 deg); spin 180-360 deg/s.</summary>
        static void Spray(HybridFxEmitter em, Vector2 g, Vector2 off, float deg, int n, float s0, float s1, float v0, float v1, float l0, float l1, float k)
        {
            int on = Mathf.RoundToInt(n * 0.65f);
            em.Burst(on, g, off, deg, 35f, v0 * k, v1 * k, s0 * H * k, s1 * H * k, Color.white, l0, l1, 360f);
            em.Burst(n - on, g, off, deg, 95f, v0 * 0.7f * k, v1 * 0.8f * k, s0 * H * k, s1 * H * k, Color.white, l0, l1, 300f);
        }

        /// <summary>The big pulse is T+15; hit 2 (1.6 H) and hit 3 (0.9 H) follow the damage numbers (SkillHitSplit: StartDelay + i x Interval).</summary>
        static void Pulses(ClericLightFx fx, string skillId, Vector2 chest)
        {
            HitSplit s = SkillHitSplit.For(skillId);
            int n = fx.Own ? Mathf.Clamp(s.Hits, 1, 3) : 1;
            for (int i = 1; i < n; i++)
            {
                float t = 15f + i * s.IntervalMs, d = (i == 1 ? 1.6f : 0.9f) * H;
                fx.Upright(BattlemageLook.Flash(BattlemageLook.Cryo), ClericLightFx.Band.Over, false, t, t + 90f, d * 0.4f, d, d * 0.4f, d, i == 1 ? 0.35f : 0.25f, chest, 9)
                  .Upright(BattlemageHybridArt.IceCell(BattlemageHybridArt.Sparkle, 1.2f), ClericLightFx.Band.Over, false, t, t + 80f, d * 0.3f, d * 0.7f, d * 0.3f, d * 0.7f, 0.9f, chest, 10).Pop(30f);
            }
        }

        /// <summary>Slow (2 s): thin frost on the target's feet + a few cold crystals drifting up, not the blast held for 2 s.</summary>
        static void SlowFrost(Vector2 g, float ms, float dim)
        {
            if (ClericLightFx.TierOf(dim) == FxTier.Far) return;
            var fx = ClericLightFx.Create("BmCryoSlow", g, null, ms, dim);
            var snow = new HybridFxEmitter(fx, "SlowSnow", BattlemageHybridArt.IceSheet, BattlemageHybridArt.Grid, BattlemageHybridArt.Snowflake, 1, HybridFxEmitter.Anim.Pick);
            fx.Ground(BattlemageLook.Fill(BattlemageLook.Cryo), 300f, ms, 0.6f * H, 0.65f * H, 0.55f).Env(150f, 300f).Kind(LayerKind.Glow);
            for (float t = 450f; t < ms - 200f; t += 450f)
                fx.At(t, f => snow.Burst(2, g, new Vector2(0f, 0.25f * H), 90f, 60f, 5f, 10f, 0.08f * H, 0.12f * H, new Color(1f, 1f, 1f, 0.85f), 0.4f, 0.6f, 60f));
        }
    }
}
