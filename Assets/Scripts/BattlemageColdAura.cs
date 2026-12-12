using UnityEngine;

namespace ZenoniaProto
{
    /// <summary>
    /// Cold-air aura on every Battlemage punch (user 10/12/2026: "lúc battle mage đấm thì xung quanh cũng có luồng khi luôn, mỗi lần attack ấy"),
    /// redesigned the same day as "Frost Qi Burst" (user: "cái khí tỏa ra ở attack của battlemage hiện tại xấu quá"; ChatGPT diagnosis + numbers
    /// verbatim in docs/reference/vfx-hybrid-recipe/battlemage-cold-aura-redesign-chatgpt.md). The old aura (a spinning wind ring round the feet +
    /// tall upright wisps) read as a buff circle and blue flames unrelated to the punch. Now the cold air is pushed out BY the punch:
    ///  A gauntlet wind: soft streaks leaving the fist along the punch (the main layer, kept even for strangers);
    ///  B body flow: low C / S ribbons curling round the waist, mostly behind the body, never above the chest;
    ///  C ground mist: loose low mist clusters drifting back against the punch (no closed ring);
    ///  D frost dust: tiny ice glints from the fist to the waist;
    ///  W pressure wave (hit 4 + Cryo Punch only): one broken ring bursting out once on the ground (atlas B flipbook), never a spinning vortex.
    /// A new punch never clears the last one: the old particles just fade (ChatGPT P0, the combo stays continuous).
    /// Art (ChatGPT, same chat): atlas A Resources .../cryo-qi-flow.png 4 x 4 (0-3 straight streaks flying right, 4-7 C / S ribbons, 8-11 low mist,
    /// 12-15 ice dust); atlas B .../cryo-qi-wave.png 4 x 2 (8-frame top-down wave flipbook).
    /// </summary>
    public static class BattlemageColdAura
    {
        const string Flow = "Sprites/classes/wizard/fx/hybrid/cryo-qi-flow", Wave = "Sprites/classes/wizard/fx/hybrid/cryo-qi-wave";
        const int Grid = 4, Streak0 = 0, Ribbon0 = 4, Mist0 = 8, Dust0 = 12, Cells = 4, WaveCols = 4, WaveFrames = 8;
        static float H { get { return BattlemageLook.H; } }

        /// <summary>Profile: 0-3 = basic hits 1-4, 4 = Cryo Punch.</summary>
        public const int Skill = 4;

        // User 10/12 "khí gì lạt nhách vậy" (R3.1 too faint): ~1.5-2x alpha / size / count over ChatGPT "Frost Qi Burst" R3.1 table per profile (attack 1 / 2 / 3 / 4 / Cryo Punch); alphas above the V1 0.28-0.55 because the soft
        // painted texture shows far less than the alpha passed (V1 numbers were invisible in game, r1 capture). ChatGPT score R3.1: 9.2 / 10.
        static readonly int[] WindN = { 2, 2, 3, 4, 5 }, BodyN = { 2, 2, 2, 3, 3 }, MistN = { 2, 2, 2, 3, 3 }, DustN = { 5, 6, 7, 10, 14 };
        static readonly float[] WindLen = { 0.8f, 0.9f, 1.0f, 1.2f, 1.5f }, WindA = { 0.95f, 0.95f, 1f, 1f, 1f }, WindMs = { 200f, 220f, 240f, 280f, 320f },
                                BodyA = { 0.85f, 0.88f, 0.9f, 0.95f, 0.95f }, BodyMs = { 240f, 260f, 280f, 320f, 360f },
                                MistA = { 0.6f, 0.62f, 0.65f, 0.7f, 0.6f }, MistMs = { 300f, 320f, 340f, 400f, 450f }, DustMs = { 180f, 200f, 220f, 320f, 450f };
        // pressure wave (hit 4, Cryo Punch): diameter start / end (H), life, peak alpha, start delay after the release
        static readonly float[] WaveD0 = { 0.65f, 0.7f }, WaveD1 = { 1.7f, 2.2f }, WaveMs = { 180f, 240f }, WaveA = { 0.4f, 0.6f }, WaveAt = { 20f, 30f },
                                WaveFrac = { 0.66f, 0.78f, 0.84f, 0.88f, 0.86f, 0.85f, 0.84f, 0.81f };   // painted ring width / cell per frame (measured after the cut)

        public static bool Ready { get { return HybridFxAssets.Has(Flow); } }

        /// <summary>Cryo Punch release (the caster's own skill context): fist point + punch direction from the cast.</summary>
        public static void Play(SkillContext ctx)
        {
            HeroController hero = ctx.Body.Hero;
            if (hero == null) return;
            Play(hero, Skill, HeroFx.WizardFist(ctx.Feet, ctx.Dir), ctx.Dir);
        }

        /// <summary>Basic hit `profile` 0-3 (out of range = hit 1) or 4 = Cryo Punch, without a known fist: the air leaves the body's middle, facing.</summary>
        public static void Play(HeroController hero, int profile)
        {
            if (hero == null) return;
            Play(hero, profile, hero.Position + new Vector2(0f, 0.45f * H), Vector2.zero);
        }

        /// <summary>The aura of one punch: `tip` = the fist as the punch leaves it, `dir` = punch direction on the ground (zero = the hero's facing).</summary>
        public static void Play(HeroController hero, int profile, Vector2 tip, Vector2 dir)
        {
            if (hero == null || !Ready || !FeelConfig.FxOn) return;
            int k = Mathf.Clamp(profile, 0, Skill);
            if (dir.sqrMagnitude < 0.0001f) dir = HeroSkillBody.DirOf(hero.Facing);
            dir.Normalize();
            Vector2 feet = hero.Position;
            float dim = ClericLightFx.DimFor(hero, null), deg = HybridFxAssets.ScreenAngle(tip, dir);
            var fx = ClericLightFx.Create("BmColdAura", feet, hero, MistMs[k] + 200f, dim);
            FxTier lod = fx.Lod;
            Vector2 sd = BattlemageLook.Dir(deg);                                         // punch direction ON SCREEN
            if (k >= 3) PressureWave(fx, k == Skill ? 1 : 0, lod);
            fx.At(0f, f =>
            {
                Vector2 tipOff = tip - f.Anchor;                                          // the fist relative to the (followed) feet
                GauntletWind(f, k, lod, tipOff, sd, deg);
                if (lod == FxTier.Far) return;                                            // strangers: the gauntlet wind (+ Cryo wave) only
                BodyFlow(f, k, lod, sd);
                GroundMist(f, k, lod, sd);
                FrostDust(f, k, lod, tipOff, sd);
            });
        }

        /// <summary>A: streaks torn out of the fist along the punch, +-15 deg, 2.5-3.5 H/s, picked from cells 0-3 (painted flying right).</summary>
        static void GauntletWind(ClericLightFx f, int k, FxTier lod, Vector2 tipOff, Vector2 sd, float deg)
        {
            int n = lod == FxTier.Own ? WindN[k] : lod == FxTier.Near ? Mathf.CeilToInt(WindN[k] * 0.6f) : 1;
            var e = new HybridFxEmitter(f, "AuraWind", HybridFxAssets.Sheet(Flow, 0.45f), Grid, Streak0, Cells, HybridFxEmitter.Anim.Pick, grow: true, orderOffset: 2, max: 8);
            Fade(e, WindCurve);
            for (int i = 0; i < n; i++)
            {
                float sgn = i % 2 == 0 ? 1f : -1f, a = deg + sgn * (k >= 3 ? Random.Range(18f, 28f) : Random.Range(12f, 22f));   // peel off both sides of the arm
                Vector2 v = BattlemageLook.Dir(a);
                Vector2 side = new Vector2(-sd.y, sd.x) * sgn * Random.Range(0.08f, 0.15f) * H;   // shifted off the punch axis so the fist bolt never hides it
                float len = WindLen[k] * Random.Range(0.9f, 1.1f);
                e.Emit(HybridFxAssets.Point(f.Anchor, tipOff - sd * Random.Range(0.15f, 0.22f) * H + side), HybridFxAssets.Vel(v * Random.Range(1.3f, 1.9f) * H),
                       len / 0.85f * 1.25f * H, new Color(1f, 1f, 1f, WindA[k]), WindMs[k] * Random.Range(0.9f, 1.1f) / 1000f, -a, 0f);   // cell painted ~85 % of its width
            }
        }

        /// <summary>B: low C / S ribbons curling round the waist (0.25-0.45 H up, 0.3-0.45 H out, tilted 20-40 deg), 75 % behind the body.</summary>
        static void BodyFlow(ClericLightFx f, int k, FxTier lod, Vector2 sd)
        {
            int n = lod == FxTier.Own ? BodyN[k] : Mathf.CeilToInt(BodyN[k] * 0.5f);
            Material m = HybridFxAssets.Sheet(Flow, 0.35f);
            int cells = k <= 1 ? 2 : Cells;                                                // hits 1-2: single C / S strokes only (cells 4-5)
            HybridFxEmitter back = null, front = null;
            for (int i = 0; i < n; i++)
            {
                bool behind = i >= 2 && i % 2 == 1;                                                    // 1st in front round the legs, 2nd behind (behind ones hide under wings / cape)
                float side = (i % 2 == 0 ? -1f : 1f) * Mathf.Sign(sd.x == 0f ? 1f : -sd.x); // the first one trails behind the punch
                float r = Random.Range(0.4f, 0.55f) * H, up = (behind ? Random.Range(0.3f, 0.45f) : Random.Range(0.08f, 0.2f)) * H;   // front ones round the hips, below the chest
                Vector2 off = new Vector2(side * r, up + (behind ? 0.03f : -0.06f) * H);
                float tilt = side * Random.Range(20f, 40f), w = Random.Range(0.7f, 0.95f) * H;
                Vector2 v = new Vector2(-side * 0.25f, Random.Range(0.35f, 0.55f)) * H;     // rise + curl in toward the body's axis
                HybridFxEmitter e;
                if (behind) e = back ?? (back = Behind(new HybridFxEmitter(f, "AuraBodyBack", m, Grid, Ribbon0, cells, HybridFxEmitter.Anim.Pick, max: 8), f));
                else e = front ?? (front = new HybridFxEmitter(f, "AuraBodyFront", m, Grid, Ribbon0, cells, HybridFxEmitter.Anim.Pick, max: 4));
                e.Emit(HybridFxAssets.Point(f.Anchor, off), HybridFxAssets.Vel(v), w, new Color(1f, 1f, 1f, BodyA[k]), BodyMs[k] * Random.Range(0.9f, 1.1f) / 1000f, tilt, side * -30f);
            }
        }

        // ChatGPT R3.1: the gauntlet wind bursts out on the punch and dies fast with a soft tail (spam stays calm)
        static readonly GradientAlphaKey[] WindCurve = { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.1f), new GradientAlphaKey(0.85f, 0.3f),
                                                         new GradientAlphaKey(0.35f, 0.5f), new GradientAlphaKey(0.08f, 0.75f), new GradientAlphaKey(0f, 1f) };

        /// <summary>Replaces an emitter's alpha-over-life curve.</summary>
        static void Fade(HybridFxEmitter e, GradientAlphaKey[] keys)
        {
            var col = e.Ps.colorOverLifetime;
            var g = new Gradient();
            g.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) }, keys);
            col.color = g;
        }

        /// <summary>Sorts an emitter just behind the followed hero (behind-the-body air).</summary>
        static HybridFxEmitter Behind(HybridFxEmitter e, ClericLightFx f)
        {
            e.Ps.GetComponent<ParticleSystemRenderer>().sortingOrder = GameConfig.OrderBase(f.Anchor.y) - 3;
            return e;
        }

        /// <summary>C: loose low mist flat on the ground 0.3-0.55 H from the feet, drifting back against the punch, 0.75 -> 1.3 x, no additive.</summary>
        static void GroundMist(ClericLightFx f, int k, FxTier lod, Vector2 sd)
        {
            int n = lod == FxTier.Own ? MistN[k] : 1;
            Vector2 back = new Vector2(-sd.x, -sd.y * ClericLightFx.Squash);
            for (int i = 0; i < n; i++)
            {
                float a = Mathf.Atan2(back.y, back.x) * Mathf.Rad2Deg + (n == 1 ? 0f : Mathf.Lerp(-80f, 80f, i / (float)(n - 1))) + Random.Range(-20f, 20f);
                Vector2 d = BattlemageLook.Dir(a), at = new Vector2(d.x, d.y * ClericLightFx.Squash) * Random.Range(0.3f, 0.55f) * H;
                float w = (k == Skill ? Random.Range(0.7f, 0.9f) : Random.Range(0.75f, 1.0f)) * H, ms = MistMs[k] * Random.Range(0.9f, 1.1f);
                Vector2 drift = new Vector2(back.x, back.y) * Random.Range(0.45f, 0.75f) * H * ms / 1000f;
                f.Ground(HybridFxAssets.Cell(Flow, Grid, Mist0 + Random.Range(0, Cells), 0.25f), 0f, ms, w * 0.75f, w * 1.3f, MistA[k], 0.5f, 0f, 2, at)
                 .Turn(0f).Move(drift).Env(40f, ms * 0.55f);
            }
        }

        /// <summary>D: tiny ice glints (each 0.025-0.065 H on screen) from the fist toward the waist, 0.6-1.2 H/s, spinning 90-180 deg/s.</summary>
        static void FrostDust(ClericLightFx f, int k, FxTier lod, Vector2 tipOff, Vector2 sd)
        {
            int n = lod == FxTier.Own ? DustN[k] : DustN[k] / 2;
            if (n <= 0) return;
            var e = new HybridFxEmitter(f, "AuraDust", HybridFxAssets.Sheet(Flow, 0.2f), Grid, Dust0, Cells, HybridFxEmitter.Anim.Pick, orderOffset: 3, max: 16);
            Vector2 waist = new Vector2(0f, 0.4f * H);
            for (int i = 0; i < n; i++)
            {
                Vector2 from = Vector2.Lerp(tipOff, waist, Random.value) + Random.insideUnitCircle * 0.08f * H;
                Vector2 v = (sd * Random.Range(0.3f, 1f) + Random.insideUnitCircle * 0.8f).normalized * Random.Range(0.6f, 1.2f) * H;
                float spin = Random.Range(90f, 180f) * (Random.value < 0.5f ? -1f : 1f);
                e.Emit(HybridFxAssets.Point(f.Anchor, from), HybridFxAssets.Vel(v), Random.Range(0.22f, 0.34f) * H, new Color(1f, 1f, 1f, Random.Range(0.85f, 1f)),
                       DustMs[k] * Random.Range(0.85f, 1.15f) / 1000f, Random.Range(0f, 360f), spin);   // a cell holds a few shards: 0.12-0.2 H cell = 0.03-0.06 H shard
            }
        }

        /// <summary>W: hit 4 / Cryo Punch: the 8-frame broken pressure ring flat on the ground, bursting d0 -> d1 once (w = 0 hit 4, 1 Cryo).</summary>
        static void PressureWave(ClericLightFx fx, int w, FxTier lod)
        {
            if (!HybridFxAssets.Has(Wave) || (lod == FxTier.Far && w == 0)) return;
            float a = WaveA[w] * (lod == FxTier.Far ? 0.65f : 1f), ms = WaveMs[w], frame = ms / WaveFrames;
            for (int i = 0; i < WaveFrames; i++)
            {
                float t0 = WaveAt[w] + i * frame, t1 = t0 + frame * 1.35f;               // frames overlap a little so the flipbook never blinks
                float d = Mathf.Lerp(WaveD0[w], WaveD1[w], 1f - (1f - i / (float)(WaveFrames - 1)) * (1f - i / (float)(WaveFrames - 1))) * H / WaveFrac[i];   // ease-out; the painting grows too, so size by the painted ring
                fx.Ground(HybridFxAssets.Cell(Wave, WaveCols, i, 0.1f), t0, t1, d, d * 1.04f, a, ClericLightFx.Squash, 0f, 3).Turn(0f)
                  .Env(i == 0 ? 20f : 0f, i == WaveFrames - 1 ? frame : 0f);
            }
        }
    }
}
