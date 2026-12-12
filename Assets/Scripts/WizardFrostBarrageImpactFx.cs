using UnityEngine;

namespace ZenoniaProto
{
    /// <summary>
    /// One normal hit of Frost Barrage v5 "Crystal Shatter" (WizardFrostBarrageHybridFx; numbers: ChatGPT docs/reference/vfx-hybrid-recipe/
    /// frost-barrage-v5-glacial-storm-chatgpt.md section C / 3 / 4), in the Absolute Frost 3D V7.3 language:
    /// touch point brightening from T-60 -> impact at T (additive flash 0.65 H, 50 ms; ice ring 0.2 -> 1.4 H in 150 ms; the painted shatter
    /// frost-shatter-v5 bursting from the touch point, fallback v3 frost-burst) -> +30..100 ms 8-10 painted GLASS shards (Absolute Frost particle
    /// atlas) fly out every way and 2-3 Absolute Frost painted crystals (AbsoluteFrost3DPaintedCrystal, 0.35-0.55 H of ice) pop up, full at
    /// +100..220, breaking +220..450 -> cold mist 1.2 H and a frost decal 0.9-1.2 H with a cold light pool (100-180 ms) fading by +650.
    /// `k` = the hit's intensity (Intensity table).
    /// </summary>
    public static class WizardFrostBarrageImpactFx
    {
        static float H { get { return BattlemageLook.H; } }
        const string AfDir = WizardFrostBarrageHybridFx.AfDir;
        public const int AfShard0 = 0, AfShards = 3, AfMist0 = 4, AfMists = 3, AfRing = 9, AfImpact = 10, AfGlow = 11;   // AbsoluteFrost3DParticles cells

        /// <summary>The particle systems one cast shares (shatter flipbook, glass debris, mist, sparkles).</summary>
        public sealed class Kit
        {
            readonly ClericLightFx fx;
            public readonly HybridFxEmitter Shatter, Frags, Mist, Sparks;
            public readonly bool ShatterV5, Af;

            public Kit(ClericLightFx fx)
            {
                this.fx = fx;
                Af = WizardFrostBarrageHybridFx.AfReady;
                ShatterV5 = WizardFrostBarrageHybridFx.Has(WizardFrostBarrageHybridFx.ShatterV5);
                Shatter = ShatterV5 ? new HybridFxEmitter(fx, "FbShatter", HybridFxAssets.Sheet(WizardFrostBarrageHybridFx.ShatterV5, 0.35f), 4, 0, 16, HybridFxEmitter.Anim.Flip, orderOffset: 2, max: 24)
                                    : new HybridFxEmitter(fx, "FbShatter", HybridFxAssets.Sheet(WizardFrostBarrageHybridFx.BurstTex, 0.6f), 4, 0, 8, HybridFxEmitter.Anim.Flip, orderOffset: 2, max: 24);
                Frags = Af ? new HybridFxEmitter(fx, "FbDebris", HybridFxAssets.GlassSheet(AfDir + "particle-atlas", 1.3f), 4, AfShard0, AfShards,
                                                 HybridFxEmitter.Anim.Pick, HybridFxEmitter.Shape.Billboard, 7f * H, 0.4f, orderOffset: 3, max: 96)
                           : new HybridFxEmitter(fx, "FbDebris", BattlemageHybridArt.IceSheet, BattlemageHybridArt.Grid, BattlemageHybridArt.IceShard0, BattlemageHybridArt.IceShards,
                                                 HybridFxEmitter.Anim.Pick, HybridFxEmitter.Shape.Billboard, 7f * H, 0.4f, orderOffset: 3, max: 96);
                Mist = Af ? new HybridFxEmitter(fx, "FbMist", HybridFxAssets.Sheet(AfDir + "particle-atlas", 0f), 4, AfMist0, AfMists, HybridFxEmitter.Anim.Pick, orderOffset: -4, max: 40)
                          : new HybridFxEmitter(fx, "FbMist", HybridFxAssets.Sheet(BattlemageHybridArt.FrostPuff, 0.05f), 4, 0, BattlemageHybridArt.PuffFrames, HybridFxEmitter.Anim.Flip, orderOffset: -4, max: 40);
                Sparks = new HybridFxEmitter(fx, "FbSparks", BattlemageHybridArt.IceSheet, BattlemageHybridArt.Grid, BattlemageHybridArt.Sparkle, 1, HybridFxEmitter.Anim.Pick, orderOffset: 4, max: 48);
            }

            /// <summary>`n` glass shards from ground point `at`, every way (big 0.16-0.24 H, small 0.07-0.13 H, 3.5-6 H/s, 250-420 ms, spin).</summary>
            public void Debris(Vector2 at, int n, float k)
            {
                n = fx.Count(n);
                float a0 = Random.value * 360f;
                for (int j = 0; j < n; j++)
                {
                    float a = (a0 + j * 360f / n + Random.Range(-18f, 18f)) * Mathf.Deg2Rad, sp = Random.Range(3.5f, 6f) * H * Mathf.Sqrt(k);
                    Vector2 v = new Vector2(Mathf.Cos(a) * sp, Mathf.Sin(a) * sp * 0.4f + Random.Range(1.8f, 3.4f) * H * Mathf.Sqrt(k));
                    float size = (j < n / 3 ? Random.Range(0.16f, 0.24f) : Random.Range(0.07f, 0.13f)) * H * Mathf.Sqrt(k) * 1.6f;   // painted shard ~60 % of its cell
                    float spin = Random.Range(240f, 600f) * (Random.value < 0.5f ? -1f : 1f);
                    Frags.Emit(HybridFxAssets.Point(at, new Vector2(0f, 0.06f * H)), HybridFxAssets.Vel(v), size, Color.white, Random.Range(0.25f, 0.42f), Random.Range(0f, 360f), spin);
                }
            }

            /// <summary>The finisher's SIDEWAYS break (review r1 P1.5: the crystal smashed from the sky must burst out, not only grow up): `n`
            /// glass shards 0.12-0.30 H flying out 3-5 H/s mostly along the ground, 280-420 ms.</summary>
            public void BurstOut(Vector2 at, int n)
            {
                n = fx.Count(n);
                float a0 = Random.value * 360f;
                for (int j = 0; j < n; j++)
                {
                    float a = (a0 + j * 360f / n + Random.Range(-12f, 12f)) * Mathf.Deg2Rad, sp = Random.Range(3f, 5f) * H;
                    Vector2 v = new Vector2(Mathf.Cos(a) * sp, Mathf.Sin(a) * sp * 0.35f + Random.Range(0.6f, 1.6f) * H);
                    float size = Random.Range(0.12f, 0.3f) * H * 1.6f;
                    Frags.Emit(HybridFxAssets.Point(at, new Vector2(0f, 0.08f * H)), HybridFxAssets.Vel(v), size, Color.white, Random.Range(0.28f, 0.42f), Random.Range(0f, 360f), Random.Range(-500f, 500f));
                }
            }

            /// <summary>`n` cold mist puffs round `at` covering ~`spread` (review r1 P2: 0.45-0.65 H each, alpha 0.3, slow rise / spread, 350-450 ms).</summary>
            public void MistPuffs(Vector2 at, int n, float spread, float k, float lifeMul = 1f)
            {
                n = fx.Count(n);
                for (int j = 0; j < n; j++)
                {
                    float s = Random.Range(0.45f, 0.65f) * H * Mathf.Sqrt(k) * (Af ? 1.5f : 1.9f);
                    float a = (j + Random.value * 0.6f) / n * 2f * Mathf.PI;
                    Vector2 p = at + new Vector2(Mathf.Cos(a), Mathf.Sin(a) * 0.4f) * spread * Random.Range(0.25f, 0.5f);
                    Vector2 v = new Vector2(Mathf.Cos(a) * 0.35f * H, Random.Range(0.15f, 0.3f) * H);
                    Mist.Emit(HybridFxAssets.Point(p, new Vector2(0f, s * 0.25f)), HybridFxAssets.Vel(v), s, new Color(0.85f, 0.96f, 1f, 0.3f), Random.Range(0.35f, 0.45f) * lifeMul, Random.Range(0f, 360f), Random.Range(-20f, 20f));
                }
            }

            /// <summary>`n` small additive sparkles round `at` (0.035-0.075 H star cores, 100-220 ms).</summary>
            public void Sparkles(Vector2 at, int n, float spread, float t0, float span)
            {
                n = fx.Count(n);
                for (int j = 0; j < n; j++)
                {
                    float dt = t0 + span * j / Mathf.Max(1, n - 1);
                    fx.At(dt, f => Sparks.Emit(HybridFxAssets.Point(at + Random.insideUnitCircle * spread, new Vector2(0f, Random.Range(0.04f, 0.4f) * H)), Vector3.zero,
                        Random.Range(0.035f, 0.075f) * H * 2.2f, Color.white, Random.Range(0.1f, 0.22f), Random.Range(0f, 45f)));
                }
            }

            /// <summary>The painted shatter flipbook at ground point `at`, `w` units wide, over `ms`. v5: touch point at (128, 233) of the 256 cell, painted ~83 % of the cell wide.</summary>
            public void Burst(Vector2 at, float w, float ms)
            {
                if (ShatterV5) { float s = w * 256f / 213f; Shatter.Flipbook(at, new Vector2(0f, s * 105f / 256f), s, ms, Color.white); }
                else { float s = w * 256f / 205f; Shatter.Flipbook(at, new Vector2(61f / 256f * s, 109f / 256f * s), s, ms, new Color(0.72f, 0.88f, 1f)); }
            }
        }

        /// <summary>One normal hit at ground offset `off` from the host's centre, damage time `t`; `k` intensity, `local` = own cast (camera kick).</summary>
        public static void Hit(ClericLightFx fx, Kit kit, Vector2 centre, Vector2 off, float t, float k, bool local, float kickPx, float kickMs)
        {
            Vector2 at = centre + off;
            float lift = 0.05f * H;
            // the landing point lights up as the lance comes (T-60), then the additive contact flash (0.65 H, 50 ms)
            fx.Ground(BattlemageHybridArt.IceCell(BattlemageHybridArt.IceRing, 0.6f), t - 60f, t + 10f, 0.22f * H, 0.32f * H, 0.7f, ClericLightFx.Squash, 0f, 5, off).Env(50f, 15f)
              .Upright(BattlemageHybridArt.IceCell(BattlemageHybridArt.Sparkle, 1.4f), ClericLightFx.Band.Over, false, t, t + 50f, 0.65f * H * k, 0.5f * H * k, 0.65f * H * k, 0.5f * H * k, 1f, off + new Vector2(0f, lift), 8)
              .Floor(lift).Env(0f, 25f);
            Ring(fx, kit, off, t, 1.4f * H * k, 150f);
            Decal(fx, kit, off, t, Random.Range(0.95f, 1.2f) * H * Mathf.Sqrt(k), 650f);
            fx.At(t, f => kit.Burst(at, 1.15f * H * k, 300f))
              .At(t + 30f, f => kit.Debris(at, Random.Range(8, 11), k))
              .At(t + 40f, f => kit.MistPuffs(at, Random.Range(2, 4), 1.2f * H, k));
            Spikes(fx, kit, at, t, Random.Range(2, 4), 0.35f, 0.55f, 0.35f * H, 0f);
            kit.Sparkles(at, Random.Range(4, 7), 0.35f * H, t + 50f, 180f);
            if (local) fx.At(t, f => CameraFollow.KickDown(kickPx, kickMs));       // own cast only; no hit-stop (ChatGPT C)
        }

        /// <summary>Landing of a visual-only lance (V3 rain, ChatGPT numbers): flash 0.3 H alpha 0.5 50 ms, painted shatter 0.55 H 180 ms,
        /// 3-4 small shards, 1 mist puff 0.4 H alpha 0.2 220 ms; no spikes / decal / ring / light. Strangers far away: the flash only.</summary>
        public static void Minor(ClericLightFx fx, Kit kit, Vector2 centre, Vector2 off, float t)
        {
            Vector2 at = centre + off;
            float lift = 0.04f * H;
            fx.Upright(BattlemageHybridArt.IceCell(BattlemageHybridArt.Sparkle, 1.2f), ClericLightFx.Band.Over, false, t, t + 50f, 0.3f * H, 0.24f * H, 0.3f * H, 0.24f * H, 0.5f, off + new Vector2(0f, lift), 7)
              .Floor(lift).Env(0f, 20f);
            if (fx.Lod == FxTier.Far) return;
            fx.At(t, f => kit.Burst(at, 0.55f * H, 180f))
              .At(t + 20f, f => kit.Debris(at, Random.Range(3, 5), 0.45f))
              .At(t + 30f, f => kit.MistPuffs(at, 1, 0.4f * H, 0.6f, 0.55f));
        }

        /// <summary>The ice ring on the ground to diameter `d` over `ms` (Absolute Frost painted ring, fallback the combo ice ring).</summary>
        public static void Ring(ClericLightFx fx, Kit kit, Vector2 off, float t, float d, float ms)
        {
            Material m = kit.Af ? HybridFxAssets.Cell(AfDir + "particle-atlas", 4, AfRing, 0.5f) : BattlemageHybridArt.IceCell(BattlemageHybridArt.IceRing, 0.5f);
            fx.Ground(m, t, t + ms, 0.2f * H, d, 0.85f, ClericLightFx.Squash, 0f, 6, off).Env(0f, ms * 0.6f);
        }

        /// <summary>Frost decal of diameter `d` at ground offset `off` held to T + `hold` (Absolute Frost ground atlas frost cell, fallback v3
        /// frost-decal-2), plus the cold light pool under the impact for ~180 ms.</summary>
        public static void Decal(ClericLightFx fx, Kit kit, Vector2 off, float t, float d, float hold)
        {
            if (kit.Af)
            {
                fx.Ground(HybridFxAssets.Cell(AfDir + "ground-atlas", 2, 1, 0.2f), t, t + hold, d * 0.55f, d, 0.75f, ClericLightFx.Squash, 0f, 3, off).Env(0f, hold * 0.4f)
                  .Ground(HybridFxAssets.Cell(AfDir + "particle-atlas", 4, AfGlow, 0.8f), t - 20f, t + 180f, d * 0.7f, d * 1.1f, 0.6f, ClericLightFx.Squash, 0f, 4, off).Env(30f, 120f)
                  .Kind(LayerKind.Glow);
            }
            else
            {
                float q = d * 256f / 220f;
                for (int c = 0; c < 4; c++)
                    fx.Ground(HybridFxAssets.Cell(WizardFrostBarrageHybridFx.DecalTex, 4, c, 0.12f), t + c * 50f, c < 3 ? t + (c + 1) * 50f + 25f : t + hold, q, q, 1f, ClericLightFx.Squash, 0f, 3, off)
                      .Env(0f, c < 3 ? 25f : hold * 0.4f);
            }
        }

        /// <summary>`n` Absolute Frost painted crystals popping up round ground point `at` (ice height hMin..hMax H; the painted cluster fills
        /// ~75 % of its quad), within `spread`, leaning out by `leanBase` + 10-30 deg: start T+30, full T+100..220, breaking T+220..450 (`late` ms more for the finisher).</summary>
        public static void Spikes(ClericLightFx fx, Kit kit, Vector2 at, float t, int n, float hMin, float hMax, float spread, float late)
        {
            if (!kit.Af) return;
            n = fx.Count(n);
            float sq = ClericLightFx.Deep ? 1f : ClericLightFx.Squash, a0 = Random.value * 360f;
            for (int j = 0; j < n; j++)
            {
                float a = (a0 + j * 360f / n + Random.Range(-20f, 20f)) * Mathf.Deg2Rad, d = Random.Range(0.3f, 1f) * spread;
                Vector2 foot = at + new Vector2(Mathf.Cos(a) * d, Mathf.Sin(a) * d * sq);
                float len = Random.Range(hMin, hMax) * H / 0.75f, side = Mathf.Cos(a) >= 0f ? 1f : -1f;
                float lean = side * Random.Range(10f, 30f) * (0.4f + 0.6f * Mathf.Abs(Mathf.Cos(a)));
                float start = t + 30f + j * 15f, peak = start + Random.Range(70f, 150f), dis = peak + Random.Range(100f, 140f) + late;   // review r1 P2: hold 100-140 ms, break ~200
                AbsoluteFrost3DPaintedCrystal.Spawn(fx, foot, Random.Range(0, 4), Random.value < 0.5f, len * Random.Range(0.6f, 0.7f), len, lean, start, peak, dis, dis + 200f, 0.5f);
            }
        }
    }
}
