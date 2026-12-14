using System.Collections.Generic;
using UnityEngine;

namespace ZenoniaProto
{
    /// <summary>Static parts of the Sunshore ambience: swaying plants, shore foam strips, waterfall flipbooks + mist, god rays (see SunshoreAmbience).</summary>
    public sealed partial class SunshoreAmbience
    {
        sealed class Foam { public SpriteRenderer Sr; public Vector2 Base, Normal; public float Period, Phase, Peak; }
        sealed class Fall { public SpriteRenderer Body; public SpriteRenderer[] Mist; public Vector4 Rect; public float Phase; }

        readonly List<Foam> foams = new List<Foam>();
        readonly List<Fall> falls = new List<Fall>();
        Sprite[] fallFrames, mistFrames;
        SpriteRenderer[] rays;
        Material additive;

        /// <summary>Sprite renderer sized to `w` x `h` world units.</summary>
        static void Fit(SpriteRenderer sr, float w, float h)
        {
            Vector2 s = sr.sprite.bounds.size;
            sr.transform.localScale = new Vector3(w / Mathf.Max(0.001f, s.x), h / Mathf.Max(0.001f, s.y), 1f);
        }

        SpriteRenderer Add(string name, Sprite sp, int order, Material mat = null)
        {
            SpriteRenderer sr = ProceduralSprites.Child(transform, name, sp);
            sr.sortingOrder = order;
            if (mat != null) sr.sharedMaterial = mat;
            all.Add(sr);
            return sr;
        }

        Material Additive()
        {
            if (additive != null) return additive;
            Shader s = Resources.Load<Shader>("Shaders/SpriteAdditive");
            if (s == null) return null;
            additive = new Material(s) { name = "Sunshore_Add", hideFlags = HideFlags.DontSave };
            additive.SetFloat("_Intensity", 1f);
            return additive;
        }

        // ---- 1. tree sway -------------------------------------------------------------------------------------------------

        /// <summary>Each ssb* prop sprite of MapScenery becomes a strip mesh with the same art and sorting order, bent by SunshoreSway; the sprite is hidden.
        /// Missing shader: the props stay as plain sprites.</summary>
        void BuildSway(Transform mapRoot)
        {
            Shader s = Resources.Load<Shader>("Shaders/SunshoreSway");
            if (s == null || !s.isSupported) return;
            var mats = new Dictionary<Texture, Material>();
            var meshes = new Dictionary<Vector2, Mesh>();
            foreach (SpriteRenderer sr in mapRoot.GetComponentsInChildren<SpriteRenderer>(true))
            {
                if (sr.sprite == null || !sr.name.StartsWith("ssb", System.StringComparison.Ordinal)) continue;
                Texture tex = sr.sprite.texture;
                Material m;
                if (!mats.TryGetValue(tex, out m)) { m = new Material(s) { name = "SS_Sway_" + sr.name, hideFlags = HideFlags.DontSave, mainTexture = tex }; mats[tex] = m; }
                Vector2 size = sr.sprite.bounds.size;
                Mesh mesh;
                if (!meshes.TryGetValue(size, out mesh)) { mesh = StripMesh(size.x, size.y); meshes[size] = mesh; }
                var go = new GameObject("SS_Sway_" + sr.name);
                go.transform.SetParent(transform, false);
                Vector3 pos = sr.transform.position;
                go.transform.position = new Vector3(pos.x, pos.y, pos.y * SunshoreGroundCover.DepthPerUnit); // equal orders: the lower plant draws in front
                Vector3 sc = sr.transform.lossyScale;                                         // keep any scale / mirror of the source sprite
                bool palm = sr.name.Contains("Palm"), rock = sr.name.Contains("PalmRock");
                // ChatGPT V2.0 P1.1: palm size varies 0.94-1.06 (stable per position, foot fixed); shadows keep the base size (+-6 %, not visible)
                float vary = palm ? 0.94f + 0.12f * Mathf.Repeat(Mathf.Sin(pos.x * 12.9898f + pos.y * 78.233f) * 43758.5453f, 1f) : 1f;
                go.transform.localScale = new Vector3(sc.x * vary, sc.y * vary, 1f);
                go.AddComponent<MeshFilter>().sharedMesh = mesh;
                var mr = go.AddComponent<MeshRenderer>();
                mr.sharedMaterial = m;
                mr.sortingOrder = sr.sortingOrder;
                float deg = palm ? 4f : 6f;                                                   // spec: palms +-3-5 deg, bushes +-4-8 deg
                var mpb = new MaterialPropertyBlock();
                mpb.SetFloat("_Amp", size.y * Mathf.Tan(deg * Mathf.Deg2Rad) * (rock ? 0.65f : 1f) / Mathf.Sign(sc.x)); // object space: a mirrored plant still leans east in a gust
                mpb.SetFloat("_Period", palm ? Random.Range(2.8f, 4.2f) : Random.Range(1.8f, 3.0f));
                mpb.SetFloat("_Phase", Random.value);
                mpb.SetFloat("_Pivot", rock ? 0.38f : palm ? 0.05f : 0f);
                mpb.SetFloat("_Gust", palm ? 1f : 0.6f);                                       // bushes follow the gust a little
                mr.SetPropertyBlock(mpb);
                sr.enabled = false;
            }
        }

        /// <summary>Ambient light pass (ChatGPT depth verdict P2 "one ambient light over the ground and the sprites", 13/12): the beach decor sprites
        /// (ssd* chairs, umbrellas, shells, starfish) move to SpriteFlash, which carries the same UnitGrade as heroes / monsters; the swaying plants
        /// get it in the SunshoreSway shader. Off with the grade (`--beach-harmony off`).</summary>
        void GradeDecor(Transform mapRoot)
        {
            if (!SunshoreHarmony.ActiveFor(map)) return;
            Material flash = FeelMaterials.SpriteFlash;
            if (flash == null) return;
            foreach (SpriteRenderer sr in mapRoot.GetComponentsInChildren<SpriteRenderer>(true))
                if (sr.name.StartsWith("ssd", System.StringComparison.Ordinal)) sr.sharedMaterial = flash;
        }

        /// <summary>Vertical strip `w` x `h` units, foot centred at the origin, 10 rows so the bend is smooth (uv.y 0 foot .. 1 top).</summary>
        internal static Mesh StripMesh(float w, float h, int rows = 10)
        {
            var m = new Mesh { name = "SS_Strip", hideFlags = HideFlags.DontSave };
            var v = new Vector3[(rows + 1) * 2];
            var uv = new Vector2[v.Length];
            var tri = new int[rows * 6];
            for (int r = 0; r <= rows; r++)
            {
                float t = r / (float)rows;
                v[r * 2] = new Vector3(-w * 0.5f, t * h, 0f); v[r * 2 + 1] = new Vector3(w * 0.5f, t * h, 0f);
                uv[r * 2] = new Vector2(0f, t); uv[r * 2 + 1] = new Vector2(1f, t);
                if (r == rows) continue;
                int i = r * 6, a = r * 2;
                tri[i] = a; tri[i + 1] = a + 2; tri[i + 2] = a + 1; tri[i + 3] = a + 1; tri[i + 4] = a + 2; tri[i + 5] = a + 3;
            }
            m.vertices = v; m.uv = uv; m.triangles = tri;
            m.RecalculateBounds();
            m.bounds = new Bounds(m.bounds.center, m.bounds.size + new Vector3(24f, 4f, 0f)); // the sway moves the top outside the rest pose
            return m;
        }

        // ---- 2. shore wash ------------------------------------------------------------------------------------------------

        /// <summary>A foam strip on every other water tile that touches sand, lying along the edge (long side across the sand direction).</summary>
        void BuildFoam()
        {
            if (tiles == null) return;
            var strips = new[] { Load("foam0", new Vector2(0.5f, 0.5f)), Load("foam1", new Vector2(0.5f, 0.5f)), Load("foam2", new Vector2(0.5f, 0.5f)) };
            if (strips[0] == null) return;
            for (int ty = 1; ty < tiles.Height - 3; ty++)
                for (int tx = 1; tx < tiles.Width - 1; tx++)
                {
                    if (Cell(tx, ty) != 'w' || ((tx * 7 + ty * 13) % 2) != 0) continue;
                    Vector2 n = Vector2.zero;                                                      // world direction toward the sand
                    for (int dy = -1; dy <= 1; dy++) for (int dx = -1; dx <= 1; dx++)
                        if ((dx != 0 || dy != 0) && Cell(tx + dx, ty + dy) == 'g') n += new Vector2(dx, -dy);
                    if (n.sqrMagnitude < 0.5f) continue;
                    n.Normalize();
                    int k = (tx * 31 + ty * 17) % 3;
                    SpriteRenderer sr = Add("SS_Foam", strips[k], GameConfig.GroundOrder + 2);
                    Fit(sr, 2.8f * T, 0.75f * T);
                    float ang = Mathf.Atan2(n.y, n.x) * Mathf.Rad2Deg - 90f;                       // strip's up side faces the sand
                    sr.transform.rotation = Quaternion.Euler(0f, 0f, ang);
                    Vector2 b = World(tx + 0.5f, ty + 0.5f) + n * (0.35f * T);
                    sr.transform.position = b;
                    foams.Add(new Foam { Sr = sr, Base = b, Normal = n, Period = Random.Range(2.4f, 3.2f), Phase = Random.value, Peak = Random.Range(0.32f, 0.5f) });
                }
        }

        void TickFoam(float t, Vector2 c, float halfW, float halfH)
        {
            float mx = halfW + 3f * T, my = halfH + 3f * T;
            foreach (Foam f in foams)
            {
                bool near = Mathf.Abs(f.Base.x - c.x) < mx && Mathf.Abs(f.Base.y - c.y) < my;
                f.Sr.enabled = near;
                if (!near) continue;
                float u = (t / f.Period + f.Phase) % 1f;
                float wash = Mathf.Sin(u * Mathf.PI * 2f) * 0.5f + 0.5f;                             // 0 = drawn back, 1 = up the sand
                f.Sr.transform.position = f.Base + f.Normal * ((wash - 0.5f) * 2.2f);              // +-~2 units = 6-12 px of the 64 px tile art
                Color col = Color.white; col.a = f.Peak * (0.45f + 0.55f * wash);
                f.Sr.color = col;
            }
        }

        // ---- 4. waterfalls ------------------------------------------------------------------------------------------------

        void BuildFalls()
        {
            fallFrames = new Sprite[8];
            for (int i = 0; i < 8; i++) fallFrames[i] = Load("fall" + i, new Vector2(0.5f, 1f));
            mistFrames = new Sprite[6];
            for (int i = 0; i < 6; i++) mistFrames[i] = Load("mist" + i, new Vector2(0.5f, 0f));
            if (fallFrames[0] == null) return;
            for (int i = 0; i < Falls.Length; i++)
            {
                Vector4 r = Falls[i];
                SpriteRenderer body = Add("SS_Fall" + i, fallFrames[0], GameConfig.GroundOrder + 3);
                body.transform.position = World((r.x + r.y) * 0.5f, r.z);
                Fit(body, (r.y - r.x) * T, (r.w - r.z) * T);
                body.color = new Color(1f, 1f, 1f, 0.5f);
                var mist = new SpriteRenderer[2];
                for (int k = 0; k < 2 && mistFrames[0] != null; k++)
                {
                    mist[k] = Add("SS_Mist" + i, mistFrames[k], GameConfig.GroundOrder + 6);
                    Fit(mist[k], (r.y - r.x) * T * 1.1f, (r.y - r.x) * T * 0.7f);
                }
                falls.Add(new Fall { Body = body, Mist = mist, Rect = r, Phase = i * 0.37f });
            }
        }

        void TickFalls(float t, float dt)
        {
            foreach (Fall f in falls)
            {
                int frame = (int)((t + f.Phase) * 10f) % 8;                                          // 10 fps, 0.8 s loop (spec 8-12 fps)
                if (fallFrames[frame] != null) f.Body.sprite = fallFrames[frame];
                for (int k = 0; k < f.Mist.Length; k++)
                {
                    SpriteRenderer m = f.Mist[k];
                    if (m == null) continue;
                    float u = ((t + f.Phase) / 1.8f + k * 0.5f) % 1f;                                 // 1.8 s life, rising 8-18 px/s
                    m.sprite = mistFrames[Mathf.Min(5, (int)(u * 6f))];
                    m.transform.position = World((f.Rect.x + f.Rect.y) * 0.5f + (k - 0.5f) * 0.6f, f.Rect.w - 0.6f) + new Vector2(0f, u * 0.9f * T);
                    m.color = new Color(1f, 1f, 1f, 0.24f * Mathf.Sin(u * Mathf.PI));
                }
            }
        }

        // ---- 6. god rays --------------------------------------------------------------------------------------------------

        void BuildRays()
        {
            Material add = Additive();
            if (add == null) return;
            // 13/12/2026 (user: "ánh nắng di chuyển theo nhân vật ... giống cái đèn chiếu"): the rays were placed relative to the camera, so they slid
            // with the hero. Now they sit on a fixed world grid (RayCellW x RayCellH): 3x3 cells around the camera, 2 rays per cell, world-sized.
            rays = new SpriteRenderer[RayCells * RayCells * 2];
            for (int i = 0; i < rays.Length; i++)
            {
                Sprite sp = Load("ray" + (i & 1), new Vector2(0.5f, 0.5f));
                if (sp == null) { rays = null; return; }
                rays[i] = Add("SS_Ray" + i, sp, FeelConfig.FxOrder - 70, add);                      // above units, under combat FX / HP bars
            }
        }

        const int RayCells = 3;
        const float RayCellW = 560f, RayCellH = 720f, RayW = 380f, RayH = 760f;

        /// <summary>Stable 0..1 hash of a world cell, so each cell keeps its own ray offsets and phase.</summary>
        static float CellHash(int gx, int gy, int k)
        {
            uint h = (uint)(gx * 73856093) ^ (uint)(gy * 19349663) ^ (uint)(k * 83492791);
            h ^= h >> 13; h *= 0x5bd1e995; h ^= h >> 15;
            return (h & 0xFFFF) / 65535f;
        }

        void TickRays(float t, Vector2 c, float halfW, float halfH)
        {
            if (rays == null) return;
            int cx = Mathf.FloorToInt(c.x / RayCellW), cy = Mathf.FloorToInt(c.y / RayCellH), n = 0;
            for (int gy = cy - 1; gy <= cy + 1; gy++)
                for (int gx = cx - 1; gx <= cx + 1; gx++)
                    for (int k = 0; k < 2; k++, n++)
                    {
                        SpriteRenderer sr = rays[n];
                        float period = k == 0 ? 14f : 17f, u = t / period + CellHash(gx, gy, k + 4);
                        float drift = Mathf.Sin(u * Mathf.PI * 2f) * 24f;                                 // small sway in place (world units), never follows the camera
                        float x = (gx + 0.2f + 0.6f * CellHash(gx, gy, k)) * RayCellW + drift;
                        float y = (gy + 0.3f + 0.4f * CellHash(gx, gy, k + 2)) * RayCellH;
                        sr.transform.position = new Vector3(x, y, 0f);
                        Fit(sr, RayW * (k == 0 ? 1.15f : 0.95f), RayH);
                        Color col = SunHighlight; col.a = 0.07f + 0.04f * Mathf.Sin(u * Mathf.PI * 2f + 1.1f);   // 0.03-0.11 breathing
                        sr.color = col;
                    }
        }
    }
}
