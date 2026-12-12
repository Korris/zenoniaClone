using UnityEngine;

namespace ZenoniaProto
{
    /// <summary>
    /// Ground decal of Absolute Frost 3D (design E / F; shader Shaders/AbsoluteFrost3DGround, painted atlas ground-atlas.png = ChatGPT atlas A):
    /// a polar-grid mesh lying on the ground in the skill frame (AbsoluteFrost3DSpace), every vertex lifted to the terrain height on a 3D map
    /// (Map3D height field) so the frost follows the relief instead of floating as a flat quad; flat on the 2D / 2.5D maps. Drawn in the ground FX
    /// band (UltimateFx.GroundFxOrder: under every unit). Timeline (host ms, t1 / t2 = hit 1 / hit 2 AtMs, everything scaled from the design's
    /// 500 / 800): magic circle 0 -> t2 + 250, frost layer 0.8 H at 180 -> full at t1 -> fades to 0 at the end, cracks from t1, shockwaves
    /// t1 - 80 .. t1 + 60 and t2 .. t2 + 180, cold light pool keyed like the design's point light (0.8 on hit 1, 2.2 on hit 2), cyan flicker
    /// over t2 - 150 .. t2 - 60 (anticipation).
    /// </summary>
    public sealed class AbsoluteFrost3DGround : MonoBehaviour
    {
        const int Rings = 10, Segs = 40;
        static Material material;
        static bool tried;
        static MaterialPropertyBlock block;
        static int frostId, frostAId, circleAId, circleRotId, circleScaleId, crackRId, crackAId, lightId, shockId, pulseId, fadeId, discId;

        ClericLightFx host;
        MeshRenderer r;
        Mesh mesh;
        float t1, t2, end, light = 1f;

        public static bool Ready { get { return Material != null; } }

        static Material Material
        {
            get
            {
                if (tried) return material;
                tried = true;
                Shader sh = Resources.Load<Shader>("Shaders/AbsoluteFrost3DGround");
                Texture2D tex = Resources.Load<Texture2D>(WizardAbsoluteFrost3DFx.Folder + "ground-atlas");
                if (sh == null || !sh.isSupported || tex == null) { Debug.LogWarning("[ZenoniaProto] Absolute Frost 3D: ground shader / atlas missing"); return null; }
                tex.wrapMode = TextureWrapMode.Clamp;
                material = new Material(sh) { name = "AF3D_Ground" };
                material.SetTexture("_MainTex", tex);
                block = new MaterialPropertyBlock();
                frostId = Shader.PropertyToID("_Frost"); frostAId = Shader.PropertyToID("_FrostA"); circleAId = Shader.PropertyToID("_CircleA");
                circleRotId = Shader.PropertyToID("_CircleRot"); circleScaleId = Shader.PropertyToID("_CircleScale"); crackRId = Shader.PropertyToID("_CrackR");
                crackAId = Shader.PropertyToID("_CrackA"); lightId = Shader.PropertyToID("_Light"); shockId = Shader.PropertyToID("_Shock");
                pulseId = Shader.PropertyToID("_Pulse"); fadeId = Shader.PropertyToID("_Fade"); discId = Shader.PropertyToID("_Disc");
                return material;
            }
        }

        /// <summary>The decal of radius `radius` (units) on the skill frame `frame` anchored at the world ground point `feet`.</summary>
        public static AbsoluteFrost3DGround Spawn(ClericLightFx host, Transform frame, Vector2 feet, float radius, float t1, float t2, float end, bool lightOn)
        {
            if (!Ready || host == null) return null;
            var go = new GameObject("AF3D_Ground");
            go.transform.SetParent(frame, false);
            var g = go.AddComponent<AbsoluteFrost3DGround>();
            g.mesh = BuildMesh(feet, radius * 1.04f);
            go.AddComponent<MeshFilter>().sharedMesh = g.mesh;
            g.r = go.AddComponent<MeshRenderer>();
            g.r.sharedMaterial = Material;
            g.r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            g.r.receiveShadows = false;
            g.r.enabled = false;
            g.host = host; g.t1 = t1; g.t2 = t2; g.end = end; g.light = lightOn ? 1f : 0.35f; // no "light" for crowd LOD: a dim pool only
            return g;
        }

        /// <summary>Polar grid in the frame (x right, y north, z = -height): the terrain height under each vertex on a 3D map, + a small lift.</summary>
        static Mesh BuildMesh(Vector2 feet, float radius)
        {
            var v = new Vector3[1 + Rings * Segs];
            var uv = new Vector2[v.Length];
            var tri = new int[(Segs + (Rings - 1) * Segs * 2) * 3];
            bool terrain = Map3D.Active;
            float h0 = terrain ? AbsoluteFrost3DSpace.GroundHeight(feet) : 0f;
            v[0] = new Vector3(0f, 0f, terrain ? -(h0 + 0.4f) : 0f); uv[0] = new Vector2(0f, 0f);
            for (int ring = 1; ring <= Rings; ring++)
                for (int s = 0; s < Segs; s++)
                {
                    float a = s * Mathf.PI * 2f / Segs, rr = radius * ring / Rings;
                    float x = Mathf.Cos(a) * rr, y = Mathf.Sin(a) * rr;
                    float h = terrain ? AbsoluteFrost3DSpace.GroundHeight(feet + new Vector2(x, y)) + 0.4f : 0f;
                    int i = 1 + (ring - 1) * Segs + s;
                    v[i] = new Vector3(x, y, -h);
                    uv[i] = new Vector2(x / radius, y / radius) * 1.04f;
                }
            int k = 0;
            for (int s = 0; s < Segs; s++) { tri[k++] = 0; tri[k++] = 1 + (s + 1) % Segs; tri[k++] = 1 + s; }
            for (int ring = 1; ring < Rings; ring++)
                for (int s = 0; s < Segs; s++)
                {
                    int a = 1 + (ring - 1) * Segs + s, b = 1 + (ring - 1) * Segs + (s + 1) % Segs, c = a + Segs, d = b + Segs;
                    tri[k++] = a; tri[k++] = b; tri[k++] = c; tri[k++] = b; tri[k++] = d; tri[k++] = c;
                }
            var m = new Mesh { name = "AF3D_GroundGrid", vertices = v, uv = uv, triangles = tri };
            m.RecalculateBounds();
            return m;
        }

        static float Key(float t, float[] k)
        {
            if (t <= k[0]) return k[1];
            for (int i = 2; i < k.Length; i += 2)
                if (t <= k[i]) return Mathf.Lerp(k[i - 1], k[i + 1], (t - k[i - 2]) / Mathf.Max(1f, k[i] - k[i - 2]));
            return k[k.Length - 1];
        }

        void LateUpdate()
        {
            if (host == null) return;
            float age = host.AgeMs;
            bool on = age < end && FeelConfig.FxOn;
            r.enabled = on;
            if (!on) return;
            r.sortingOrder = UltimateFx.GroundFxOrder + 3;
            float s1 = t1 / 500f, d2 = t2 - t1;              // the design's 500 / 800 ms, kept on the real AtMs
            float frostR = Key(age, new[] { 180f * s1, 0.17f, t1, 1f, end, 1f });
            float frostA = 0.22f * Key(age, new[] { 0f, 0f, 180f * s1, 0.15f, t1, 0.55f, t2, 0.65f, t2 + 850f, 0.5f, end - 300f, 0.2f, end, 0f }); // review r2/r3: peak 0.42 (0.48 still a flat bright patch on snow)
            float circleA = Key(age, new[] { 0f, 0f, 180f * s1, 0.5f, t2 - 60f, 0.3f, t2, 0.15f, t2 + 100f, 0f }); // review r2: must not compete with the spikes
            float circleS = Key(age, new[] { 0f, 0.6f, 180f * s1, 1f, t1, 0.97f, t1 + 60f, 1.02f, t2, 1f });
            float crackR = Key(age, new[] { t1, 0f, t1 + 120f, 0.75f, t2 - 60f, 0.85f, t2, 1f });
            float crackA = Key(age, new[] { t1 - 1f, 0f, t1, 0.28f, end - 300f, 0.24f, end, 0f });   // V6: thin radial crack light 0.18-0.28, no opaque ice patch
            float lightK = Key(age, new[] { 0f, 0f, 180f * s1, 0.2f, 420f * s1, 0.4f, t1, 0.8f, t1 + 100f, 0.3f, t2 - 60f, 0.5f, t2, 1.4f, t2 + 60f, 0.9f, t2 + 180f, 0.4f, t2 + 850f, 0.2f, end - 300f, 0f });
            float sh1 = (age - (t1 - 80f)) / 140f, sh2 = (age - t2) / 200f;                       // V5: 0.6 -> 4.8 H over 800-1000, alpha 0.7 -> 0
            Vector4 shock = new Vector4(sh1 >= 0f && sh1 < 1f ? Mathf.Lerp(0.06f, 1f, 1f - (1f - sh1) * (1f - sh1)) : -1f, sh1 >= 0f && sh1 < 1f ? 0.8f * (1f - sh1) : 0f,
                                        sh2 >= 0f && sh2 < 1f ? Mathf.Lerp(0.125f, 1f, 1f - (1f - sh2) * (1f - sh2)) : -1f, sh2 >= 0f && sh2 < 1f ? 0.38f * (1f - sh2) : 0f);   // V6 ring 0.28-0.40
            float pulse = age > t2 - 150f && age < t2 - 60f ? 0.5f + 0.5f * Mathf.Sin(age * 0.09f) : 0f;
            float lod = host.Lod == FxTier.Own ? 1f : host.Lod == FxTier.Near ? 0.8f : 0.55f;
            r.GetPropertyBlock(block);
            block.SetFloat(frostId, frostR * 1.05f);
            block.SetFloat(frostAId, frostA);                          // V6: decal total <= 0.40, the frozen patch only a hint (0.14)
            block.SetFloat(circleAId, circleA * lod);
            block.SetFloat(circleRotId, age * 0.0006f);
            block.SetFloat(circleScaleId, circleS);
            block.SetFloat(crackRId, crackR);
            block.SetFloat(crackAId, crackA);
            block.SetFloat(lightId, lightK * light);
            block.SetVector(shockId, shock);
            block.SetFloat(pulseId, pulse * lod);
            block.SetFloat(fadeId, 1f);
            float discA = Key(age, new[] { t2 - 150f, 0f, t2, 0.3f, t2 + 900f, 0.26f, end - 200f, 0f });          // V7 blue light area
            float rimA = Key(age, new[] { t2 - 20f, 0f, t2, 0.8f, t2 + 100f, 0.62f, t2 + 900f, 0.55f, end - 200f, 0f });   // V7.1: 0.55-0.65 after +100            // V7 bright rim
            block.SetVector(discId, new Vector4(discA * lod, rimA * lod, 0f, 0f));
            r.SetPropertyBlock(block);
        }

        void OnDestroy() { if (mesh != null) Destroy(mesh); }
    }
}
