using UnityEngine;
using static ZenoniaProto.InfernoCrashArt;

namespace ZenoniaProto
{
    // The 350 % finisher (1100 ms) of Inferno Crash V4: the fire ring to the 3-tile edge that STAYS as a glowing ground ring under the wall, a smaller impact star,
    // the blinding point, and the crown: a dense overlapping wall of painted flame vortices all round the ring (back half tall 2.5-3.8 tiles, sides sweeping,
    // front low and wide, all leaning outward, varied scale / flip), growing from small flames that appear with the 13 hits. The inner tile stays clear so the
    // hero is fully visible; the wall stands ~0.8 s then burns down one flame at a time.
    internal sealed partial class InfernoCrashRite
    {
        void Finale(float t)
        {
            float l = t - pr.FinaleMs;
            // ground ring: the one-shot wave (260 ms) then its brightest frame held under the wall until the flames die
            if (l < 260f) FireRingAt(gRingFin, l, 1.04f, 1.2f);
            else Play(ground, gRingFin, FireRing, .68f, center + new Vector2(0f, -2f), 2f * radius * 1.04f / .82f, 2f * radius * 1.04f / .82f * 1.4f, 0f, .75f * (1f - Ease((l - 900f) / 600f)));
            StarAt(gStarFin, l, 3.4f, .8f);
            float cw = 1.4f * T * scale;
            air.Draw(aFlashFin, center + new Vector2(0f, 3f), cw, cw * .62f, 0f, l >= 0f && l < 150f ? (l < 40f ? 1f : 1f - (l - 40f) / 110f) * .4f * glow : 0f);

            // the crown: 14 BIG overlapping flames on the rim, one vortex wall: back ones 3-4.5 tiles (about 1.5-2 x the hero), sides sweeping, front ones low
            // and wide (a squashed vortex, x2.6 wide); every one turned 20-30 degrees along the ring in the same spin sense, scale 0.6-1.5, random flip / squash
            for (int c = 0; c < Crown; c++)
            {
                int slot = Eru + c;
                float ang = (c * 360f / Crown + 8f) * Mathf.Deg2Rad + (H(c + 80) - .5f) * .1f, reach = Mathf.Lerp(.84f, 1f, H(c + 90)) * radius;
                bool front = IsFront(ang);
                if (l < 0f) { HideVortex(slot); continue; }      // no crown flames during the chain: they pop up together at 1100
                float up = Mathf.Sin(ang);                                      // 1 back .. -1 front
                float varScale = Mathf.Lerp(.6f, 1.5f, H(c + 110));             // big scale variance
                float full = front ? Mathf.Lerp(.5f, .9f, H(c + 110)) : Mathf.Min(3f, Mathf.Lerp(1.8f, 3f, Mathf.Clamp01(.3f + .7f * up)) * Mathf.Lerp(.8f, 1.05f, H(c + 112)) * (.85f + .15f * varScale));   // back flames <= 3 tiles (4.5 made one solid mass)
                float grow = full * Mathf.Min(Back((l - H(c + 100) * 50f) / 170f), 1.05f);       // overshoot capped at 5 %
                float dieAt = 800f + c * 45f, burn = Ease((l - dieAt) / 360f);
                float flip = H(c + 130) < .5f ? 1f : -1f;
                float rot = .5f * up + (H(c + 140) - .5f) * .25f;               // along the ring direction (counter-clockwise): the whole wall swirls one way
                float wScale = front ? Mathf.Lerp(1.0f, 1.3f, H(c + 120)) : Mathf.Lerp(1.0f, 1.2f, H(c + 120));     // front: short, never squashed wider than 1.3x (squashed vortices read as a squiggle fence)
                PlayVortex(slot, front, G(ang, reach), grow * T * scale * (1f - .45f * burn), wScale * flip, (1f - burn) * (front ? 1f : .85f), H(c + 190), l >= 0f ? .3f * Mathf.Exp(-l / 140f) : 0f, rot);
            }
        }
    }
}
