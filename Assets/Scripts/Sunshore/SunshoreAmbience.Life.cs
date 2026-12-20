using System.Collections.Generic;
using UnityEngine;

namespace ZenoniaProto
{
    /// <summary>Moving parts of the Sunshore ambience: water sparkles, golden motes, bird shadows (see SunshoreAmbience).</summary>
    public sealed partial class SunshoreAmbience
    {
        sealed class Glint { public SpriteRenderer Sr; public float Age, Life, Peak, Size; public Vector2 Vel; public bool Mote; }
        sealed class Bird { public SpriteRenderer[] Sr; public Vector2 From, To; public Vector2[] Offset; public float Age, Life, Peak, Size; public bool Flock; }

        const int SparkleMax = 34, MoteMax = 22, AnimeMotes = 40;       // spec: 18-40 sparkles, 25-60 motes per screen (motes kept at the low end: subtle)
        readonly List<Glint> glints = new List<Glint>();
        readonly List<Bird> birds = new List<Bird>();
        Sprite[] sparkleArt, moteArt, birdArt;
        Sprite flockArt;
        float nextSingle = 3f, nextFlock = 9f;

        void BuildPools()
        {
            Material add = Additive();
            var sp = new List<Sprite>();
            foreach (string n in new[] { "dot0", "dot1", "dot2", "star0", "star1", "star2", "streak0", "streak1", "glint0", "glint1", "glint2" })
            { Sprite s = Load(n, new Vector2(0.5f, 0.5f)); if (s != null) sp.Add(s); }
            sparkleArt = sp.ToArray();
            moteArt = new[] { Load("dot1", new Vector2(0.5f, 0.5f)), Load("dot3", new Vector2(0.5f, 0.5f)), Load("bokeh0", new Vector2(0.5f, 0.5f)) };
            birdArt = new[] { Load("bird0", new Vector2(0.5f, 0.5f)), Load("bird1", new Vector2(0.5f, 0.5f)), Load("bird2", new Vector2(0.5f, 0.5f)) };
            flockArt = Load("flock", new Vector2(0.5f, 0.5f));
            if (add == null || sparkleArt.Length == 0) return;
            for (int i = 0; i < SparkleMax + AnimeMotes; i++)
            {
                SpriteRenderer sr = Add("SS_Glint", sparkleArt[0], i < SparkleMax ? GameConfig.GroundOrder + 4 : FeelConfig.FxOrder - 72, add);
                sr.enabled = false;
                glints.Add(new Glint { Sr = sr, Age = 1f, Life = 0f, Mote = i >= SparkleMax });
            }
        }

        void TickPools(float t, float dt, Vector2 c, float halfW, float halfH, float lod)
        {
            int sparkles = 0, motes = 0;
            int maxMotes = VisualPresetManager.AnimeLight ? AnimeMotes : MoteMax;
            for (int i = 0; i < glints.Count; i++)
            {
                Glint g = glints[i];
                if (i >= SparkleMax + maxMotes)
                {
                    g.Sr.enabled = false;
                    g.Life = 0f;
                    continue;
                }
                g.Age += dt;
                if (g.Age < g.Life)
                {
                    float u = g.Age / g.Life;
                    Vector2 drift = g.Vel;
                    if (g.Mote && VisualPresetManager.AnimeLight) drift.x += VisualPresetManager.Wind * 3f;
                    g.Sr.transform.position += (Vector3)(drift * dt);
                    Color col = g.Mote ? SunHighlight : Color.white;
                    col.a = g.Peak * Mathf.Sin(u * Mathf.PI);
                    if (g.Mote && VisualPresetManager.AnimeLight)
                        col.a *= Mathf.Lerp(.76f, 2.25f, VisualPresetManager.Sunlight(g.Sr.transform.position, Time.time));
                    g.Sr.color = col;
                    if (g.Mote) motes++; else sparkles++;
                    continue;
                }
                g.Sr.enabled = false;
                if (g.Mote ? motes >= maxMotes * lod : sparkles >= SparkleMax * lod) continue;
                if (g.Mote) SpawnMote(g, c, halfW, halfH); else SpawnSparkle(g, c, halfW, halfH);
            }
        }

        /// <summary>A glint on a random open-water tile in view (tries a few times; none when the view has no water).</summary>
        void SpawnSparkle(Glint g, Vector2 c, float halfW, float halfH)
        {
            for (int tries = 0; tries < 6; tries++)
            {
                Vector2 p = c + new Vector2(Random.Range(-halfW, halfW), Random.Range(-halfH, halfH));
                int tx = Mathf.FloorToInt(p.x / T), ty = Mathf.FloorToInt((GameConfig.MapH - p.y) / T);
                if (Cell(tx, ty) != 'w' || Cell(tx + 1, ty) != 'w' || Cell(tx - 1, ty) != 'w') continue;       // open water, not the shore line
                g.Sr.sprite = sparkleArt[Random.Range(0, sparkleArt.Length)];
                g.Sr.transform.position = p;
                float s = Random.Range(0.35f, 0.8f) * T;
                Fit(g.Sr, s * g.Sr.sprite.bounds.size.x / Mathf.Max(0.01f, g.Sr.sprite.bounds.size.y), s);
                g.Life = Random.Range(0.6f, 1.8f); g.Age = 0f; g.Peak = Random.Range(0.18f, 0.42f);
                g.Vel = new Vector2(Random.Range(-2f, 2f), Random.Range(-0.5f, 0.5f));
                g.Sr.enabled = true;
                return;
            }
        }

        /// <summary>A golden mote floating anywhere in view, drifting slowly up-right (spec layer 10, kept sparse and faint).</summary>
        void SpawnMote(Glint g, Vector2 c, float halfW, float halfH)
        {
            Sprite s = moteArt[Random.Range(0, moteArt.Length)];
            if (s == null) return;
            g.Sr.sprite = s;
            g.Sr.transform.position = c + new Vector2(Random.Range(-halfW, halfW), Random.Range(-halfH, halfH));
            float size = (s.name.StartsWith("bokeh") ? Random.Range(0.8f, 1.4f) : Random.Range(0.15f, 0.35f)) * T;
            Fit(g.Sr, size, size * s.bounds.size.y / Mathf.Max(0.01f, s.bounds.size.x));
            if (VisualPresetManager.AnimeLight)
            {
                size = (s == moteArt[0] ? .13f : s == moteArt[1] ? .26f : .92f) * T * Random.Range(.8f, 1.2f);
                Fit(g.Sr, size, size * s.bounds.size.y / Mathf.Max(.01f, s.bounds.size.x));
            }
            g.Life = Random.Range(3f, 8f); g.Age = 0f; g.Peak = s.name.StartsWith("bokeh") ? Random.Range(0.05f, 0.12f) : Random.Range(0.10f, 0.30f);
            g.Vel = new Vector2(Random.Range(1f, 4f), Random.Range(0.5f, 2.5f));
            g.Sr.enabled = true;
        }

        // ---- 5. bird shadows ----------------------------------------------------------------------------------------------

        void TickBirds(float t, float dt, Vector2 c, float halfW, float halfH)
        {
            nextSingle -= dt; nextFlock -= dt;
            if (nextSingle <= 0f) { nextSingle = Random.Range(5f, 9f); LaunchBird(false, c, halfW, halfH); }     // a gull group (3-5 birds)
            if (nextFlock <= 0f) { nextFlock = Random.Range(12f, 20f); LaunchBird(true, c, halfW, halfH); }
            for (int i = birds.Count - 1; i >= 0; i--)
            {
                Bird b = birds[i];
                b.Age += dt;
                float u = b.Age / b.Life;
                if (u >= 1f) { foreach (SpriteRenderer sr in b.Sr) { all.Remove(sr); Destroy(sr.gameObject); } birds.RemoveAt(i); continue; }
                Vector2 p = Vector2.Lerp(b.From, b.To, u);
                float fade = Mathf.Clamp01(Mathf.Min(u, 1f - u) * 6f);
                for (int k = 0; k < b.Sr.Length; k++)
                {
                    SpriteRenderer sr = b.Sr[k];
                    if (!b.Flock && birdArt[0] != null) sr.sprite = birdArt[(int)((b.Age * 5f) + k) % 3];       // wing beat 5 poses / s
                    sr.transform.position = p + b.Offset[k] + new Vector2(0f, Mathf.Sin((b.Age + k) * 3.1f) * 1.2f);
                    Color col = BirdShade; col.a = b.Peak * fade;
                    sr.color = col;
                }
            }
        }

        /// <summary>A gull (or a flock) shadow crossing the view on a random diagonal: single 2.2-3.6 s, flock 3-5 s (spec layers 12-13).</summary>
        void LaunchBird(bool flock, Vector2 c, float halfW, float halfH)
        {
            Sprite art = flock ? flockArt : birdArt[0];
            if (art == null) return;
            float ang = Random.Range(-35f, 35f) * Mathf.Deg2Rad + (Random.value < 0.5f ? 0f : Mathf.PI);
            Vector2 dir = new Vector2(Mathf.Cos(ang), Mathf.Sin(ang));
            Vector2 mid = c + new Vector2(Random.Range(-halfW, halfW) * 0.5f, Random.Range(-halfH, halfH) * 0.6f);
            float reach = halfW + 4f * T;
            // 13/12/2026 (user: "chim bay qua lại lẻ quá"): a lone gull darting across in ~3 s read as stray. Gulls now travel in loose groups of 3-5
            // (V-ish formation, each bird its own wing phase) and glide slower (4.5-6.5 s); the big flock shadow keeps its own art.
            var b = new Bird { From = mid - dir * reach, To = mid + dir * reach, Life = flock ? Random.Range(4f, 6f) : Random.Range(4.5f, 6.5f), Peak = flock ? Random.Range(0.08f, 0.14f) : Random.Range(0.09f, 0.15f), Flock = flock };
            int n = flock ? 1 : Random.Range(3, 6);
            b.Sr = new SpriteRenderer[n]; b.Offset = new Vector2[n];
            Vector2 side = new Vector2(-dir.y, dir.x);
            for (int k = 0; k < n; k++)
            {
                SpriteRenderer sr = Add("SS_Bird", art, FeelConfig.FxOrder - 75);                   // over the ground, the props and the units (a shadow falls on them too)
                float w = (flock ? 7f : Random.Range(1.8f, 2.4f)) * T;
                Fit(sr, w, w * art.bounds.size.y / art.bounds.size.x);
                sr.flipX = dir.x < 0f;
                sr.transform.rotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(dir.y, Mathf.Abs(dir.x)) * Mathf.Rad2Deg * (dir.x < 0f ? -1f : 1f) * 0.5f);
                int row = (k + 1) / 2, sgn = (k & 1) == 0 ? 1 : -1;                                  // leader, then pairs trailing on both wings
                b.Sr[k] = sr;
                b.Offset[k] = k == 0 ? Vector2.zero : (-dir * row * 1.8f + side * sgn * row * 1.5f + Random.insideUnitCircle * 0.5f) * T;
            }
            birds.Add(b);
            SunshoreBirdCalls.BirdsCrossing(flock);                                                 // the crossing birds call (19/12/2026)
        }
    }
}
