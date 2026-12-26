using UnityEngine;

namespace ZenoniaProto
{
    /// <summary>
    /// Small motion helpers shared by the camp puppets (ChatGPT plan sections 11-12): easing curves, the four-phase breath, a damped ear twitch
    /// and the two-bone arm IK (shoulder -> elbow -> wrist) with the elbow kept on the side it is painted on.
    /// </summary>
    public static class CampMotionMath
    {
        public enum Ease { Linear, Sine, Cubic, OutCubic, Smooth }

        public static float Apply(Ease e, float t)
        {
            t = Mathf.Clamp01(t);
            switch (e)
            {
                case Ease.Sine: return 0.5f - 0.5f * Mathf.Cos(t * Mathf.PI);
                case Ease.Cubic: return t < 0.5f ? 4f * t * t * t : 1f - Mathf.Pow(-2f * t + 2f, 3f) * 0.5f;
                case Ease.OutCubic: return 1f - Mathf.Pow(1f - t, 3f);
                case Ease.Smooth: return t * t * (3f - 2f * t);
                default: return t;
            }
        }

        /// <summary>One breath 0 -> 1 -> 0 over a cycle: inhale 35 %, hold 8 %, exhale 45 %, rest 12 % (plan 11.3), eased so it never corners.</summary>
        public static float Breath(float cycle)
        {
            float c = cycle - Mathf.Floor(cycle);
            if (c < 0.35f) return Apply(Ease.Sine, c / 0.35f);
            if (c < 0.43f) return 1f;
            if (c < 0.88f) return 1f - Apply(Ease.Sine, (c - 0.43f) / 0.45f);
            return 0f;
        }

        /// <summary>Ear twitch envelope over `age` seconds: fast out (0.09 s) and a slow damped return (plan: "EaseOut nhanh + hồi chậm").</summary>
        public static float Twitch(float age)
        {
            if (age < 0f) return 0f;
            if (age < 0.09f) return Apply(Ease.OutCubic, age / 0.09f);
            float k = age - 0.09f;
            return Mathf.Exp(-k * 7f) * Mathf.Cos(k * 18f);
        }

        /// <summary>
        /// Two-bone IK in one plane. shoulder, elbow, wrist = rest joint positions; target = where the wrist should go. Returns the extra rotation
        /// (degrees) of the upper arm and of the forearm relative to their rest angles. The reach is clamped (no rubber arms, plan section 15).
        /// </summary>
        public static void ArmIK(Vector2 shoulder, Vector2 elbow, Vector2 wrist, Vector2 target, out float upper, out float fore)
        {
            Vector2 a0 = elbow - shoulder, b0 = wrist - elbow;
            float l1 = a0.magnitude, l2 = b0.magnitude;
            Vector2 d = target - shoulder;
            float dist = Mathf.Clamp(d.magnitude, Mathf.Abs(l1 - l2) + 0.5f, l1 + l2 - 0.5f);
            Vector2 restReach = wrist - shoulder;
            float side = Mathf.Sign(Mathf.DeltaAngle(Mathf.Atan2(restReach.y, restReach.x) * Mathf.Rad2Deg, Mathf.Atan2(a0.y, a0.x) * Mathf.Rad2Deg)); // painted elbow side
            if (side == 0f) side = 1f;
            float cosA = Mathf.Clamp((l1 * l1 + dist * dist - l2 * l2) / (2f * l1 * dist), -1f, 1f);
            float baseAng = Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg;
            float upperAng = baseAng + side * Mathf.Acos(cosA) * Mathf.Rad2Deg; // elbow on the painted side
            Vector2 e = shoulder + Rot(Vector2.right * l1, upperAng);
            Vector2 w = shoulder + d.normalized * dist;
            float foreAng = Mathf.Atan2(w.y - e.y, w.x - e.x) * Mathf.Rad2Deg;
            float upperRest = Mathf.Atan2(a0.y, a0.x) * Mathf.Rad2Deg, foreRest = Mathf.Atan2(b0.y, b0.x) * Mathf.Rad2Deg;
            upper = Mathf.DeltaAngle(upperRest, upperAng);
            fore = Mathf.DeltaAngle(foreRest, foreAng) - upper; // the forearm already turns with the upper arm
        }

        static Vector2 Rot(Vector2 v, float deg) { return CampPuppetRig.Rotate(v, deg); }
    }
}
