using UnityEngine;

namespace ZenoniaProto
{
    /// <summary>
    /// Frost Barrage V3 "Heavy Ice Rain" (user 11/12: "rơi nhiều tia băng xuống với mức độ nhiều và nhanh hơn và khi rơi xuống giựt màn hình tí cho
    /// có lực"; numbers: ChatGPT, docs/reference/vfx-hybrid-recipe/frost-barrage-v5-glacial-storm-chatgpt.md "V3"): VISUAL-ONLY lances round the
    /// 6 real hits (damage stays in SkillTable: these never touch gameplay). Per normal hit 3 escorts landing at T-60 / T+50 / T+100, 2 fillers in
    /// each gap at T+200 / T+300, 4 escorts round the finisher at T-90 / -40 / +40 / +90 (29 in all), 0.75-0.9 H long, falling 150-180 ms, landing
    /// 0.15-0.95 of the gameplay radius from the centre; each landing = WizardFrostBarrageImpactFx.Minor. Camera: a tiny 0.9 px / 45 ms kick on
    /// the first gap filler only (never within +-100 ms of a real hit, >= 200 ms apart), own cast only. LOD (ChatGPT): own 29, near 10, far 0.
    /// </summary>
    public static class WizardFrostBarrageRainFx
    {
        static float H { get { return BattlemageLook.H; } }
        static readonly float[] Escort = { -60f, 50f, 100f }, Gap = { 200f, 300f }, FinEscort = { -90f, -40f, 40f, 90f };

        public static void Play(ClericLightFx fx, WizardFrostBarrageImpactFx.Kit kit, Vector2 centre, Vector2 eye, float cloudW, float r,
            float first, float step, int hits, int seed, bool local)
        {
            if (fx.Lod == FxTier.Far) return;
            bool near = fx.Lod != FxTier.Own;
            int n = 0;
            for (int i = 0; i < hits; i++)
            {
                float t = first + i * step;
                bool fin = i == hits - 1 && hits > 1;
                float[] escort = fin ? FinEscort : Escort;
                for (int j = 0; j < escort.Length; j++)
                    if (!near || j == 0) One(fx, kit, centre, eye, cloudW, r, t + escort[j], seed, n++, false, local);
                if (fin) continue;
                for (int j = 0; j < Gap.Length; j++)
                    if (!near || j == 0) One(fx, kit, centre, eye, cloudW, r, t + Gap[j], seed, n++, j == 0, local);
            }
        }

        /// <summary>One visual lance landing at host ms `land`; `kick` = the rate-limited tiny camera kick (gap filler, own cast).</summary>
        static void One(ClericLightFx fx, WizardFrostBarrageImpactFx.Kit kit, Vector2 centre, Vector2 eye, float cloudW, float r, float land, int seed, int k, bool kick, bool local)
        {
            float a = (WizardFrostBarrageHybridFx.Hash(seed + 41, k) * 360f + k * 137.5f) * Mathf.Deg2Rad;
            float d = Mathf.Lerp(0.15f, 0.95f, Mathf.Sqrt(WizardFrostBarrageHybridFx.Hash(seed + 43, k))) * r;
            Vector2 off = new Vector2(Mathf.Cos(a) * d, Mathf.Sin(a) * d * (ClericLightFx.Deep ? 1f : ClericLightFx.Squash)), at = centre + off;
            float fall = Mathf.Lerp(150f, 180f, WizardFrostBarrageHybridFx.Hash(seed + 47, k)), len = Mathf.Lerp(0.75f, 0.9f, WizardFrostBarrageHybridFx.Hash(seed + 53, k)) * H;   // review V3 P1.2: 0.75-0.9 H (snow)
            Vector2 sky = WizardFrostBarrageHybridFx.FromCloud(eye, off, 14f + 16f * WizardFrostBarrageHybridFx.Hash(seed + 59, k), cloudW);
            float launch = Mathf.Max(0f, land - fall);
            fx.At(launch, f => WizardFrostShardFall.Launch(f, at, sky, land - launch, len, 0.9f, 0.18f * H, 0.07f, k % 3, 0.1f));
            WizardFrostBarrageImpactFx.Minor(fx, kit, centre, off, land);
            if (kick && local) fx.At(land, f => CameraFollow.KickDown(0.9f, 45f));
        }
    }
}
