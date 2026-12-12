using System.Collections.Generic;
using UnityEngine;

namespace ZenoniaProto
{
    /// <summary>
    /// The emitter of Frost Barrage (WizardFrostBarrageHybridFx), v5 "Glacial Storm Cloud" (ChatGPT docs/reference/vfx-hybrid-recipe/
    /// frost-barrage-v5-glacial-storm-chatgpt.md, section A + review r1): a VOLUMETRIC painted storm cloud (frost-cloud-v5, 4 x 4: F0-3 gather,
    /// F4-11 rolling loop, F12-15 break up; fallback v3 frost-cloud) right ABOVE the area (x 0, 2.3 H up), 3.0 H wide, body alpha 0.85 (solid
    /// enough to keep its volume: not the Absolute Frost glass alpha), gathering in ~330 ms, breathing +-3 % / bobbing +-0.04 H (~850 ms), and
    /// REACTING to every lance: over the 160 ms before a release a soft cyan core pulses INSIDE its belly (0.7 H, squashed 0.45, additive
    /// 0.15 -> 0.35 -> 0.15) and it squeezes to 94 %, then kicks out to 110 % as the lance leaves; the finisher charges for 350 ms with 5 small
    /// shards sucked into the core. After the finisher it stays while the great lance falls: alpha 0.85 -> 0.6 at the hit -> 0.25 -> gone ~+650 ms.
    /// </summary>
    public static class WizardFrostBarrageCloudFx
    {
        static float H { get { return BattlemageLook.H; } }
        const float Alpha = 0.85f, LoopMs = 85f, WidthH = 3f;
        static readonly float[] BreakAlpha = { 0.7f, 0.4f, 0.18f, 0.08f };   // review r2 P1.3: from the finisher hit 0.7 -> 0.4 (+100) -> 0.18 (+200) -> 0 (+400)          // the painted break-up frames are already faded    // review r1 P1.2: 0.85 -> 0.6 (finisher hit) -> 0.25 -> gone

        /// <summary>Cloud at picture offset `eye` from `t0` until `tEnd` + break-up; `releases` = host ms each lance leaves (last = finisher).</summary>
        public static void Play(ClericLightFx fx, Vector2 eye, float t0, float tEnd, float[] releases, float width = 0f, float scaleY = 1f)
        {
            bool v5 = WizardFrostBarrageHybridFx.Has(WizardFrostBarrageHybridFx.CloudV5);
            string tex = v5 ? WizardFrostBarrageHybridFx.CloudV5 : WizardFrostBarrageHybridFx.CloudTex;
            int inN = v5 ? 4 : 3, loop0 = inN, loopN = v5 ? 8 : 9;
            if (width <= 0f) width = WidthH * H;                                   // V3: the caller sizes it to the gameplay radius (CloudWidth)
            float q = width / (v5 ? 0.93f : 225f / 256f);                          // painted cloud width share of its cell
            float fin = releases[releases.Length - 1];
            // user 11/12 "cái đám mây cho màu sắc giống như trước lần fix này đi": the colour never changed in code, the screen day/night grade
            // (DayNightCycle: brightness 0.68, saturation 0.74 at night) greyed it in the later captures. Counter it on the cloud only:
            // at full night alpha 0.85 -> 0.92 and the additive bright part 0.25 -> 0.38 (0.6 blew the white out), so it keeps its daytime white-blue look.
            float night = NightAmount();
            float cloudGlow = Mathf.Lerp(0.25f, 0.38f, night), alphaK = Mathf.Lerp(1f, 0.92f / Alpha, night);
            var frames = new List<int>();
            var starts = new List<float>();
            float t = t0;
            for (int f = 0; f < inN; f++) { frames.Add(f); starts.Add(t); t += 330f / inN; }
            for (int k = 0; t < tEnd; k++) { frames.Add(loop0 + k % loopN); starts.Add(t); t += LoopMs; }
            for (int f = 12; f < 16; f++) { frames.Add(f); starts.Add(t); t += 100f; }
            for (int i = 0; i < frames.Count; i++)
            {
                int f = frames[i];
                float a = starts[i], dur = i + 1 < starts.Count ? starts[i + 1] - a : 125f, s = Scale(a, releases, fin) * (1f + 0.03f * Mathf.Sin(a * 0.0074f));
                float alpha = f >= 12 ? BreakAlpha[f - 12] : f < inN ? Alpha * (0.6f + 0.13f * f) : Alpha;
                Vector2 bob = new Vector2(0f, 0.05f * H * Mathf.Sin(a * 0.0074f + 1.1f));
                fx.Upright(HybridFxAssets.Cell(tex, 4, f, cloudGlow), ClericLightFx.Band.Over, false, a, a + dur + 10f, q * s, q * s, q * s * scaleY, q * s * scaleY, Mathf.Min(1f, alpha * alphaK), eye + bob, -8)   // scaleY: review V3 P1.1 (low camera room)
                  .Env(0f, i == frames.Count - 1 ? 90f : 10f);
            }
            // review r1 P1.4: the charge is a soft core INSIDE the belly (0.65-0.8 H, squashed 0.45, raised 0.15 H into the cloud), pulsing 0.15 -> 0.35
            // -> 0.15 over the 160 ms before each release; a glint as the lance leaves; the finisher: 350 ms charge + 5 shards sucked in over 200 ms
            Vector2 core = eye + new Vector2(0f, -0.07f * H);
            Material glow = BattlemageHybridArt.IceCell(BattlemageHybridArt.IceGlow, 0.9f), glint = BattlemageHybridArt.IceCell(BattlemageHybridArt.Sparkle, 1f);
            for (int i = 0; i < releases.Length; i++)
            {
                bool last = i == releases.Length - 1;
                float r = releases[i], w = (last ? 0.8f : 0.7f) * H * Mathf.Max(1f, width / (WidthH * H));
                if (last)
                {
                    fx.Upright(glow, ClericLightFx.Band.Over, false, r - 350f, r - 160f, w * 0.7f, w * 0.85f, w * 0.32f, w * 0.38f, 0.18f, core, -7).Env(150f, 0f).Kind(LayerKind.Glow);
                    for (int j = 0; j < 5; j++)
                    {
                        float a = (j * 72f + 20f) * Mathf.Deg2Rad;
                        Vector2 from = new Vector2(Mathf.Cos(a) * 0.75f * H, Mathf.Sin(a) * 0.3f * H);
                        fx.Upright(BattlemageHybridArt.IceCell(BattlemageHybridArt.IceShard0 + j % 3, 0.6f), ClericLightFx.Band.Over, false, r - 200f, r, 0.12f * H, 0.07f * H, 0.12f * H, 0.07f * H, 0.9f, core + from, -6)
                          .Move(-from).Env(40f, 30f);
                    }
                }
                fx.Upright(glow, ClericLightFx.Band.Over, false, r - 160f, r, w * 0.85f, w, w * 0.38f, w * 0.45f, 0.35f, core, -7).Env(80f, 80f).Kind(LayerKind.Glow);
                fx.Upright(glint, ClericLightFx.Band.Over, false, r - 30f, r + 40f, 0.15f * H, (last ? 0.5f : 0.32f) * H, 0.15f * H, (last ? 0.5f : 0.32f) * H, 0.8f, core + new Vector2(0f, -0.15f * H), -6)
                  .Env(10f, 25f);
            }
        }

        /// <summary>0 by day .. 1 at full night: how much the screen day/night grade darkens this map now (DayNightCycle's own formula).</summary>
        static float NightAmount()
        {
            if (DayNightTime.Off) return 0f;
            IGameMap map = MapRegistry.Current;
            DayNightGrade g = DayNightPalette.At(DayNightTime.Hour).Scaled(DayNightMapRules.Strength(map != null ? map.Id : ""));
            return Mathf.Clamp01((1f - g.Brightness) / 0.32f);
        }

        /// <summary>Cloud size at host ms `t`: 94 % squeeze over the 90 ms before each release, 110 % kick as it leaves, back to 100 % by +130;
        /// the finisher: contracting to 90 % over the 350 ms charge, then bursting out 108 % (review r1 P1.2).</summary>
        static float Scale(float t, float[] releases, float fin)
        {
            if (t > fin - 350f && t < fin) return Mathf.Lerp(1f, 0.9f, (t - (fin - 350f)) / 350f);
            if (t >= fin && t < fin + 160f) return Mathf.Lerp(1.08f, 1f, (t - fin) / 160f);
            foreach (float r in releases)
            {
                float d = t - r;
                if (d > -90f && d < 0f) return Mathf.Lerp(1f, 0.94f, (d + 90f) / 90f);
                if (d >= 0f && d < 50f) return 1.1f;
                if (d >= 50f && d < 130f) return Mathf.Lerp(1.1f, 1f, (d - 50f) / 80f);
            }
            return 1f;
        }
    }
}
