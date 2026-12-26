using UnityEngine;

namespace ZenoniaProto
{
    /// <summary>
    /// Which mount frame to draw (24/12/2026). Running: the walk loop (MountSet.WalkStart, WalkFrames). Standing: the mount's idle frame; a mount with an
    /// idle-action sheet (Aurora Unicorn "nods off, wags its tail", 150 / 250 / 350 / 150 ms) plays it ONCE every 6-12 s of standing still, then stands again.
    /// Moving cancels the action and the timer restarts. Mounts without an idle-action sheet always show their idle frame.
    /// </summary>
    public partial class HeroController
    {
        const float CuteMinGap = 6f, CuteMaxGap = 12f;
        float cuteStartedAt = -1f, nextCuteAt;

        int MountFrame(MountSet set, int row, bool run, int walkFrames)
        {
            if (run)
            {
                cuteStartedAt = -1f; nextCuteAt = 0f;
                return set.WalkStart + Mathf.FloorToInt((moving ? animTimer : Time.time * 1000f) / (MountRunCycleMs / walkFrames)) % walkFrames;
            }
            if (set.CuteFrames == 0) return set.IdleFrame(row);
            float now = Time.time;
            if (cuteStartedAt < 0f)
            {
                if (nextCuteAt <= 0f) nextCuteAt = now + Random.Range(CuteMinGap, CuteMaxGap);
                else if (now >= nextCuteAt) cuteStartedAt = now;
            }
            if (cuteStartedAt >= 0f)
            {
                float elapsedMs = (now - cuteStartedAt) * 1000f, end = 0f;
                for (int i = 0; i < set.CuteFrames; i++)
                {
                    end += set.CuteMs(i);
                    if (elapsedMs < end) return set.CuteFrame(i);
                }
                cuteStartedAt = -1f;
                nextCuteAt = now + Random.Range(CuteMinGap, CuteMaxGap);
            }
            return set.IdleFrame(row);
        }
    }
}
