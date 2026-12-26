using UnityEngine;

namespace ZenoniaProto
{
    /// <summary>
    /// Particle cues of the hybrid Moon Prison (clock t = ms from the lock, see BattlemageMoonPrisonSpriteCage):
    ///  380 ms  rise burst: 10 gold stars on the rim / crown line as the cage closes;
    ///  450 .. hold - 200 ms  one or two gold stars every ~200 ms drift up inside the cage;
    ///  hold    release: 16 moon fragments fly out from the cage surface (visible height 0.35-0.6 H, 0.45-0.7 s) + 14 gold stars burst.
    /// Sizes by the visible part: big star ~12 % of the hero (38 units * 0.12), small 5-8 %.
    /// </summary>
    public sealed partial class BattlemageMoonPrisonSpriteCage
    {
        const float HeroUnits = 38f;
        bool riseDone, releaseDone;
        float nextDrift = 450f;

        /// <summary>World point of ground ring angle `a` at `rad` units out, `height` up the picture.</summary>
        Vector3 At(float a, float rad, float height)
        {
            return HybridFxAssets.Point(center + ClericLightFx.GroundRing(a, rad), new Vector2(0f, height));
        }

        void Sparks(float t)
        {
            if (particles == null) return;
            float lod = far ? 0.4f : 1f;
            if (!riseDone && t >= 380f)
            {
                riseDone = true;
                int n = Mathf.RoundToInt(10 * lod);
                for (int i = 0; i < n; i++)
                {
                    float a = Random.Range(0f, Mathf.PI * 2f);
                    float s = (i % 3 == 0 ? 0.12f : Random.Range(0.05f, 0.08f)) * HeroUnits;
                    particles.Star(At(a, r * Random.Range(0.85f, 1.05f), hp * Random.Range(0.3f, 0.95f)), HybridFxAssets.Vel(new Vector2(Mathf.Cos(a) * 5f, Random.Range(3f, 8f))), s, Random.Range(0.45f, 0.65f));
                }
            }
            if (t >= nextDrift && t < hold - 200f)
            {
                nextDrift += 200f / lod;
                for (int i = 0; i < 2; i++)
                {
                    float a = Random.Range(0f, Mathf.PI * 2f);
                    particles.Star(At(a, r * Random.Range(0f, 0.8f), Random.Range(0.05f, 0.5f) * hp), HybridFxAssets.Vel(new Vector2(Random.Range(-2f, 2f), Random.Range(6f, 11f))),
                        Random.Range(0.04f, 0.075f) * HeroUnits, Random.Range(0.7f, 1.0f));
                }
            }
            if (!releaseDone && t >= hold)
            {
                releaseDone = true;
                int nf = Mathf.RoundToInt(16 * lod), ns = Mathf.RoundToInt(14 * lod);
                float H = BattlemageLook.H;
                for (int i = 0; i < nf; i++)
                {
                    float a = i * Mathf.PI * 2f / Mathf.Max(1, nf) + Random.Range(-0.2f, 0.2f), v = Random.Range(18f, 30f);
                    particles.Fragment(At(a, r * Random.Range(0.55f, 1f), hp * Random.Range(0.15f, 0.85f)),
                        HybridFxAssets.Vel(new Vector2(Mathf.Cos(a) * v, Mathf.Sin(a) * v * 0.6f + Random.Range(4f, 12f))), Random.Range(0.35f, 0.6f) * H, Random.Range(0.45f, 0.7f));
                }
                for (int i = 0; i < ns; i++)
                {
                    float a = Random.Range(0f, Mathf.PI * 2f), v = Random.Range(10f, 24f);
                    particles.Star(At(a, r * Random.Range(0.3f, 1f), hp * Random.Range(0.2f, 0.9f)),
                        HybridFxAssets.Vel(new Vector2(Mathf.Cos(a) * v, Mathf.Sin(a) * v * 0.6f + Random.Range(2f, 9f))),
                        (i % 3 == 0 ? Random.Range(0.10f, 0.14f) : Random.Range(0.05f, 0.08f)) * HeroUnits, Random.Range(0.35f, 0.6f));
                }
            }
        }
    }
}
