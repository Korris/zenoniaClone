using UnityEngine;
using static ZenoniaProto.ClericRiteArt;

namespace ZenoniaProto
{
    /// <summary>
    /// HolyBellRite's water and light: motes spiral in from the circle into the bell until the strike (charge); at 0.3 s droplets fly out of
    /// the bell in arcs and splash on the ground (a ring each), the motes burst out over the circle, orbit and rise (release); sparks follow
    /// the bell's dissolving edge at the end.
    /// </summary>
    public sealed partial class HolyBellRite
    {
        int drops, embers, dropBase, emberBase;

        void BuildDrops()
        {
            drops = clock.Own ? 150 : clock.Lod == FxTier.Near ? 70 : 28;
            embers = clock.Own ? 40 : clock.Lod == FxTier.Near ? 20 : 8;
        }

        void TileDrops(ClericRiteQuads batch, int start)
        {
            dropBase = start;
            for (int i = 0; i < drops; i++) batch.Tile(start + i, i % 3 == 0 ? Droplet : i % 7 == 0 ? Sparkle : Mote);
            emberBase = start + drops;
            for (int j = 0; j < embers; j++) batch.Tile(emberBase + j, j % 3 == 0 ? Sparkle : Mote);
        }

        void Drops(float t, float hit, Vector2 mouth, float dim)
        {
            float flash = Mathf.Exp(-hit * hit * 60f);
            for (int i = 0; i < drops; i++)
            {
                float seed = Mathf.Repeat(i * .41421356f, 1f), lift = Hash(i + 3), a = i * 2.39996f;
                var ray = new Vector2(Mathf.Cos(a), Mathf.Sin(a) * Squash);
                int q = dropBase + i;
                if (i % 3 == 0)
                {
                    float fall = .45f + .3f * seed, u = (hit - .15f * seed) / fall;
                    Vector2 land = center + radius * ray * (.25f + .8f * seed);
                    float arc = H * (.9f + .8f * lift);
                    if (u < 0f || u > 1f) air.Hide(q);
                    else
                    {
                        Vector2 start = mouth + (land - mouth).normalized * (.4f * H);
                        Vector2 pos = Vector2.Lerp(start, land, u) + Vector2.up * (arc * 4f * u * (1f - u));
                        Vector2 vel = land - mouth + Vector2.up * (arc * 4f * (1f - 2f * u));
                        air.Draw(q, pos, H * .22f, H * .13f, Mathf.Atan2(vel.y, vel.x), dim * .8f * Ease((u - .05f) / .15f), 0f, 0f, seed * .5f); // r2: full drops at the mouth hid the Cleric
                    }
                    float splash = (u - 1f) * fall / .4f;
                    if (splash < 0f || splash > 1f) pool.Hide(1 + i);
                    else { float w = H * (.15f + .6f * Out(splash)); pool.Draw(1 + i, land, w, w * Squash, 0f, dim * .85f * (1f - splash), 0f, 0f, .4f); }
                    continue;
                }
                pool.Hide(1 + i);
                float charge = Ease((t - .1f * seed) / (.27f - .1f * seed));
                float swirl = a + 2.6f * charge + t * .4f;
                Vector2 source = center + radius * (.45f + .7f * seed) * new Vector2(Mathf.Cos(swirl), Squash * Mathf.Sin(swirl)) + Vector2.up * (H * (.2f + 1.1f * lift));
                Vector2 at = Vector2.Lerp(source, mouth, charge * charge);
                float age = hit - .05f * seed;
                float fly = 1f - Mathf.Exp(-Mathf.Max(0f, age) * (3.6f + 1.2f * Mathf.Sin(i * 4.63f)));
                Vector2 outward = center + radius * (.35f + .8f * seed) * ray + Vector2.up * (H * (.4f + 1.2f * lift));
                at = Vector2.Lerp(at, outward, fly) + Vector2.up * (radius * 2f * fly * (1f - fly) * (.1f + .3f * seed));
                float drift = Ease((t - 1.1f) / .6f), cycle = Mathf.Repeat(t * (.4f + .3f * seed) + seed, 1f);
                at += new Vector2(Mathf.Cos(a * 3f + t) * H * .2f, H * (.3f + .8f * cycle) * drift);
                float leave = Ease((t - 1.4f - .35f * seed) / .35f);
                float show = Ease((t - .15f * seed) / .15f) * (1f - leave) * (.6f + .4f * Mathf.Sin(i + t * (3f + 4f * seed)));
                float size = H * (.1f + .12f * seed) * (1f + .6f * flash) * (i % 7 == 0 ? 1.7f : 1f);
                air.Draw(q, at, size, size, .3f * Mathf.Sin(t + i), dim * show, 0f, 0f, seed * .5f);
            }
        }

        /// <summary>Sparks born on the bell's dissolving edge (mouth -> crown), drifting up.</summary>
        void BellSparks(float t, Vector2 pivot, float angle, float scale, float melt, float dim)
        {
            for (int j = 0; j < embers; j++)
            {
                int q = emberBase + j;
                float y = Mathf.Repeat(.618034f * j, 1f), seed = Mathf.Repeat(.414214f * j, 1f);
                float age = t - (MeltAt + (y + .1f) / 1.2f * .35f);
                if (age < 0f || age > .6f) { air.Hide(q); continue; }
                float u = Mathf.Lerp(.15f + .3f * y, .95f - .15f * y, seed);
                Vector2 pos = pivot + Rotate(new Vector2(u * BellW, y * BellPx) - BellPivot, angle) * scale
                    + new Vector2(H * .2f * Mathf.Sin(age * 6f + j), H * age * (.8f + .7f * seed));
                float size = H * (.06f + .07f * seed);
                air.Draw(q, pos, size, size, j + age, dim * Ease(age / .05f) * (1f - Ease((age - .12f) / .48f)), 0f, 0f, .5f);
            }
        }
    }
}
