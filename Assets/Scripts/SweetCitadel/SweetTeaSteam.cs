using System.Collections.Generic;
using UnityEngine;

namespace ZenoniaProto
{
    /// <summary>
    /// Steam over the giant teapot and two cups of the Mad Tea Plaza (living world plan 2.6, P0): a pool of alpha-blended sprites (steam0..3, cream #FFF0DF),
    /// not additive (no magic look). Teapot: 3-5 puffs/s with a stronger breath every 7-10 s, life 2.2-3.2 s, size 0.12-0.20 H growing to 0.30-0.50 H,
    /// rising 0.25-0.40 H/s, on-screen alpha peak ~0.22-0.32 (texture alpha x Peak), drifting 0.1-0.2 H east (more in a gust); cups ~0.5-1.5 puffs/s at a smaller size (SweetEmitter.Size).
    /// Each puff sorts with what it rises from (SweetEmitter.SortY: the tea table line) + 6, so it draws over the teapot and under a hero standing south of
    /// the table. Pool sprites (not ParticleSystem: Nullstar 06/12 particles did not show). Emits only near the camera.
    /// </summary>
    public sealed class SweetTeaSteam
    {
        const float H = SweetCitadelAmbience.HeroH;
        const int Pool = 40;
        static readonly Color Cream = new Color(1f, 0xFA / 255f, 0xF4 / 255f, 1f);   // a whiter cream than #FFF0DF: on the cream floor #FFF0DF had no contrast at all (in-game 14/12)

        sealed class Puff
        {
            public SpriteRenderer Sr; public bool Live;
            public Vector2 Origin; public float Age, Life, Size0, Size1, Rise, Drift, Peak, Spin;
        }

        readonly SweetEmitter[] emitters;
        readonly float[] acc;
        readonly float[] breathAt;
        readonly Sprite[] sprites;
        readonly List<Puff> pool = new List<Puff>();

        public SweetTeaSteam(Transform owner, SweetEmitter[] emitters, List<Renderer> all)
        {
            this.emitters = emitters ?? new SweetEmitter[0];
            acc = new float[this.emitters.Length];
            breathAt = new float[this.emitters.Length];
            for (int i = 0; i < breathAt.Length; i++) breathAt[i] = Random.Range(7f, 10f);
            sprites = SweetCitadelAmbience.LoadSet("steam", 4);
            if (sprites.Length == 0 || this.emitters.Length == 0) return;
            var root = new GameObject("SC_Steam").transform;
            root.SetParent(owner, false);
            for (int i = 0; i < Pool; i++)
            {
                SpriteRenderer sr = ProceduralSprites.Child(root, "SC_Steam", sprites[0]);
                sr.enabled = false;
                all.Add(sr);
                pool.Add(new Puff { Sr = sr });
            }
        }

        /// <summary>Diagnostics line: sprites, emitters, pool, live puffs.</summary>
        public string Describe()
        {
            int live = 0; foreach (Puff p in pool) if (p.Live) live++;
            return "sprites " + sprites.Length + " emitters " + emitters.Length + " pool " + pool.Count + " live " + live;
        }

        public void Tick(float t, float dt, Vector2 cam, float halfW, float halfH, float lod)
        {
            if (pool.Count == 0) return;
            for (int i = 0; i < emitters.Length; i++)
            {
                SweetEmitter e = emitters[i];
                Vector2 at = SweetCitadelAmbience.World(e.X, e.Y);
                if (Mathf.Abs(at.x - cam.x) > halfW + 4f * H || Mathf.Abs(at.y - cam.y) > halfH + 4f * H) continue;
                breathAt[i] -= dt;
                float breath = breathAt[i] < 0f ? 1f : 0f;                     // a stronger puff-out for 1.2 s every 7-10 s
                if (breathAt[i] < -1.2f) breathAt[i] = Random.Range(7f, 10f);
                acc[i] += e.Rate * (1f + 0.8f * breath) * Mathf.Max(0.3f, lod) * dt;
                while (acc[i] >= 1f) { acc[i] -= 1f; Emit(e, at, breath); }
            }
            float wind = SharedWindGust.Value;
            foreach (Puff p in pool)
            {
                if (!p.Live) continue;
                p.Age += dt;
                float u = p.Age / p.Life;
                if (u >= 1f) { p.Live = false; p.Sr.enabled = false; continue; }
                float x = p.Drift * (u * u) + wind * 0.15f * H * u;             // the curl leans east as it rises, more in a gust
                float y = p.Rise * p.Age;
                p.Sr.transform.position = new Vector3(p.Origin.x + x, p.Origin.y + y, 0f);
                float size = Mathf.Lerp(p.Size0, p.Size1, Mathf.Sqrt(u));
                Vector2 s = p.Sr.sprite.bounds.size;
                float sc = size / Mathf.Max(0.001f, s.y);
                p.Sr.transform.localScale = new Vector3(sc, sc, 1f);
                p.Sr.transform.rotation = Quaternion.Euler(0f, 0f, p.Spin * u);
                Color c = Cream; c.a = p.Peak * Mathf.Clamp01(u / 0.2f) * (1f - Mathf.SmoothStep(0.45f, 1f, u));   // fade in, thin out
                p.Sr.color = c;
            }
        }

        void Emit(SweetEmitter e, Vector2 at, float breath)
        {
            foreach (Puff p in pool)
            {
                if (p.Live) continue;
                float k = (e.Size > 0f ? e.Size : 1f) * MapUnitScale.Current;   // H as drawn (units x1.5 on the Vivid maps)
                p.Live = true; p.Age = 0f; p.Life = Random.Range(2.2f, 3.2f);
                p.Origin = at + new Vector2(Random.Range(-0.03f, 0.03f) * H * k, 0f);
                p.Size0 = Random.Range(0.16f, 0.24f) * H * k; p.Size1 = Random.Range(0.40f, 0.60f) * H * k * (1f + 0.2f * breath);
                p.Rise = Random.Range(0.25f, 0.40f) * H * Mathf.Lerp(1f, k, 0.5f);
                p.Drift = Random.Range(0.1f, 0.2f) * H * k;
                p.Peak = Random.Range(0.9f, 1f);   // x the wisp texture's own soft alpha; 0.22-0.32 (14/12 build 1) and 0.55-0.75 (build 2) were both invisible on the cream biscuit floor
                p.Spin = Random.Range(-25f, 25f);
                p.Sr.sprite = sprites[Random.Range(0, sprites.Length)];
                p.Sr.flipX = Random.value < 0.5f;
                p.Sr.sortingOrder = e.SortY > 0f ? GameConfig.OrderBase(GameConfig.MapH - e.SortY * GameConfig.TileUnits) + 6 : FeelConfig.FxOrder - 80;
                p.Sr.enabled = true;
                return;
            }
        }
    }
}
