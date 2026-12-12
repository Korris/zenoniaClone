using UnityEngine;

namespace ZenoniaProto
{
    /// <summary>
    /// A code-driven whole-figure "body kick" for skills without painted wind-up frames (Meteor Knuckle V4, 12/2026): lean back + crouch while
    /// charging (anticipation), snap forward on the release, overshoot and settle (follow-through). View only, on the skill clock (GameClock.Dt,
    /// so a hit-stop holds it). Added on top of the walking lean in Lean() / Lift().
    /// </summary>
    public partial class HeroRenderer
    {
        struct KickKey { public float T, Deg, Shift, Dip; public KickKey(float t, float deg, float shift, float dip) { T = t; Deg = deg; Shift = shift; Dip = dip; } }

        KickKey[] kickKeys;
        float kickClock, kickDirX;
        Vector2 kickDir;
        float kickDeg, kickDip;
        Vector2 kickShift;

        /// <summary>Punch wind-up toward screen direction `dir`: `releaseMs` = the release frame, `shiftUnits` = full lean-back slide.
        /// `anticipation` off: no lean back / crouch; `followThrough` off: no forward snap / overshoot (straight back to rest).</summary>
        public void PlayPunchKick(Vector2 dir, float releaseMs, float shiftUnits, bool anticipation, bool followThrough)
        {
            if (!anticipation && !followThrough) { kickKeys = null; return; }
            float r = releaseMs;
            kickDir = dir.sqrMagnitude > 0f ? dir.normalized : Vector2.right;
            kickDirX = kickDir.x;
            float s = shiftUnits;
            var keys = new System.Collections.Generic.List<KickKey>(8) { new KickKey(0f, 0f, 0f, 0f) };
            if (anticipation)
            {
                keys.Add(new KickKey(0.2f * r, -1.5f, -0.2f * s, 0.015f));      // settle into the stance
                keys.Add(new KickKey(0.85f * r, -7f, -1f * s, 0.05f));          // leaned back, crouched: the punch is loaded
                keys.Add(new KickKey(r, -7.5f, -1.05f * s, 0.055f));            // held to the release
            }
            else keys.Add(new KickKey(r, 0f, 0f, 0f));
            if (followThrough)
            {
                keys.Add(new KickKey(r + 45f, 6f, 0.7f * s, -0.03f));           // snaps into the punch, stretched up
                keys.Add(new KickKey(r + 140f, -1.5f, -0.1f * s, 0.01f));       // overshoots back
                keys.Add(new KickKey(r + 280f, 0f, 0f, 0f));                    // settles
            }
            else keys.Add(new KickKey(r + 40f, 0f, 0f, 0f));
            kickKeys = keys.ToArray();
            kickClock = 0f;
        }

        /// <summary>Advances the kick and returns (rotation deg, local shift, dip) to add to the lean.</summary>
        void TickKick(float dt)
        {
            kickDeg = 0f; kickDip = 0f; kickShift = Vector2.zero;
            if (kickKeys == null) return;
            kickClock += dt * 1000f;
            KickKey[] k = kickKeys;
            if (kickClock >= k[k.Length - 1].T) { kickKeys = null; return; }
            int i = 1;
            while (i < k.Length - 1 && kickClock > k[i].T) i++;
            float u = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(k[i - 1].T, k[i].T, kickClock));
            float deg = Mathf.Lerp(k[i - 1].Deg, k[i].Deg, u), sh = Mathf.Lerp(k[i - 1].Shift, k[i].Shift, u);
            kickDip = Mathf.Lerp(k[i - 1].Dip, k[i].Dip, u);
            kickDeg = -kickDirX * deg;                                            // + deg = toward the punch (clockwise when punching right)
            kickShift = new Vector2(kickDir.x, kickDir.y * 0.4f) * sh;
        }
    }
}
