using UnityEngine;

namespace ZenoniaProto
{
    /// <summary>Extra camera impulse channels of CameraFollow (summed in LateUpdate with the Kick / KickDown channel): a directional kick
    /// (plain quadratic ease or a recoil curve with a small swing back) and a short Perlin rumble in exact 720p pixels.</summary>
    public partial class CameraFollow
    {
        // Directional kick + rumble channels (Meteor Knuckle V2 "Heavy Punch", ChatGPT 10/12/2026): summed with the kick above, never
        // overwriting it; the new channels run on unscaled time (a hit-stop elsewhere does not freeze them); the sum is capped at MaxImpulsePx.
        static Vector2 dirKick;                 // picture displacement direction (unit) of the directional kick
        static float dirPx, dirLeft, dirTotal;  // quadratic decay A(t) = px (1 - t/ms)^2, or the recoil curve below
        static bool dirRecoil;
        static float rumblePx, rumbleLeft, rumbleTotal;
        const float MaxImpulsePx = 11f;
        // Recoil curve (share of the kick over time share): JOLT - small swing back past rest - settle (Meteor Knuckle V2.1 release:
        // 8 px at 0, 4 at 20 ms, 0 at 45, -1.5 at 70, 0 at 100, rest until 140 ms)
        static readonly float[] RecoilT = { 0f, 0.143f, 0.321f, 0.5f, 0.714f, 1f }, RecoilV = { 1f, 0.5f, 0f, -0.1875f, 0f, 0f };

        static float RecoilAt(float t)
        {
            for (int i = 1; i < RecoilT.Length; i++)
                if (t <= RecoilT[i]) return Mathf.Lerp(RecoilV[i - 1], RecoilV[i], Mathf.SmoothStep(0f, 1f, (t - RecoilT[i - 1]) / (RecoilT[i] - RecoilT[i - 1])));
            return 0f;
        }

        static float DirAmount() { if (dirLeft <= 0f) return 0f; float t = 1f - dirLeft / dirTotal; return dirPx * (dirRecoil ? RecoilAt(t) : Sq(1f - t)); }

        /// <summary>A recoil jolt: the PICTURE jumps `px` 720p pixels along `pictureDir`, comes back, swings ~19 % past rest and settles over `ms`
        /// (pass the opposite of the punch direction). Same channel / max rule as KickDirectional.</summary>
        public static void KickRecoil(Vector2 pictureDir, float px, float ms) { if (StartDirectional(pictureDir, px, ms)) dirRecoil = true; }

        /// <summary>The PICTURE jolts `px` 720p pixels along screen direction `pictureDir` (x right, y up) on this frame and eases back over `ms`
        /// (quadratic). Recoil: pass the opposite of the punch / shot direction. A new kick replaces the running one only when it is at least as
        /// strong as what is left of it (max, no stacking). No-op when effects are off.</summary>
        public static void KickDirectional(Vector2 pictureDir, float px, float ms) { StartDirectional(pictureDir, px, ms); }

        static bool StartDirectional(Vector2 pictureDir, float px, float ms)
        {
            if (!NetMode.RendersFx || !FeelConfig.FxOn || px <= 0f || ms <= 0f || pictureDir.sqrMagnitude < 1e-6f) return false;
            if (Mathf.Abs(DirAmount()) > px) return false;
            dirKick = pictureDir.normalized;
            dirPx = Mathf.Min(MaxImpulsePx, px);
            dirTotal = dirLeft = ms / 1000f;
            dirRecoil = false;
            return true;
        }

        /// <summary>Scales what is left of the running directional kick (a release recoil still running when the impact lands: x 0.35).</summary>
        public static void DampDirectional(float factor) { if (dirLeft > 0f) dirPx *= Mathf.Clamp01(factor); }

        /// <summary>Short Perlin aftershock: `px` 720p pixels at the start, amplitude (1 - t/ms)^2, ~24 Hz, no rotation. Max rule, no stacking.</summary>
        public static void Rumble(float px, float ms)
        {
            if (!NetMode.RendersFx || !FeelConfig.FxOn || px <= 0f || ms <= 0f) return;
            float left = rumbleLeft > 0f ? rumblePx * Sq(rumbleLeft / rumbleTotal) : 0f;
            if (left > px) return;
            rumblePx = Mathf.Min(MaxImpulsePx, px);
            rumbleTotal = rumbleLeft = ms / 1000f;
        }

        static float Sq(float v) { return v * v; }
    }
}
