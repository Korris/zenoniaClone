using System.Collections.Generic;
using UnityEngine;

namespace ZenoniaProto
{
    /// <summary>
    /// Light ambient life of Sweet Citadel (living world plan 2.10 P1, ChatGPT in-game review P1): sugar sparkles twinkling in the air around the camera
    /// (6-12 visible, life 4-7 s, the Beach 1 glint / dot textures, additive and faint) and, over the Candy Rose Garden, petals drifting down with the wind
    /// (1-2 per second, life 3-5 s; art Sprites/fx/sweet-citadel/petal0.. when the art agent delivers it, none before). Pooled sprites, client only,
    /// halved / quartered with the crowd LOD.
    /// </summary>
    public sealed class SweetAmbientLife
    {
        const float T = SweetCitadelAmbience.T;
        const int Pool = 22;
        /// <summary>Map 1: the Candy Rose Garden zone of the layout (tiles: x, y from the top, w, h).</summary>
        public static readonly Rect Map1Garden = new Rect(0f, 55f, 42f, 38f);
        readonly Rect Garden;   // where petals fall
        /// <summary>Map 2 (16/12/2026): the light motes come from SweetCitadel2Atmosphere, so only a few sugar glints, and every mote / petal draws on the
        /// ground layer (never over the hero or a telegraph).</summary>
        public int SparkleCap = 12, AirOrder = FeelConfig.FxOrder - 75;

        sealed class Mote { public SpriteRenderer Sr; public bool Live, Petal; public Vector2 Pos, Vel; public float Age, Life, Peak, Spin; }

        readonly List<Mote> pool = new List<Mote>();
        readonly Sprite[] sparkles, petals;
        float sparkleAcc, petalAcc;

        public SweetAmbientLife(Transform owner, List<Renderer> all, Rect garden)
        {
            Garden = garden;
            var list = new List<Sprite>();
            foreach (string n in new[] { "glint0", "glint1", "star0", "star1", "dot1" })
            {
                Texture2D tex = SpriteSheet.TryLoad("Sprites/fx/sunshore/" + n);
                if (tex != null) list.Add(Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect));
            }
            sparkles = list.ToArray();
            petals = SweetCitadelAmbience.LoadSet("petal", 6);
            if (sparkles.Length == 0 && petals.Length == 0) return;
            var root = new GameObject("SC_Life").transform;
            root.SetParent(owner, false);
            Shader s = Resources.Load<Shader>("Shaders/SpriteAdditive");
            Material add = s != null ? new Material(s) { name = "SC_Sparkle", hideFlags = HideFlags.DontSave } : null;
            if (add != null) add.SetFloat("_Intensity", 1f);
            for (int i = 0; i < Pool; i++)
            {
                SpriteRenderer sr = ProceduralSprites.Child(root, "SC_Mote", sparkles.Length > 0 ? sparkles[0] : petals[0]);
                sr.enabled = false;
                all.Add(sr);
                pool.Add(new Mote { Sr = sr });
            }
            this.add = add;
        }

        readonly Material add;
        Material spriteDefault;

        public void Tick(float t, float dt, Vector2 cam, float halfW, float halfH, float lod)
        {
            if (pool.Count == 0) return;
            int live = 0;
            foreach (Mote m in pool)
            {
                if (!m.Live) continue;
                m.Age += dt;
                float u = m.Age / m.Life;
                if (u >= 1f) { m.Live = false; m.Sr.enabled = false; continue; }
                live++;
                m.Pos += (m.Vel + new Vector2(SharedWindGust.Value * 10f, 0f)) * dt;
                m.Sr.transform.position = new Vector3(m.Pos.x, m.Pos.y, 0f);
                if (m.Petal) m.Sr.transform.rotation = Quaternion.Euler(0f, 0f, m.Spin * m.Age);
                Color c = Color.white; c.a = m.Peak * Mathf.Sin(u * Mathf.PI) * (m.Petal ? 1f : 0.6f + 0.4f * Mathf.Sin(t * 9f + m.Spin));
                m.Sr.color = c;
            }
            // sugar sparkles: ~1.5 per second, up to 12 at once
            sparkleAcc += 1.5f * lod * dt;
            while (sparkleAcc >= 1f && sparkles.Length > 0) { sparkleAcc -= 1f; if (live < SparkleCap) { Spawn(false, cam, halfW, halfH); live++; } }
            // petals over the garden when the view is there
            float cx = cam.x / T, cy = (GameConfig.MapH - cam.y) / T;
            if (petals.Length == 0 || !Garden.Contains(new Vector2(cx, cy))) return;
            petalAcc += 1.5f * lod * dt;
            int petalsLive = 0; foreach (Mote m in pool) if (m.Live && m.Petal) petalsLive++;
            while (petalAcc >= 1f) { petalAcc -= 1f; if (petalsLive++ < 6) Spawn(true, cam, halfW, halfH); }   // capped: the garden is also a farm field (ChatGPT P1)
        }

        void Spawn(bool petal, Vector2 cam, float halfW, float halfH)
        {
            foreach (Mote m in pool)
            {
                if (m.Live) continue;
                m.Live = true; m.Petal = petal; m.Age = 0f;
                m.Life = petal ? Random.Range(3f, 5f) : Random.Range(4f, 7f);
                m.Pos = cam + new Vector2(Random.Range(-halfW, halfW), Random.Range(-halfH * 0.8f, halfH));
                m.Vel = petal ? new Vector2(Random.Range(6f, 14f), Random.Range(-14f, -8f)) : new Vector2(Random.Range(-2f, 2f), Random.Range(1f, 4f));
                m.Peak = petal ? Random.Range(0.75f, 0.95f) : Random.Range(0.18f, 0.35f);
                m.Spin = Random.Range(-90f, 90f);
                m.Sr.sprite = petal ? petals[Random.Range(0, petals.Length)] : sparkles[Random.Range(0, sparkles.Length)];
                Vector2 s = m.Sr.sprite.bounds.size;
                float size = (petal ? Random.Range(0.10f, 0.16f) : Random.Range(0.06f, 0.14f)) * SweetCitadelAmbience.HeroH * MapUnitScale.Current;
                float k = size / Mathf.Max(0.001f, Mathf.Max(s.x, s.y));
                m.Sr.transform.localScale = new Vector3(k, k, 1f);
                m.Sr.transform.rotation = Quaternion.identity;
                if (spriteDefault == null) spriteDefault = m.Sr.sharedMaterial;
                m.Sr.sharedMaterial = petal || add == null ? spriteDefault : add;
                m.Sr.sortingOrder = AirOrder;   // default in the air: over units, under combat FX / HP bars
                m.Sr.enabled = true;
                return;
            }
        }
    }
}
