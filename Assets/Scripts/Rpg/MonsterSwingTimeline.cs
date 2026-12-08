namespace ZenoniaProto.Rpg
{
    /// <summary>
    /// Frame pacing of a weapon monster's basic attack (05/12/2026, user on the Hall of Judgement Oathbreaker Knight: "khi chém ko thấy đường kiếm, và chém
    /// nhìn chậm quá nhìn ko lực gì cả"). Engine-free so the server's snapshot frame (Monster.AttackIndex) and the tests use the same numbers.
    /// The old pacing split the windup in two equal halves (f0, f1) and the follow-through in two 120 ms halves (f2, f3): the Knight hung its sword at the top
    /// of the swing for 300 ms and then snapped down, so the blow read slow and weightless. Here the strike instant (the windup timer reaching 0 = the damage,
    /// unchanged) is the anchor: the wind-up pose holds, the top-of-swing pose shows only for the last TopMs, the impact pose appears ON the damage frame and
    /// holds (the weight), then the recovery poses. The Mesh Trail sweeps over the last SweepMs before the strike (MonsterSwingFx).
    /// </summary>
    public sealed class MonsterSwingTimeline
    {
        /// <summary>Pose held from the start of the windup (the readable wind-up / telegraph).</summary>
        public int WindupFrame;
        /// <summary>Top-of-swing pose shown the last TopMs before the strike; -1 = none (the sheet goes straight from the wind-up to the impact pose).</summary>
        public int TopFrame = -1;
        public float TopMs;
        /// <summary>Poses after the strike, in order (the first is the impact pose, shown on the damage frame) and how long each holds.</summary>
        public int[] AfterFrames;
        public float[] AfterMs;
        /// <summary>The trail runs over the last SweepMs before the strike, so it ends on the damage frame.</summary>
        public float SweepMs;
        /// <summary>Body lean back during the wind-up and lunge forward at the impact (world units, left / right facings), and the shudder at the impact.</summary>
        public float CoilUnits, LungeUnits, ShudderMs;

        public int ImpactFrame { get { return AfterFrames != null && AfterFrames.Length > 0 ? AfterFrames[0] : -1; } }

        /// <summary>Total time of the after-strike poses.</summary>
        public float AfterTotalMs
        {
            get { float s = 0f; if (AfterMs != null) foreach (float m in AfterMs) s += m; return s; }
        }

        /// <summary>Pose while winding up, `leftMs` before the strike.</summary>
        public int WindupIndex(float leftMs) { return TopFrame >= 0 && leftMs <= TopMs ? TopFrame : WindupFrame; }

        /// <summary>Pose `sinceMs` after the strike, -1 once the recovery is over (the standing frame).</summary>
        public int AfterIndex(float sinceMs)
        {
            if (sinceMs < 0f || AfterFrames == null || AfterMs == null) return -1;
            float t = 0f;
            for (int i = 0; i < AfterFrames.Length && i < AfterMs.Length; i++)
            {
                t += AfterMs[i];
                if (sinceMs < t) return AfterFrames[i];
            }
            return -1;
        }

        /// <summary>Signed body shift along the facing (world units): leans back over the wind-up (eased), whips forward over the sweep, holds the lunge through
        /// the impact pose and eases home over the recovery. `windupMs` = the whole windup; pass sinceMs &lt; 0 while winding up.</summary>
        public float Shift(float windupMs, float leftMs, float sinceMs)
        {
            if (sinceMs < 0f)
            {
                if (leftMs > SweepMs)
                {
                    float span = System.Math.Max(1f, windupMs - SweepMs), k = Clamp01((windupMs - leftMs) / (span * 0.6f));
                    return -CoilUnits * k * k * (3f - 2f * k);
                }
                float w = 1f - Clamp01(leftMs / System.Math.Max(1f, SweepMs));
                return -CoilUnits + (CoilUnits + LungeUnits) * w;
            }
            float impact = AfterMs != null && AfterMs.Length > 0 ? AfterMs[0] : 0f, rest = AfterTotalMs - impact;
            if (sinceMs < impact) return LungeUnits;
            if (rest <= 0f || sinceMs >= impact + rest) return 0f;
            float r = (sinceMs - impact) / rest;
            return LungeUnits * (1f - r) * (1f - r);
        }

        static float Clamp01(float v) { return v < 0f ? 0f : v > 1f ? 1f : v; }
    }
}
