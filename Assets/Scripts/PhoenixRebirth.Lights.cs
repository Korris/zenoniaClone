using UnityEngine;
using static ZenoniaProto.ClericRiteArt;

namespace ZenoniaProto
{
    /// <summary>
    /// PhoenixRebirth's light: the release burst at the raised hand, golden motes / feathers / sparkles that spiral in from the whole circle
    /// while the cast gathers (charge), burst out over the circle at 0.9 s (release), then orbit, rise (feathers sink and sway) and fade;
    /// and the sparks that follow the phoenix's dissolving edge from tail to crest (like ForestSpirit.ReleaseSparks).
    /// </summary>
    public sealed partial class PhoenixRebirth
    {
        const float HandLift = 1.05f; // the raised hand, in hero heights (ClericAscensionLightFx.Hand = 25 units)
        ClericRiteQuads lights, sparks, halo;
        int motes, embers;

        void BuildLights(int behind)
        {
            motes = clock.Own ? 210 : clock.Lod == FxTier.Near ? 96 : 40;
            embers = clock.Own ? 90 : clock.Lod == FxTier.Near ? 44 : 18;
            lights = new ClericRiteQuads(transform, mat, motes + 1, FeelConfig.FxOrder - 25);
            lights.Tile(0, Mote);
            halo = new ClericRiteQuads(transform, mat, 1, behind); // the release burst sits behind the Cleric (rule 3: self buff never covers the hero)
            halo.Tile(0, Burst);
            halo.Seal();
            for (int i = 1; i <= motes; i++) lights.Tile(i, i % 4 == 0 ? Feather : i % 5 == 0 ? Sparkle : Mote);
            lights.Seal();
            sparks = new ClericRiteQuads(transform, mat, embers, behind);
            for (int i = 0; i < embers; i++) sparks.Tile(i, i % 3 == 0 ? Sparkle : Mote);
            sparks.Seal();
        }

        void Lights(float t, float hit, float dim)
        {
            float r = radius;
            Vector2 hand = clock.Anchor + Vector2.up * (HandLift * H);
            float flash = Mathf.Exp(-hit * hit * 40f);
            float glow = (.3f * Ease(t / .8f) + Ease((t - .82f) / .08f)) * (1f - Ease((t - 1f) / .75f));
            halo.Draw(0, hand, r * 1.3f, r * 1.15f, 0f, dim * .55f * glow); // capture r1/r2: 2.5 r, then 1.5 r over the hero, blew the screen white
            halo.Upload();
            lights.Hide(0);
            for (int i = 1; i <= motes; i++)
            {
                float seed = Mathf.Repeat(i * .41421356f, 1f), lift = Hash(i + 3);
                bool feather = i % 4 == 0, star = !feather && i % 5 == 0;
                float variant = i % 10 == 1 ? 1f : seed * .5f;                 // a tenth life green, the rest gold -> ivory
                float a = i * 2.39996f + t * .3f;
                float charge = Ease((t - .05f - .25f * seed) / (.75f - .25f * seed));
                float swirl = a + 2.4f * charge;
                var ray = new Vector2(Mathf.Cos(swirl), Mathf.Sin(swirl) * Squash);
                Vector2 source = center + r * ray * (.35f + .8f * seed) + Vector2.up * (H * (.2f + 1.5f * lift));
                Vector2 pos = Vector2.Lerp(source, hand, charge * charge);
                float age = hit - .06f * seed;
                float fly = 1f - Mathf.Exp(-Mathf.Max(0f, age) * (3.4f + 1.4f * Mathf.Sin(i * 4.63f)));
                var outRay = new Vector2(Mathf.Cos(a), Mathf.Sin(a) * Squash);
                Vector2 outward = center + r * outRay * (.4f + .75f * seed) + Vector2.up * (H * (.3f + 1.3f * lift));
                pos = Vector2.Lerp(pos, outward, fly) + Vector2.up * (r * 2.6f * fly * (1f - fly) * (.12f + .4f * seed));
                float drift = Ease((t - 1.45f) / 1f);
                float cycle = Mathf.Repeat(t * (.3f + .3f * seed) + seed, 1f);
                if (feather) pos += new Vector2(Mathf.Sin(t * 2.2f + i) * H * .35f, -H * .55f * drift);
                else pos += new Vector2(Mathf.Cos(a * 3f + t) * H * .25f, H * (.9f * cycle + .5f) * drift);
                float leave = Ease((t - 2.05f - .45f * seed) / .45f);
                float show = Ease((t - .3f * seed) / .25f) * (1f - leave) * (.6f + .4f * Mathf.Sin(i + t * (3f + 4f * seed)));
                float size = H * (.12f + .14f * seed) * (1f + .6f * flash);
                if (feather)
                {
                    float flutter = .55f + .45f * Mathf.Abs(Mathf.Cos(6f * t + i));
                    lights.Draw(i, pos, H * (.36f + .14f * seed), H * .15f * flutter, a + 1.3f * Mathf.Sin(t * 2.5f + i), dim * show);
                }
                else lights.Draw(i, pos, star ? size * 1.7f : size, star ? size * 1.7f : size, star ? .4f * Mathf.Sin(t + i) : 0f, dim * show, 0f, 0f, variant);
            }
            lights.Upload();
        }

        /// <summary>Sparks born on the phoenix's dissolving edge (tail -> crest), drifting up and out.</summary>
        void Farewell(float t, Vector2 anchor, float scale, float melt, float dim)
        {
            Vector2 foot = bird.localPosition;
            for (int i = 0; i < embers; i++)
            {
                float y = Mathf.Repeat(.618034f * i, 1f), seed = Mathf.Repeat(.414214f * i, 1f);
                float pass = 1.55f + (y + .1f) / 1.2f * .85f;  // when the front crosses this height
                float age = t - pass;
                if (age < 0f || age > .75f) { sparks.Hide(i); continue; }
                float u = y > .45f ? .04f + .92f * seed : .12f + .5f * seed;
                Vector2 pos = foot + scale * new Vector2((u - .5f) * 605f, y * 600f)
                    + new Vector2(H * .3f * Mathf.Sin(age * 5f + i), H * age * (.9f + .8f * seed));
                float size = H * (.07f + .09f * seed);
                sparks.Draw(i, pos, size, size, i + age, dim * Ease(age / .06f) * (1f - Ease((age - .15f) / .6f)), 0f, 0f, seed * .5f);
            }
            sparks.Upload();
        }
    }
}
