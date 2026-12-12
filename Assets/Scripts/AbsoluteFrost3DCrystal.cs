using System.Collections.Generic;
using UnityEngine;

namespace ZenoniaProto
{
    /// <summary>
    /// One cluster of real 3D ice spikes of Absolute Frost 3D (mesh AbsoluteFrost3DSpikeMesh, shader Shaders/AbsoluteFrost3DCrystal), placed in the
    /// skill's ground frame (AbsoluteFrost3DSpace) and sorted with the sprites at its foot (GameConfig.OrderBase + 3, like a monster body: a
    /// cluster north of a monster draws behind it, south in front). Driven by its ClericLightFx host clock (design B / C):
    ///  - growth: shader keyframes, every spike from its foot, peak EXACTLY at `peakMs` (hit 2 AtMs);
    ///  - blue + white ice material (10/12 ice pass): emission only 0.08 -> 0.7 at the peak -> 0.12; near-white Fresnel 0.18 -> 0.35 -> 0.22;
    ///    white glint band sweeps up over +0 .. +160 (and every ~700 ms per cluster while the field holds);
    ///  - collapse: the early-break spikes dissolve over `breakMs` (with the shard burst), the rest tip -> foot over `dissolveMs`.
    /// Crowd LOD: emission / Fresnel scaled for allies / strangers (host tier).
    /// </summary>
    public sealed class AbsoluteFrost3DCrystal : MonoBehaviour
    {
        static Material material;
        static bool tried;
        static Texture2D veins;
        static MaterialPropertyBlock block;
        static int tId, dissolveId, breakId, emisId, fresId, glintId, viewId, camId, keyId, refractId, alphaId, edgeId;

        ClericLightFx host;
        MeshRenderer r;
        Mesh mesh;
        float peak, break0, break1, dis0, dis1, refract, glintPhase;
        int order;

        public static bool Ready { get { return Material != null; } }

        static Material Material
        {
            get
            {
                if (tried) return material;
                tried = true;
                Shader sh = Resources.Load<Shader>("Shaders/AbsoluteFrost3DCrystal");
                if (sh == null || !sh.isSupported) { Debug.LogWarning("[ZenoniaProto] Absolute Frost 3D: crystal shader missing / unsupported"); return null; }
                material = new Material(sh) { name = "AF3D_Crystal" };
                veins = Resources.Load<Texture2D>(WizardAbsoluteFrost3DFx.Folder + "ice-surface");     // ChatGPT T1: white cracks / milky clouds / bubbles
                if (veins == null) veins = Resources.Load<Texture2D>(WizardAbsoluteFrost3DFx.Folder + "veins");
                if (veins == null) veins = NoiseTexture();
                veins.wrapMode = TextureWrapMode.Repeat;
                material.SetTexture("_VeinTex", veins);
                block = new MaterialPropertyBlock();
                tId = Shader.PropertyToID("_T"); dissolveId = Shader.PropertyToID("_Dissolve"); breakId = Shader.PropertyToID("_Break");
                emisId = Shader.PropertyToID("_Emis"); fresId = Shader.PropertyToID("_Fres"); glintId = Shader.PropertyToID("_Glint");
                viewId = Shader.PropertyToID("_ViewL"); camId = Shader.PropertyToID("_CamL"); keyId = Shader.PropertyToID("_KeyL");
                refractId = Shader.PropertyToID("_Refract"); alphaId = Shader.PropertyToID("_Alpha"); edgeId = Shader.PropertyToID("_Edge");
                return material;
            }
        }

        /// <summary>Code value noise (fallback when the painted vein texture is missing).</summary>
        static Texture2D NoiseTexture()
        {
            const int S = 64;
            var t = new Texture2D(S, S, TextureFormat.RGBA32, false) { name = "AF3D_Noise" };
            var px = new Color32[S * S];
            for (int y = 0; y < S; y++)
                for (int x = 0; x < S; x++)
                {
                    float n = Mathf.PerlinNoise(x * 0.11f, y * 0.11f) * 0.7f + Mathf.PerlinNoise(x * 0.31f + 9f, y * 0.31f) * 0.3f;
                    byte b = (byte)(Mathf.Clamp01(n) * 255f);
                    px[y * S + x] = new Color32(b, b, b, 255);
                }
            t.SetPixels32(px); t.Apply(false, true);
            return t;
        }

        /// <summary>
        /// A cluster of `spikes` (frame offsets relative to `local`, the cluster foot in the frame) under `frame`. `feet` = the skill's world
        /// anchor (sorting). Timeline in host ms.
        /// </summary>
        public static AbsoluteFrost3DCrystal Spawn(ClericLightFx host, Transform frame, Vector2 feet, Vector2 local, List<AbsoluteFrost3DSpikeMesh.Spike> spikes,
            float peakMs, float breakFromMs, float breakToMs, float dissolveFromMs, float dissolveToMs, float refract)
        {
            if (!Ready || host == null) return null;
            var go = new GameObject("AF3D_Cluster");
            go.transform.SetParent(frame, false);
            go.transform.localPosition = new Vector3(local.x, local.y, 0f);
            var c = go.AddComponent<AbsoluteFrost3DCrystal>();
            c.mesh = AbsoluteFrost3DSpikeMesh.Build(spikes);
            go.AddComponent<MeshFilter>().sharedMesh = c.mesh;
            c.r = go.AddComponent<MeshRenderer>();
            c.r.sharedMaterial = Material;
            c.r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            c.r.receiveShadows = false;
            c.r.enabled = false;
            float stagger = Random.Range(0f, 250f);                            // review r2: clusters must not melt all at once
            dissolveFromMs += stagger; dissolveToMs = Mathf.Min(dissolveToMs + stagger * 0.5f, dissolveToMs + 120f);
            c.glintPhase = Random.Range(0f, 700f);
            c.host = host; c.peak = peakMs; c.break0 = breakFromMs; c.break1 = breakToMs; c.dis0 = dissolveFromMs; c.dis1 = dissolveToMs; c.refract = refract;
            c.order = GameConfig.OrderBase(AbsoluteFrost3DSpace.WorldY(feet, local.y)) + 3;
            return c;
        }

        void LateUpdate()
        {
            if (host == null) return;
            float age = host.AgeMs, rel = age - peak;
            bool on = rel > -175f && age < dis1 && FeelConfig.FxOn;
            r.enabled = on;
            if (!on) return;
            r.sortingOrder = order;
            float lod = host.Lod == FxTier.Own ? 1f : host.Lod == FxTier.Near ? 0.7f : 0.45f;
            // design: emission 0.3 -> 2.8 HDR at the peak; in game (BloomEffect threshold 1.25, white ground) 2.8 + the ground light + mist burnt the
            // whole area white for 650-850 ms (capture 10/12): peak 1.1, Fresnel 1.25 (Sổ lỗi)
            // ChatGPT review r2 profile (ms from the peak): -60 0.3, -20 0.65, 0 peak, +30 0.85, +65 0.45, +100 0.3, +200 0.25 (x0.53: peak 0.8, review r3)
            // ICE pass (user 10/12 "phải có xanh và trắng"; ChatGPT ice recipe): ice reads by white reflection, not self-glow: emission 0.08 base,
            // ~0.7 on the peak, 0.12 while it holds; Fresnel near-white 0.18 -> 0.35 at the peak -> 0.22 hold (was 0.3 / 1.5 / 0.8-1.15)
            float emis = Key(rel, -60f, 0.12f, -20f, 0.2f, 0f, 0.33f, 60f, 0.2f, 150f, 0.1f);   // V6 inner glow: 0.12 -> 0.33 peak -> 0.10 hold
            float fres = Key(rel, -30f, 0.13f, 0f, 0.28f, 180f, 0.13f);   // V6 Fresnel 0.10-0.16 / 0.24-0.32 peak
            float edge = Key(rel, -30f, 0.35f, 0f, 0.6f, 150f, 0.28f);     // V6 additive edges 0.35 / 0.60 peak / 0.28 hold
            float glint = rel >= 0f && rel < 160f ? Mathf.Lerp(-0.15f, 1.35f, rel / 160f) : -1f;
            if (glint < -0.5f && rel > 200f && age < break0)                  // the frozen field glints: each cluster every ~700 ms, foot -> tip in 140 ms
            {
                float g = Mathf.Repeat(rel - 200f + glintPhase, 700f) / 140f;
                if (g < 1f) glint = Mathf.Lerp(-0.15f, 1.35f, g);
            }
            r.GetPropertyBlock(block);
            block.SetFloat(tId, rel);
            block.SetFloat(breakId, Mathf.Clamp01((age - break0) / Mathf.Max(1f, break1 - break0)));
            block.SetFloat(dissolveId, Mathf.Clamp01((age - dis0) / Mathf.Max(1f, dis1 - dis0)));
            block.SetFloat(emisId, emis * lod);
            block.SetFloat(fresId, fres * lod);
            block.SetFloat(edgeId, edge * Mathf.Lerp(0.6f, 1f, lod));
            block.SetFloat(glintId, host.Lod == FxTier.Far ? -1f : glint);
            block.SetFloat(refractId, refract);
            block.SetFloat(alphaId, Mathf.Clamp01((rel + 175f) / 40f));          // fade in (glass alpha per part is in the shader)
            block.SetVector(viewId, AbsoluteFrost3DSpace.ViewDir());
            block.SetVector(keyId, AbsoluteFrost3DSpace.KeyDir());
            Camera cam = Camera.main;
            if (ClericLightFx.Deep && cam != null && !cam.orthographic)
            {
                Vector3 p = transform.InverseTransformPoint(cam.transform.position);
                block.SetVector(camId, new Vector4(p.x, p.y, p.z, 1f));
            }
            else block.SetVector(camId, Vector4.zero);
            r.SetPropertyBlock(block);
        }

        static float Key(float t, params float[] k)
        {
            if (t <= k[0]) return k[1];
            for (int i = 2; i < k.Length; i += 2)
                if (t <= k[i]) return Mathf.Lerp(k[i - 1], k[i + 1], (t - k[i - 2]) / (k[i] - k[i - 2]));
            return k[k.Length - 1];
        }

        void OnDestroy() { if (mesh != null) Destroy(mesh); }
    }
}
