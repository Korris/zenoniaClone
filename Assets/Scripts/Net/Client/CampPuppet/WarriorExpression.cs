using UnityEngine;

namespace ZenoniaProto
{
    /// <summary>
    /// The Warrior's face over time (ChatGPT P4d "cute expressions", ExpressionMotion.csv; user: "cái ánh mắt lúc cười xấu quá", "làm nó cute hơn"):
    /// eye / mouth sprites switch at the keys and hold (no cross-fade), blush alpha and the ear turns are smoothstepped between keys.
    /// Idle clip = time in the 6.4 s skewer round (stern at rest, closed-eye sniff, a small smile); React clip = the 1.2 s pick reaction (open laugh
    /// with the little fang is kept for being picked). Random blinks and ear twitches are locked over 3.98-5.94 s of the round and during React.
    /// </summary>
    public static class WarriorExpression
    {
        public struct Face { public int Eyes, Mouth; public float Blush, EarL, EarR; }

        // time, eyes, mouth, blush alpha, EarL deg, EarR deg (+ = counter-clockwise, relative to rest in the head's frame)
        static readonly float[,] Idle =
        {
            { 0f, 0, 0, 0f, 0f, 0f }, { 3.98f, 0, 0, 0f, 0f, 0f }, { 4.12f, 1, 0, 0.06f, -0.3f, 0.2f }, { 4.18f, 2, 0, 0.12f, -0.5f, 0.4f },
            { 4.35f, 2, 1, 0.22f, -0.9f, 0.7f }, { 4.64f, 2, 1, 0.35f, -1f, 0.8f }, { 4.76f, 3, 1, 0.5f, -1.4f, 1f }, { 4.9f, 3, 1, 0.75f, -3f, 2.2f },
            { 5.12f, 3, 1, 0.75f, -1.6f, 1.3f }, { 5.26f, 1, 1, 0.62f, -0.9f, 0.8f }, { 5.32f, 0, 1, 0.5f, -0.5f, 0.4f }, { 5.7f, 0, 0, 0.15f, 0f, 0f },
            { 5.94f, 0, 0, 0f, 0f, 0f }, { 6.4f, 0, 0, 0f, 0f, 0f },
        };
        static readonly float[,] React =
        {
            { 0f, 0, 0, 0f, 0f, 0f }, { 0.07f, 0, 1, 0.1f, 0.6f, -0.4f }, { 0.12f, 1, 1, 0.22f, 0f, 0f }, { 0.17f, 3, 1, 0.45f, -1.6f, 1.2f },
            { 0.24f, 3, 2, 0.75f, -3.6f, 2.8f }, { 0.31f, 3, 2, 1f, -4.5f, 3.7f }, { 0.47f, 3, 2, 1f, -2.3f, 1.8f }, { 0.64f, 3, 2, 0.95f, -2.7f, 2f },
            { 0.72f, 3, 1, 0.84f, -1.8f, 1.6f }, { 0.8f, 1, 1, 0.69f, -1.2f, 1f }, { 0.85f, 0, 1, 0.5f, -0.7f, 0.5f }, { 1.08f, 0, 0, 0.1f, 0f, 0f },
            { 1.2f, 0, 0, 0f, 0f, 0f },
        };

        /// <summary>No random blink / ear twitch while the round's face is acting.</summary>
        public static bool Locked(float actionT) { return actionT >= 3.98f && actionT < 5.94f; }

        public static Face Round(float t) { return Sample(Idle, t); }

        /// <summary>The pick reaction over the round's face `idle`: blush / ears start from the current values (0.12 s), and the last 0.2 s hand
        /// back to the round's held face. If the eyes were shut, they stay shut until 0.17 s, then go straight to the smiling eyes.</summary>
        public static Face Pick(float r, Face idle)
        {
            Face f = Sample(React, r);
            float inW = CampMotionMath.Apply(CampMotionMath.Ease.Smooth, r / 0.12f);
            float outW = CampMotionMath.Apply(CampMotionMath.Ease.Smooth, (r - 1.0f) / 0.2f);
            f.Blush = Mix(idle.Blush, f.Blush, inW, outW); f.EarL = Mix(idle.EarL, f.EarL, inW, outW); f.EarR = Mix(idle.EarR, f.EarR, inW, outW);
            if (r < 0.17f && idle.Eyes == 2) f.Eyes = 2;
            if (r >= 1.0f) { f.Eyes = idle.Eyes; f.Mouth = idle.Mouth; }
            return f;
        }

        static float Mix(float idle, float react, float inW, float outW) { return Mathf.Lerp(Mathf.Lerp(idle, react, inW), idle, outW); }

        static Face Sample(float[,] k, float t)
        {
            int n = k.GetLength(0);
            var f = new Face();
            if (t <= k[0, 0] || t >= k[n - 1, 0]) return f;
            for (int i = 1; i < n; i++)
            {
                if (t >= k[i, 0]) continue;
                float s = CampMotionMath.Apply(CampMotionMath.Ease.Smooth, (t - k[i - 1, 0]) / (k[i, 0] - k[i - 1, 0]));
                f.Eyes = (int)k[i - 1, 1]; f.Mouth = (int)k[i - 1, 2]; // sprites switch at the key and hold
                f.Blush = Mathf.Lerp(k[i - 1, 3], k[i, 3], s);
                f.EarL = Mathf.Lerp(k[i - 1, 4], k[i, 4], s);
                f.EarR = Mathf.Lerp(k[i - 1, 5], k[i, 5], s);
                return f;
            }
            return f;
        }
    }
}
