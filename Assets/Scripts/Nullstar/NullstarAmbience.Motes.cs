using UnityEngine;

namespace ZenoniaProto
{
    /// <summary>
    /// Ash and abyss-breath motes of the Nullstar Wastes ambience as a small pool of SpriteRenderers moved by hand (06/12/2026): the first builds used
    /// ParticleSystems (WantedFxParticles) at a near-ground sorting order and nothing ever showed although particleCount climbed, while plain SpriteRenderers
    /// at the same orders (crater swirl) drew fine. A pool of ~60 sprites is as cheap and draws under every unit like the rest of the ground FX.
    /// </summary>
    public sealed partial class NullstarAmbience
    {
        struct Mote
        {
            public SpriteRenderer Sr;
            public Vector2 Pos, Vel;
            public float Age, Life, Size, Alpha, Grow, Phase;
            public Color Col;
            public bool Live;
        }

        Mote[] ashMotes, breathMotes;

        Mote[] Pool(string name, Sprite sp, Shader s, int order, int n)
        {
            var m = new Material(s) { name = name, hideFlags = HideFlags.DontSave };
            var pool = new Mote[n];
            for (int i = 0; i < n; i++)
            {
                SpriteRenderer sr = ProceduralSprites.Child(transform, name + i, sp);
                sr.sharedMaterial = m;
                sr.sortingOrder = order;
                sr.enabled = false;
                pool[i].Sr = sr;
            }
            return pool;
        }

        static void Spawn(Mote[] pool, Vector2 pos, Vector2 vel, float size, Color col, float life, float grow)
        {
            for (int i = 0; i < pool.Length; i++)
            {
                if (pool[i].Live) continue;
                pool[i].Live = true; pool[i].Pos = pos; pool[i].Vel = vel; pool[i].Size = size; pool[i].Col = col; pool[i].Alpha = col.a;
                pool[i].Life = life; pool[i].Age = 0f; pool[i].Grow = grow; pool[i].Phase = Random.value * 6.28f;
                pool[i].Sr.enabled = true;
                return;
            }
        }

        /// <summary>Moves every live mote; alpha fades in over the first 15 % and out over the last 40 % of its life; `wobble` = sideways sway (world units).</summary>
        static void TickMotes(Mote[] pool, float dt, float wobble)
        {
            if (pool == null) return;
            for (int i = 0; i < pool.Length; i++)
            {
                if (!pool[i].Live) continue;
                pool[i].Age += dt;
                float u = pool[i].Age / pool[i].Life;
                if (u >= 1f) { pool[i].Live = false; pool[i].Sr.enabled = false; continue; }
                pool[i].Pos += pool[i].Vel * dt;
                float sway = wobble * Mathf.Sin(pool[i].Age * 1.3f + pool[i].Phase);
                float env = Mathf.Min(Mathf.Clamp01(u / 0.15f), Mathf.Clamp01((1f - u) / 0.4f));
                Color c = pool[i].Col; c.a = pool[i].Alpha * env;
                pool[i].Sr.color = c;
                float sz = pool[i].Size * Mathf.Lerp(1f - pool[i].Grow * 0.3f, 1f + pool[i].Grow * 0.3f, u);
                pool[i].Sr.transform.position = new Vector3(pool[i].Pos.x + sway, pool[i].Pos.y, 0f);
                pool[i].Sr.transform.localScale = new Vector3(sz, sz, 1f);
            }
        }

        static int LiveCount(Mote[] pool)
        {
            int n = 0;
            if (pool != null) for (int i = 0; i < pool.Length; i++) if (pool[i].Live) n++;
            return n;
        }
    }
}
