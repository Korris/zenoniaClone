using UnityEngine;
using static ZenoniaProto.InfernoCrashArt;

namespace ZenoniaProto
{
    // The 13 small hits (450-870 ms: a painted flame crescent each, swirling round the hero), the small flame vortices that grow on the rim with them,
    // and the 940 eruption (5 vortices inside the ring + ring wave + impact star) of Inferno Crash V4.
    internal sealed partial class InfernoCrashRite
    {
        static float H(int i) { return ClericRiteArt.Hash(i); }

        /// <summary>Where a barrage spark burst of hit i is laid (a VFX layout, not the hitbox): inside the ring, the centre left open.</summary>
        Vector2 SlashSpot(int i) { return G(i * 2.4f + H(i + 11) * .8f, radius * (.28f + .3f * H(i * 3 + 5))) + new Vector2(0f, 4f); }

        static bool IsFront(float angle) { return Mathf.Sin(angle) < -.2f; }

        /// <summary>One looping flame vortex (sheet 0, 460 ms, random phase) standing on `foot`, `h` units tall (the painted flame fills ~73 % of its cell, its base
        /// sits 13 % above the cell bottom). Front ones go in the front batch (over the crowd), back ones in the rear batch (under every hero); wScale > 1 = wider.</summary>
        void PlayVortex(int slot, bool front, Vector2 foot, float h, float wScale, float alpha, float phase, float wash = 0f, float rot = 0f)
        {
            float s = h / .73f, u = Mathf.Repeat(clock.AgeMs / 460f + phase, 1f);
            Vector2 c = foot + new Vector2(0f, .37f * s);
            ClericRiteQuads q = front ? air : rear;
            int i = front ? aVort + slot : slot;
            Play(q, i, Vortex, u, c, s * wScale, s, rot, alpha, wash + (front ? 0f : .05f));
            // warm yellow halo, additive, only on every other flame and at 0.28: overlapping halos stack linearly and merged into a yellow-white blob
            if (slot % 2 == 0) Play(q, i + Vorts, Vortex, u, c + new Vector2(0f, .02f * s), s * wScale * 1.12f, s * 1.06f, rot, alpha * .28f, 0f, FlipAdd);
            else q.Hide(i + Vorts);
            if (front) { rear.Hide(slot); rear.Hide(Vorts + slot); } else { air.Hide(aVort + slot); air.Hide(aVort + Vorts + slot); }
        }

        void HideVortex(int slot) { rear.Hide(slot); rear.Hide(Vorts + slot); air.Hide(aVort + slot); air.Hide(aVort + Vorts + slot); }

        /// <summary>13 painted flame crescents: one per hit (140 ms each, 3-4 alive at once), 2.4-3.4 tiles across, turning round the hero with every hit.</summary>
        void Barrage(float t)
        {
            int n = pr.Small.Length;
            for (int i = 0; i < n; i++)
            {
                float l = t - pr.Small[i];
                if (l < 0f || l >= 140f) { air.Hide(aSlash + i); continue; }
                float grow = i < 4 ? 1f : i < 9 ? 1.1f : 1.2f;
                float size = Mathf.Lerp(1.6f, 2.3f, H(i + 3)) * Mathf.Lerp(.7f, 1.3f, H(i + 60)) * T * scale * grow / .85f;   // 1.4-2.2 tiles of arc x 0.7-1.3, kept OFF the hero: laid on the inner rim
                float ang = i * 2.4f + H(i + 11), rot = H(i * 7 + 2) * 6.28f, side = H(i + 70) < .5f ? 1f : -1f;
                Play(air, aSlash + i, Crescent, l / 140f, G(ang, radius * Mathf.Lerp(.45f, .7f, H(i + 80))) + new Vector2(0f, 6f), side * size, size * Mathf.Lerp(.7f, 1.1f, H(i + 90)), rot, 1f);
            }
        }

        /// <summary>Small flame vortices rooted on the 3-tile rim: one appears with each hit and grows with the barrage (0.6 -> 1.1 tiles), they surge with the
        /// 940 and 1100 beats and die one by one after the finale (burning down) while the crown stands.</summary>
        void Vortices(float t)
        {
            float first = pr.Small[0], last = pr.Small[pr.Small.Length - 1], build = Mathf.Clamp01((t - first) / Mathf.Max(1f, last - first));
            for (int i = 0; i < Rim; i++)
            {
                int slot = Eru + Crown + i;
                float ang = i * Mathf.PI * 2f / Rim + .3f + (H(i + 150) - .5f) * .3f, reach = radius * (.9f + .07f * H(i + 160));
                bool front = IsFront(ang);
                float la = t - pr.Small[Mathf.Min(i, pr.Small.Length - 1)], e = t - pr.EruptionMs, f = t - pr.FinaleMs;
                if (la < 0f) { HideVortex(slot); continue; }
                float surge = 1f + .3f * Out(e / 80f) * (1f - Ease((e - 160f) / 200f));
                float h = Mathf.Lerp(.6f, 1.1f, build) * T * scale * surge * (front ? .55f : 1f) * Back(la / 150f);
                float dieAt = pr.FinaleMs + 300f + i * 60f;
                float alpha = 1f - Ease((t - dieAt) / 300f);
                PlayVortex(slot, front, G(ang, reach), h * (1f - .4f * Ease((t - dieAt) / 300f)), front ? 1.5f : 1f, alpha, H(i + 170), f >= 0f ? .25f * Mathf.Exp(-f / 150f) : 0f);
            }
        }

        /// <summary>940 ms: a second fire ring to the edge, a star core, and 5 big vortices (1.1-1.8 tiles) burst up inside the ring; they stay and join the crown.</summary>
        void Eruption(float t)
        {
            float l = t - pr.EruptionMs;
            FireRingAt(gRingEru, l, 1f, .9f);
            StarAt(gStarEru, l, 2.2f, .55f);
            for (int k = 0; k < Eru; k++)
            {
                float ang = (k * 72f + 25f) * Mathf.Deg2Rad + (H(k + 40) - .5f) * .5f, reach = Mathf.Lerp(.62f, .85f, H(k + 50)) * radius;   // never in the inner tile: the hero stays visible
                bool front = IsFront(ang);
                float lk = l - H(k + 60) * 40f, dieAt = pr.FinaleMs - 120f + k * 25f;      // gone just as the crown pops at 1100 (they used to stack with it)
                if (lk < 0f) { HideVortex(k); continue; }
                float h = Mathf.Lerp(1.1f, 1.8f, H(k + 70)) * T * scale * (front ? .6f : 1f) * Back(lk / 130f) * (1f - .5f * Ease((t - dieAt) / 320f));
                PlayVortex(k, front, G(ang, reach), h, front ? 1.4f : 1f, 1f - Ease((t - dieAt) / 320f), H(k + 80), lk < 120f ? .3f : 0f);
            }
        }
    }
}
