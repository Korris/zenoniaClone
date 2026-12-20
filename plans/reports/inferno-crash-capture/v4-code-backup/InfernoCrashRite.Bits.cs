using UnityEngine;
using static ZenoniaProto.InfernoCrashParticles;

namespace ZenoniaProto
{
    // The flying bits of Inferno Crash V2: hundreds of themed particles, not round dots: sparks (streaks along their flight, with drag), ember shards,
    // coal / rock chips, ash smoke. All laid out once at build time with closed-form motion; the crowd tier decides how many survive.
    internal sealed partial class InfernoCrashRite
    {
        static float Rnd(float a, float b) { return Random.Range(a, b); }

        /// <summary>Where the hero's body is `u` (0..1) of the way through the leap: the ground line plus the arc height (the same curve InfernoCrashUltimate lifts on).</summary>
        Vector2 LeapAt(float u) { u = Mathf.Clamp01(u); return Vector2.Lerp(takeOff, center, u) + new Vector2(0f, 10f + Mathf.Sin(u * Mathf.PI) * lift); }

        /// <summary>A fan of sparks thrown out of `at`: n bits with drag, rising then falling.</summary>
        void Sparks(float t0, Vector2 at, int n, float speed, float spreadRad, float aim, float s0 = 2.2f)
        {
            n = Mathf.Max(1, n / 2);      // V4: half as many, shorter, warm: ember-like (the painted fire carries the picture)
            for (int i = 0; i < n; i++)
            {
                float a = aim + Rnd(-spreadRad, spreadRad), sp = speed * Rnd(.4f, .9f);
                bits.Add(Kind.Spark, t0 + Rnd(0f, 30f), Rnd(260f, 520f), at, new Vector2(Mathf.Cos(a) * sp, Mathf.Sin(a) * sp * .85f), -120f, Rnd(s0, s0 * 1.6f), .5f, 1f, Rnd(0f, .5f), 0f, 1.8f);
            }
        }

        void SpawnBits()
        {
            // take-off: 3 bands of hot dust, 8 coals thrown sideways and down, a few sparks
            for (int i = 0; i < 3; i++)
                bits.Add(Kind.Smoke, i * 25f, 380f, takeOff + new Vector2(Rnd(-5f, 5f), 1f), new Vector2((i - 1) * Rnd(14f, 24f), Rnd(3f, 8f)), 0f, 16f, Rnd(21f, 27f), .3f, 0f, Rnd(-.6f, .6f));
            for (int i = 0; i < 8; i++)
                bits.Add(Kind.Ember, Rnd(0f, 70f), 380f, takeOff + new Vector2(0f, 4f), new Vector2((i % 2 == 0 ? 1f : -1f) * Rnd(22f, 55f), Rnd(-12f, 24f)), -150f, 4.2f, 2.2f, .9f);
            Sparks(0f, takeOff + new Vector2(0f, 6f), 8, 60f, 1.2f, 1.57f);

            // in the air: sparks and embers shed along the arc
            for (int k = 0; k < 16; k++)
            {
                float tk = 110f + k * 17f;
                bits.Add(k % 4 == 0 ? Kind.Ember : Kind.Spark, tk, 280f, LeapAt(tk / pr.LandMs) + new Vector2(Rnd(-3f, 3f), Rnd(-2f, 5f)), new Vector2(Rnd(-14f, 14f), Rnd(-30f, -6f)), -60f, k % 4 == 0 ? 3.8f : 2.4f, .8f, .9f, .2f, 0f, 1.5f);
            }

            // landing: sparks in every direction, embers, rock chips, motes
            Vector2 c = center + new Vector2(0f, 3f);
            Sparks(pr.LandMs, c, 44, 120f, 3.14f, 1.2f, 3.4f);
            for (int i = 0; i < 12; i++)
            {
                float a = Rnd(0f, 6.28f), sp = Rnd(30f, 75f);
                Vector2 v = new Vector2(Mathf.Cos(a) * sp, Mathf.Abs(Mathf.Sin(a)) * sp * .8f + Rnd(30f, 55f));
                bits.Add(i < 7 ? Kind.Ember : Kind.Chip, pr.LandMs + Rnd(0f, 25f), Rnd(450f, 700f), c, v, -180f, Rnd(5f, 7.5f), 3.5f, .95f, 0f, Rnd(-9f, 9f));
            }

            // barrage: a fan of sparks per hit off its slash, an extra shard off the rim from hit 5
            for (int i = 0; i < pr.Small.Length; i++)
            {
                Sparks(pr.Small[i], SlashSpot(i), 9, 75f, 3.14f, 1.57f, 2.8f);
                if (i >= 4) bits.Add(Kind.Ember, pr.Small[i], 380f, G(Rnd(0f, 6.28f), radius * Rnd(.82f, .98f)), new Vector2(Rnd(-8f, 8f), Rnd(26f, 48f)), -40f, 5f, 2f, .85f);
            }

            // 940: a burst of sparks off the surging flames + chips thrown
            for (int i = 0; i < 6; i++) Sparks(pr.EruptionMs, G(i * 1.05f + .3f, radius * Rnd(.4f, .8f)), 7, 90f, 1.2f, 1.57f, 3f);
            for (int i = 0; i < 5; i++)
                bits.Add(Kind.Chip, pr.EruptionMs + Rnd(0f, 40f), Rnd(450f, 600f), G(Rnd(0f, 6.28f), radius * Rnd(.55f, .9f)), new Vector2(Rnd(-18f, 18f), Rnd(50f, 80f)), -170f, Rnd(5f, 7f), 3f, .9f, 0f, Rnd(-8f, 8f));

            // finale: a shower of sparks off the rim, glowing coal chips, ember shards
            for (int i = 0; i < 14; i++) Sparks(pr.FinaleMs, G(i * .45f + Rnd(0f, .3f), radius * Rnd(.5f, .96f)), 8, 110f, 1.4f, 1.57f, 3.4f);
            for (int i = 0; i < 8; i++)
                bits.Add(Kind.Chip, pr.FinaleMs + Rnd(0f, 40f), Rnd(520f, 720f), G(Rnd(0f, 6.28f), radius * Rnd(.75f, .98f)), new Vector2(Rnd(-30f, 30f), Rnd(40f, 85f)), -200f, Rnd(6f, 8f), 4.5f, .95f, 0f, Rnd(-10f, 10f));
            for (int i = 0; i < 10; i++)
                bits.Add(Kind.Ember, pr.FinaleMs + Rnd(0f, 60f), Rnd(520f, 780f), G(Rnd(0f, 6.28f), radius * Rnd(.7f, .96f)), new Vector2(Rnd(-12f, 12f), Rnd(45f, 90f)), -80f, Rnd(6f, 8.5f), 3f, .9f);

            // the flames stand: embers keep rising off them (1100-2100), then ash smoke curls up off the dying crown
            for (int i = 0; i < 40; i++)
                bits.Add(i % 3 == 0 ? Kind.Spark : Kind.Mote, pr.FinaleMs + 100f + Rnd(0f, 950f), Rnd(500f, 800f), G(Rnd(0f, 6.28f), radius * Rnd(.6f, 1f)) + new Vector2(0f, Rnd(2f, 10f)), new Vector2(Rnd(-8f, 8f), Rnd(25f, 48f)), 10f, Rnd(2f, 2.8f), .8f, .85f, Rnd(.3f, .8f), 0f, 1.2f);
            for (int i = 0; i < 10; i++)
                bits.Add(Kind.Smoke, pr.FinaleMs + 800f + Rnd(0f, 450f), 650f, G(i * .63f + Rnd(0f, .4f), radius * Rnd(.7f, .95f)), new Vector2(Rnd(-5f, 5f), Rnd(10f, 18f)), 0f, 12f, Rnd(24f, 34f), .4f, 0f, Rnd(-.5f, .5f));
        }
    }
}
