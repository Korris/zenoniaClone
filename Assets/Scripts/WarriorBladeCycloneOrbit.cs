using UnityEngine;

namespace ZenoniaProto
{
    /// <summary>
    /// Flight curve of the orbiting greatsword of BLADE CYCLONE V2 "Astral Blade Vortex" (user 11/12/2026: "cây kiếm bay xung quanh và rộng dần ra,
    /// nhớ làm cả dư ảnh"; design ChatGPT Tan Pham, docs/reference/vfx-hybrid-recipe/blade-cyclone-redesign-chatgpt.md section 3.2):
    /// the blade's centre radius (share of the real hit radius R) and spin speed (turns / s) at keys of the skill's own phases, linear in between,
    /// so it accelerates out to 0.85 R by the peak, holds, slows for the finisher, spirals back into the hands. ~4.5-5 turns per cast.
    /// Keys are ChatGPT's ms at the 2250 ms finisher; the real phase times come from BladeCycloneUltimate (launch = cast lock, finish = last hit,
    /// home = last hit + 300 ms) so the curve follows them if they ever change. Angle is the exact integral of the speed (clockwise from above).
    /// Engine-light: pure maths, no objects.
    /// </summary>
    public sealed class WarriorBladeCycloneOrbit
    {
        // ChatGPT 3.2 (ms, share of R, turns / s); the last key = back in the hands
        static readonly float[] KeyMs = { 450f, 650f, 900f, 1250f, 1700f, 2100f, 2250f, 2450f, 2550f };
        static readonly float[] KeyR = { 0.30f, 0.45f, 0.68f, 0.85f, 0.85f, 0.85f, 0.85f, 0.25f, 0f };
        static readonly float[] KeyTps = { 1.2f, 1.9f, 2.6f, 2.9f, 2.7f, 2.2f, 1.7f, 0.65f, 0.4f };
        /// <summary>User 11/12 after playing V2: "cây kiếm quay nhanh quá" -> 45 % of ChatGPT's speeds (peak 1.3 turns / s, ~2.1 turns per cast).</summary>
        public const float SpeedScale = 0.45f;

        readonly float[] at = new float[KeyMs.Length];
        readonly float[] turnsAt = new float[KeyMs.Length]; // turns flown at each key (integral of the speed)
        public readonly float LaunchMs, HomeMs, Radius;
        /// <summary>Ring angle of the flight's start; WarriorBladeCycloneVortex moves it at the throw so the flight starts where the held blade was.</summary>
        public float StartDeg;

        /// <summary>`launchMs` = the sword leaves the hands (cast lock end), `finishMs` = the finisher hit, `radius` = the real hit radius (units),
        /// `startDeg` = where on the ring the flight begins (the facing).</summary>
        public WarriorBladeCycloneOrbit(float launchMs, float finishMs, float radius, float startDeg)
        {
            Radius = radius; StartDeg = startDeg;
            // keys up to the finisher stretch between launch and finish; the return keeps its own 200 / 300 ms after the finisher
            float k = (finishMs - launchMs) / (2250f - 450f);
            for (int i = 0; i < KeyMs.Length; i++) at[i] = KeyMs[i] <= 2250f ? launchMs + (KeyMs[i] - 450f) * k : finishMs + (KeyMs[i] - 2250f);
            for (int i = 1; i < KeyMs.Length; i++) turnsAt[i] = turnsAt[i - 1] + 0.5f * (Tps(i - 1) + Tps(i)) * (at[i] - at[i - 1]) / 1000f;
            LaunchMs = at[0]; HomeMs = at[at.Length - 1];
        }

        public float FinishMs { get { return at[6]; } }

        static float Tps(int i) { return KeyTps[i] * SpeedScale; }

        int Seg(float ms) { int i = 0; while (i < at.Length - 2 && ms >= at[i + 1]) i++; return i; }

        /// <summary>Centre radius of the blade (units) at `ms`.</summary>
        public float RadiusAt(float ms)
        {
            if (ms <= at[0]) return KeyR[0] * Radius * Mathf.Clamp01(ms / Mathf.Max(1f, at[0]));
            if (ms >= HomeMs) return 0f;
            int i = Seg(ms);
            float u = (ms - at[i]) / Mathf.Max(1f, at[i + 1] - at[i]);
            if (i >= 6) u = u * u * (3f - 2f * u);                    // spiral home eases in and out
            return Mathf.Lerp(KeyR[i], KeyR[i + 1], u) * Radius;
        }

        /// <summary>Spin speed (turns / s) at `ms`.</summary>
        public float SpeedAt(float ms)
        {
            if (ms <= at[0]) return Tps(0);
            if (ms >= HomeMs) return Tps(KeyTps.Length - 1);
            int i = Seg(ms);
            return Mathf.Lerp(Tps(i), Tps(i + 1), (ms - at[i]) / Mathf.Max(1f, at[i + 1] - at[i]));
        }

        /// <summary>Ring angle (deg, decreasing = clockwise seen from above) of the blade at `ms`.</summary>
        public float AngleAt(float ms)
        {
            float turns;
            if (ms <= at[0]) turns = (ms - at[0]) / 1000f * Tps(0);
            else if (ms >= HomeMs) turns = turnsAt[turnsAt.Length - 1] + (ms - HomeMs) / 1000f * Tps(KeyTps.Length - 1);
            else
            {
                int i = Seg(ms);
                float dt = (ms - at[i]) / 1000f, span = Mathf.Max(0.001f, (at[i + 1] - at[i]) / 1000f);
                float v0 = Tps(i), v1 = Tps(i + 1);
                turns = turnsAt[i] + v0 * dt + 0.5f * (v1 - v0) / span * dt * dt;
            }
            return StartDeg - turns * 360f;
        }

        /// <summary>Total turns from launch to home (ChatGPT: ~4.5-5).</summary>
        public float TotalTurns { get { return turnsAt[turnsAt.Length - 1]; } }
    }
}
