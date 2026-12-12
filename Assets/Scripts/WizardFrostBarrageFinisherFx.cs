using UnityEngine;

namespace ZenoniaProto
{
    /// <summary>
    /// Hit 6 of Frost Barrage v5, the finisher (ChatGPT docs/reference/vfx-hybrid-recipe/frost-barrage-v5-glacial-storm-chatgpt.md, section C):
    /// same damage, a bigger picture. The finisher lance (1.8 H, launched by WizardFrostBarrageHybridFx) smashes the centre: flash 1.1 H for
    /// 55 ms, the painted shatter 2.0 H, ice rings to 2.6 H and to the gameplay radius, 18-24 glass shards, a crown of 5-7 Absolute Frost painted
    /// crystals (0.65-0.9 H of ice) bursting up round the centre and breaking later, cold mist 2.4 H held ~850 ms, the big frost decal 2.0-2.4 H,
    /// sparkles, the own camera kick 4.5 px / 140 ms (no hit-stop). Without the Absolute Frost atlases a crown of combo ice crystals stands in.
    /// </summary>
    public static class WizardFrostBarrageFinisherFx
    {
        static float H { get { return BattlemageLook.H; } }

        public static void Play(ClericLightFx fx, WizardFrostBarrageImpactFx.Kit kit, Vector2 centre, float t, float r, bool local)
        {
            float lift = 0.08f * H;
            fx.Upright(BattlemageHybridArt.IceCell(BattlemageHybridArt.Sparkle, 1.5f), ClericLightFx.Band.Over, false, t, t + 55f, 1.1f * H, 0.9f * H, 1.1f * H, 0.9f * H, 0.9f, new Vector2(0f, lift), 9)
              .Floor(lift).Env(0f, 25f);
            WizardFrostBarrageImpactFx.Ring(fx, kit, Vector2.zero, t, 2.7f * H, 180f);                       // review r1 P1.5: 2.6-2.8 H in 180 ms
            WizardFrostBarrageImpactFx.Ring(fx, kit, Vector2.zero, t + 55f, Mathf.Max(2.8f * H, 2f * r * 1.04f), 220f);
            WizardFrostBarrageImpactFx.Decal(fx, kit, Vector2.zero, t, Random.Range(2.0f, 2.4f) * H, 850f);
            fx.At(t, f => kit.Burst(centre, 2.0f * H, 380f))
              .At(t + 20f, f => kit.BurstOut(centre, Random.Range(18, 25)))                                 // review r1 P1.5: sideways break
              .At(t + 40f, f => kit.Debris(centre, 6, 1.3f))
              .At(t + 50f, f => kit.MistPuffs(centre, 7, 2.4f * H, 1.4f, 1.4f));
            if (kit.Af) WizardFrostBarrageImpactFx.Spikes(fx, kit, centre, t, Random.Range(5, 8), 0.65f, 0.9f, 0.55f * H, 200f);
            else Crown(fx, t);
            kit.Sparkles(centre, Random.Range(10, 15), r * 0.7f, t + 50f, 420f);
            if (local) fx.At(t, f => CameraFollow.KickDown(6f, 150f));            // V3 (user "giựt màn hình tí cho có lực"): 6 px / 150 ms, no hit-stop
        }

        /// <summary>Stand-in crown without the Absolute Frost atlases: 8 combo ice crystals popping up round the centre, leaning out 15-50 deg.</summary>
        static void Crown(ClericLightFx fx, float t)
        {
            for (int j = 0; j < 8; j++)
            {
                float side = j % 2 == 0 ? -1f : 1f, n = j / 2 + 1, lean = side * (15f + 9f * n), h = (0.95f - 0.12f * n) * H;
                Vector2 at = new Vector2(side * (0.18f + 0.16f * n) * H, -0.02f * H * n);
                fx.Upright(BattlemageHybridArt.IceCell(BattlemageHybridArt.IceShard0 + j % 3, 0.6f), ClericLightFx.Band.Over, true, t + 30f + 12f * j, t + 480f, 0.1f * H, 0.24f * H, 0.1f * H, h, 1f, at, 1)
                  .Pop(80f).Turn(-lean).DissolveOut(170f);
            }
        }
    }
}
