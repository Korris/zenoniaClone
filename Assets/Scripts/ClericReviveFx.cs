using UnityEngine;

namespace ZenoniaProto
{
    /// <summary>
    /// Divine Ascension standing a fallen ally up (19/12/2026), ChatGPT spec "Resurrection Sequence" R01-R05
    /// (docs/reference/cleric-revive/divine-ascension-revive-vfx-spec-chatgpt.txt), times shifted so 0 = the revive (spec 900 ms):
    ///  R01 0-1300 ms   gold resurrection seal under the feet (ring 0.6 -> 1.1 H, opens in 180 ms), soft ivory pool under it;
    ///  R02 50-950 ms   soft light column falling on the hero (behind, alpha ~0.26) + a faint front veil (~0.07): the hero always reads;
    ///  R03 150-1000 ms two sparkle spirals (180 deg apart, 1.25 turns) rising round the body;
    ///  R04 0-650 ms    soul motes gathering into the chest, then rising and spreading;
    ///  R05 600-1400 ms life returns: soft green pool + rounded crosses rising 0.65 H (holy gold -> heal green).
    /// Sound (sprite-rules 8a): divine-ascension-revive a/b at 0 ms, own hero / own cast loud, party quieter, strangers silent, one per 120 ms.
    ///
    /// Called once per revived hero on every drawing process (offline / host: SkillReviveCleanse.Revive at the cast; online client: NetEventPlayer
    /// on HeroRespawned with Other != 0, ~150 ms + half the latency later). `caster` can be null (left the map).
    /// </summary>
    public static class ClericReviveFx
    {
        const float Ms = 1450f, H = 24f;                         // H: hero height on screen in world units (body 20.5 x hero scale ~1.15)
        const float SoundGapSec = 0.12f;
        static readonly string[] Sounds = { "skills/cleric/divine-ascension-revive-a", "skills/cleric/divine-ascension-revive-b" };
        static float lastSound = -1f;

        public static void Play(HeroController revived, HeroController caster)
        {
            if (revived == null || !NetMode.RendersFx || !ClericLightLook.Drawable) return;
            ClericLightLook.Pal p = ClericLightLook.Ascend, life = ClericLightLook.Heal;
            float dim = ClericLightFx.DimFor(caster != null ? caster : revived, revived);
            var fx = ClericLightFx.Create("Revive", revived.Position, revived, Ms, dim);
            Vector2 chest = new Vector2(0f, 0.5f * H);

            // R01 seal + pool under the feet
            fx.Ground(ClericLightLook.M(ClericLightLook.Band, p, ClericLightLook.Role.Fill), 0f, 1300f, 0.5f * H, 1.2f * H, 1f).Env(180f, 400f).Kind(LayerKind.Glow)
              .Ground(ClericLightLook.M(ClericLightLook.RuneRing, p, ClericLightLook.Role.Arc), 0f, 1300f, 0.6f * H / 0.955f, 1.1f * H / 0.955f, 0.75f, ClericLightFx.Squash, 20f, 6).Arc(2.5f, 0f, 2).Env(180f, 400f);

            // R02 the soul descends: a soft column behind the hero, a faint veil in front
            fx.Upright(ClericLightLook.Column(p), ClericLightFx.Band.Behind, true, 50f, 950f, 0.48f * H, 0.75f * H, 1.9f * H, 2.2f * H, 0.26f, Vector2.zero, -3).Env(200f, 350f)
              .Upright(ClericLightLook.Column(p), ClericLightFx.Band.Front, true, 50f, 950f, 0.42f * H, 0.62f * H, 1.7f * H, 2f * H, 0.07f, Vector2.zero, 1).Env(200f, 350f).Kind(LayerKind.Glow)
              .Upright(ClericLightLook.M(ClericLightLook.Core, p, ClericLightLook.Role.Flash), ClericLightFx.Band.Behind, false, 0f, 260f, 0.15f * H, 0.55f * H, 0.15f * H, 0.55f * H, 0.7f, chest, 2);

            // R03 two sparkle spirals rising round the body, half a turn apart
            int steps = fx.Lod == FxTier.Own ? 14 : fx.Lod == FxTier.Near ? 8 : 0;
            for (int k = 0; k < steps; k++)
            {
                float u = k / (float)Mathf.Max(1, steps - 1), ms = 150f + u * 850f;
                fx.At(ms, f =>
                {
                    for (int s = 0; s < 2; s++)
                    {
                        float a = u * 1.25f * Mathf.PI * 2f + s * Mathf.PI;
                        Vector2 at = f.Anchor + new Vector2(Mathf.Cos(a) * 0.38f * H, 0.1f * H + u * 1.35f * H + Mathf.Sin(a) * 0.1f * H);
                        f.Emit(true, at, new Vector2(0f, 4f), Random.Range(1.4f, 2f), ClericLightLook.A(s == 0 ? p.Light : p.Main, 0.85f), 0.45f);
                    }
                });
            }

            // R04 soul motes gather into the chest, then rise and spread
            fx.At(0f, f =>
            {
                int n = f.Lod == FxTier.Own ? 16 : f.Lod == FxTier.Near ? 8 : 3;
                for (int i = 0; i < n; i++)
                {
                    float a = i * Mathf.PI * 2f / n;
                    Vector2 from = new Vector2(Mathf.Cos(a), Mathf.Sin(a) * 0.7f) * 0.8f * H;
                    f.Emit(false, f.Anchor + chest + from, -from / 0.45f, Random.Range(1.2f, 1.8f), ClericLightLook.A(p.Core, 0.85f), 0.45f);
                }
            })
            .At(550f, f => f.Puff(true, f.Anchor + chest, 10, 0.3f * H, 0.9f * H, 1.3f, 2f, ClericLightLook.A(p.Light, 0.9f), 0.7f));

            // R05 life returns: green pool + rounded crosses rising
            fx.Ground(ClericLightLook.M(ClericLightLook.Band, life, ClericLightLook.Role.Fill), 600f, 1400f, 0.45f * H, 0.85f * H, 0.8f).Env(150f, 350f).Kind(LayerKind.Glow);
            int crosses = fx.Lod == FxTier.Own ? 4 : fx.Lod == FxTier.Near ? 2 : 1;
            Material cross = ClericLightLook.M(ClericLightLook.Sparkle, life, ClericLightLook.Role.Glyph);
            for (int i = 0; i < crosses; i++)
            {
                float side = (i % 2 == 0 ? -1f : 1f) * (0.22f + 0.1f * (i / 2)) * H, t0 = 600f + i * 90f, s = 0.09f * H;
                fx.Upright(cross, ClericLightFx.Band.Front, false, t0, t0 + 700f, s, s * 0.8f, s, s * 0.8f, 0.85f, new Vector2(side, 0.35f * H + (i / 2) * 0.2f * H), 2)
                  .Rise(0.65f * H).Env(100f, 250f);
            }

            PlaySound(dim, caster, revived);
        }

        static void PlaySound(float dim, HeroController caster, HeroController revived)
        {
            if (ClericLightFx.TierOf(dim) == FxTier.Far || Time.unscaledTime - lastSound < SoundGapSec) return;
            lastSound = Time.unscaledTime;
            HeroController me = LocalPlayer.Hero;
            bool mine = me != null && (revived == me || caster == me);
            GameSfx.PlayAny(Sounds, mine ? 0.9f : 0.5f);
        }
    }
}
