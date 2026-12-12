using UnityEngine;

namespace ZenoniaProto
{
    /// <summary>
    /// Bird-like wing flap without tearing the pair apart (09/12/2026, user: "mày biết con chim vỗ cánh sao không" after the old flap, a turn of each
    /// half about the spine, opened a wedge down the middle). Each half keeps its spine edge fixed and its vertical lines vertical; only its span
    /// swings up / down like a wing hinged at the shoulder: x' = x cos(a), y' = y + |x| sin(a) (tips rise for a &gt; 0). That linear map is set on two
    /// transforms (Unity cannot hold a shear directly): pivot = R(phi) * Scale(s1, s2), art child = R(theta) (2x2 SVD of the map).
    /// </summary>
    public static class WingsFlapShear
    {
        /// <summary>side: -1 = the half lies left of its pivot (x &lt; 0), +1 = right. flapDeg: + lifts the tip.</summary>
        public static void Apply(Transform pivot, Transform art, float flapDeg, int side)
        {
            float r = flapDeg * Mathf.Deg2Rad;
            float a = Mathf.Cos(r), b = 0f, c = side * Mathf.Sin(r), d = 1f; // [x'; y'] = [a b; c d] [x; y]
            float e = (a + d) * 0.5f, f = (a - d) * 0.5f, g = (c + b) * 0.5f, h = (c - b) * 0.5f;
            float q = Mathf.Sqrt(e * e + h * h), w = Mathf.Sqrt(f * f + g * g);
            float s1 = q + w, s2 = q - w;
            float a1 = Mathf.Atan2(g, f), a2 = Mathf.Atan2(h, e);
            float theta = (a2 - a1) * 0.5f, phi = (a2 + a1) * 0.5f;
            pivot.localRotation = Quaternion.Euler(0f, 0f, phi * Mathf.Rad2Deg);
            pivot.localScale = new Vector3(s1, s2, 1f);
            art.localRotation = Quaternion.Euler(0f, 0f, theta * Mathf.Rad2Deg);
            art.localScale = Vector3.one;
        }

        public static void Reset(Transform pivot, Transform art)
        {
            pivot.localRotation = Quaternion.identity; pivot.localScale = Vector3.one;
            art.localRotation = Quaternion.identity; art.localScale = Vector3.one;
        }
    }
}
