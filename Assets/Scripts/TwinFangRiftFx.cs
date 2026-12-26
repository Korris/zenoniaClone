using UnityEngine;

namespace ZenoniaProto
{
    /// <summary>
    /// Twin Fang V4 space pieces (shaders Resources/Shaders/TwinFangRift.shader + TwinFangShift.shader), on the skill's own times:
    ///  - gold rift: opens along cut A's diagonal as the blade passes, the painted galaxy shows inside;
    ///  - blue rift: the same along cut B's diagonal, crossing it into the X;
    ///  - shift (step 3): the rifts narrow to glowing seams and the picture behind the X splits into four pieces that slide apart (GrabPass),
    ///    a few space shards hang in the air - a short tense silence;
    ///  - snap (step 4): everything slides back and closes at once (the per-monster X cuts are WarriorTwinFang).
    /// Quads are rebuilt every frame from picture offsets (x = screen right, y = up from the anchor's ground point), so they stand on the
    /// camera plane on the 2.5D / 3D maps (ClericLightFx.PicturePoint) and on the flat view alike. Render only; self-destroys at the end.
    /// </summary>
    public sealed class TwinFangRiftFx : MonoBehaviour
    {
        public struct Cut { public Vector2 From, To; public Color Rim; public float Open0, Open1; }

        static float H { get { return WarriorLightLook.H * MapUnitScale.Current; } }   // follows the hero's drawn size on this map
        static Material riftMat, shiftMat;
        static Texture2D galaxy;
        static Sprite[] shardArt;
        static readonly int PId = Shader.PropertyToID("_P"), RimId = Shader.PropertyToID("_Rim"), Rim2Id = Shader.PropertyToID("_Rim2"),
            KindId = Shader.PropertyToID("_Kind"), SeedId = Shader.PropertyToID("_Seed"), LineAId = Shader.PropertyToID("_LineA"),
            LineBId = Shader.PropertyToID("_LineB"), SId = Shader.PropertyToID("_S"), ColAId = Shader.PropertyToID("_ColA"), ColBId = Shader.PropertyToID("_ColB");

        Vector2 anchor;
        Cut a, b;
        float riftWidth, alpha, start, tA, tB, tShift, tSnap;
        Mesh[] meshes;
        MeshRenderer[] rends;
        MaterialPropertyBlock block;
        SpriteRenderer[] shards;
        Vector2[] shardAt, shardDrift;
        float[] shardSpin, shardScale;

        /// <summary>Starts the pieces. Offsets are picture offsets from `anchor` (the caster's feet).</summary>
        public static TwinFangRiftFx Play(Vector2 anchor, Cut gold, Cut blue, float riftWidth, float hitA, float hitB, float shift, float snap, float dim)
        {
            if (riftMat == null)
            {
                Shader rs = Resources.Load<Shader>("Shaders/TwinFangRift"), ss = Resources.Load<Shader>("Shaders/TwinFangShift");
                if (rs == null) { Debug.LogWarning("[ZenoniaProto] TwinFangRift shader missing"); return null; }
                galaxy = Resources.Load<Texture2D>("Sprites/classes/warrior/fx/twin-fang/galaxy"); // ChatGPT painted, tiles horizontally
                riftMat = new Material(rs) { name = "TwinFangRift" };
                if (galaxy != null) riftMat.SetTexture("_Nebula", galaxy);
                if (ss != null) { shiftMat = new Material(ss) { name = "TwinFangShift" }; if (galaxy != null) shiftMat.SetTexture("_Nebula", galaxy); }
            }
            var go = new GameObject("TwinFangRift");
            var fx = go.AddComponent<TwinFangRiftFx>();
            fx.anchor = anchor; fx.a = gold; fx.b = blue; fx.riftWidth = riftWidth;
            fx.tA = hitA; fx.tB = hitB; fx.tShift = shift; fx.tSnap = snap; fx.alpha = Mathf.Clamp01(dim); fx.start = Time.time;
            fx.Build();
            return fx;
        }

        void Build()
        {
            block = new MaterialPropertyBlock();
            meshes = new Mesh[3];
            rends = new MeshRenderer[3];
            for (int i = 0; i < 3; i++)
            {
                var go = new GameObject(i == 2 ? "Shift" : "Rift" + i, typeof(MeshFilter), typeof(MeshRenderer));
                go.transform.SetParent(transform, false);
                var m = new Mesh { name = "TwinFangQuad" };
                m.MarkDynamic();
                m.vertices = new Vector3[4];
                m.uv = new[] { new Vector2(0, 0), new Vector2(1, 0), new Vector2(1, 1), new Vector2(0, 1) };
                m.triangles = new[] { 0, 2, 1, 0, 3, 2 };
                go.GetComponent<MeshFilter>().sharedMesh = m;
                MeshRenderer r = go.GetComponent<MeshRenderer>();
                r.sharedMaterial = i == 2 ? shiftMat : riftMat;
                // the shift grabs the world (units included) under the rifts; the blue rift over the gold one
                r.sortingOrder = i == 2 ? FeelConfig.FxOrder - 26 : FeelConfig.FxOrder - 22 + i;
                r.enabled = false;
                meshes[i] = m; rends[i] = r;
            }
            BuildShards();
        }

        static float Ease(float t, float t0, float t1) { return Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(t0, t1, t)); }

        void Update()
        {
            float ms = (Time.time - start) * 1000f, sec = Time.time - start;
            if (ms > tSnap + 200f) { Destroy(gameObject); return; }
            // rifts open with each cut, narrow to seams when space shifts, vanish at the snap
            float seam = Mathf.Lerp(1f, 0.08f, Ease(ms, tShift - 30f, tShift + 110f));    // the rifts thin to glowing seams so the slide shows
            float gone = Ease(ms, tSnap - 40f, tSnap + 20f);
            Rift(0, a, Ease(ms, tA - 90f, tA + 10f), Ease(ms, tA - 80f, tA + 40f), seam * (1f - gone), sec, 0.17f);
            Rift(1, b, Ease(ms, tB - 90f, tB + 10f), Ease(ms, tB - 80f, tB + 40f), seam * (1f - gone), sec, 0.61f);
            // space slides apart (fast out, held through the silence with a tiny creep), then snaps back
            float slide = Ease(ms, tShift - 20f, tShift + 140f) * (1f + 0.15f * Ease(ms, tShift + 140f, tSnap - 60f)) * (1f - Ease(ms, tSnap - 60f, tSnap));
            Shift(slide, sec);
            UpdateShards(ms);
        }

        void Rift(int i, Cut c, float reveal, float open, float width, float sec, float seed)
        {
            bool on = reveal > 0.001f && open > 0.001f && width > 0.001f;
            rends[i].enabled = on;
            if (!on) return;
            Vector2 along = c.To - c.From, side = new Vector2(-along.y, along.x).normalized * riftWidth * 0.5f;
            SetQuad(i, c.From - side, c.To - side, c.To + side, c.From + side);
            block.Clear();
            block.SetVector(PId, new Vector4(Mathf.Lerp(c.Open0, c.Open1, open) * width, reveal, alpha, sec));
            block.SetVector(RimId, new Vector4(c.Rim.r, c.Rim.g, c.Rim.b, 1.25f));
            block.SetVector(Rim2Id, new Vector4(1f, 1f, 1f, galaxy != null ? 1f : 0f));
            block.SetFloat(KindId, 0f);
            block.SetFloat(SeedId, seed);
            rends[i].SetPropertyBlock(block);
        }

        /// <summary>The four-piece slide over the X's box (margin round it so the edge fade happens on untouched ground).</summary>
        void Shift(float slide, float sec)
        {
            bool on = shiftMat != null && slide > 0.001f;
            rends[2].enabled = on;
            if (!on) return;
            Vector2 min = Vector2.Min(Vector2.Min(a.From, a.To), Vector2.Min(b.From, b.To)), max = Vector2.Max(Vector2.Max(a.From, a.To), Vector2.Max(b.From, b.To));
            Vector2 pad = (max - min) * 0.18f + Vector2.one * 0.4f * H;
            min -= pad; max += pad;
            Vector2 size = max - min;
            SetQuad(2, min, new Vector2(max.x, min.y), max, new Vector2(min.x, max.y));
            Vector2 a0 = UV(a.From, min, size), a1 = UV(a.To, min, size), b0 = UV(b.From, min, size), b1 = UV(b.To, min, size);
            block.Clear();
            block.SetVector(LineAId, new Vector4(a0.x, a0.y, a1.x, a1.y));
            block.SetVector(LineBId, new Vector4(b0.x, b0.y, b1.x, b1.y));
            block.SetVector(SId, new Vector4(0.075f * slide, 0.01f + 0.022f * slide, alpha, sec));
            block.SetVector(ColAId, new Vector4(a.Rim.r, a.Rim.g, a.Rim.b, 1f));
            block.SetVector(ColBId, new Vector4(b.Rim.r, b.Rim.g, b.Rim.b, 1f));
            rends[2].SetPropertyBlock(block);
        }

        static Vector2 UV(Vector2 p, Vector2 min, Vector2 size) { return new Vector2((p.x - min.x) / size.x, (p.y - min.y) / size.y); }

        // ---- space shards (ChatGPT art Sprites/classes/warrior/fx/twin-fang/space-shards, 4 x 2 cells): a few hang beside the cut lines while
        //      space is shifted (concept panel 3), drifting a little, gone when it snaps shut. None when the art is missing.
        void BuildShards()
        {
            if (shardArt == null)
            {
                Texture2D t = Resources.Load<Texture2D>("Sprites/classes/warrior/fx/twin-fang/space-shards");
                shardArt = new Sprite[t == null ? 0 : 8];
                for (int i = 0; i < shardArt.Length; i++)
                    shardArt[i] = Sprite.Create(t, new Rect((i % 4) * t.width / 4f, t.height - (i / 4 + 1) * t.height / 2f, t.width / 4f, t.height / 2f), new Vector2(0.5f, 0.5f), t.height / 2f / (0.8f * H));
            }
            int n = shardArt.Length == 0 ? 0 : 10;
            shards = new SpriteRenderer[n];
            shardAt = new Vector2[n]; shardDrift = new Vector2[n]; shardSpin = new float[n]; shardScale = new float[n];
            for (int i = 0; i < n; i++)
            {
                var go = new GameObject("Shard" + i);
                go.transform.SetParent(transform, false);
                SpriteRenderer r = go.AddComponent<SpriteRenderer>();
                r.sprite = shardArt[(i * 3) % shardArt.Length];
                r.sortingOrder = FeelConfig.FxOrder - 24;
                r.enabled = false;
                shards[i] = r;
                Cut c = i % 2 == 0 ? a : b;
                shardAt[i] = Vector2.Lerp(c.From, c.To, Random.Range(0.12f, 0.88f)) + Random.insideUnitCircle * 0.35f * H;
                shardDrift[i] = Random.insideUnitCircle * 0.5f * H;
                shardSpin[i] = Random.Range(-40f, 40f);
                shardScale[i] = Random.Range(0.45f, 0.9f);
            }
        }

        void UpdateShards(float ms)
        {
            if (shards == null) return;
            float show = Ease(ms, tShift, tShift + 120f) * (1f - Ease(ms, tSnap - 50f, tSnap + 10f));
            for (int i = 0; i < shards.Length; i++)
            {
                SpriteRenderer r = shards[i];
                r.enabled = show > 0.01f;
                if (!r.enabled) continue;
                float k = Mathf.InverseLerp(tShift, tSnap, ms);
                r.transform.position = World(shardAt[i] + shardDrift[i] * k);
                r.transform.rotation = (ClericLightFx.Deep ? View25D.Tilt : Quaternion.identity) * Quaternion.Euler(0f, 0f, i * 47f + shardSpin[i] * k);
                r.transform.localScale = Vector3.one * shardScale[i];
                r.color = new Color(1f, 1f, 1f, 0.9f * show * alpha);
            }
        }

        /// <summary>Corners (bottom-left, bottom-right, top-right, top-left of the uv) as picture offsets.</summary>
        void SetQuad(int i, Vector2 p0, Vector2 p1, Vector2 p2, Vector2 p3)
        {
            meshes[i].vertices = new Vector3[4] { World(p0), World(p1), World(p2), World(p3) };
            meshes[i].RecalculateBounds();
        }

        Vector3 World(Vector2 off)
        {
            if (!ClericLightFx.Deep) return new Vector3(anchor.x + off.x, anchor.y + off.y, 0f);
            return ClericLightFx.PicturePoint(anchor, off);
        }

        void OnDestroy()
        {
            if (meshes != null) foreach (Mesh m in meshes) if (m != null) Destroy(m);
        }
    }
}
