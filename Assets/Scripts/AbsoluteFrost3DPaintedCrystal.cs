using UnityEngine;

namespace ZenoniaProto
{
    /// <summary>
    /// One PAINTED ice crystal of Absolute Frost 3D V7 (10/12/2026, after the user rejected the procedural glass meshes: "trong thì có trong đó
    /// nhưng ko giống tui muốn tí nào"; ChatGPT approach review docs/reference/vfx-hybrid-recipe/absolute-frost-3d-approach-review-chatgpt.md):
    /// a quad standing on its foot, wearing one cell of the ChatGPT crystal atlas (crystals.png, 2x2), shader AbsoluteFrost3DCrystalPainted
    /// (see-through alpha from the painted colour, additive inner light). Sorted PER QUAD at its foot (OrderBase + 3, like a monster body).
    /// Flat 2D view: drawn on the screen plane, leaning `leanDeg` (screen degrees, + = right); 2.5D: the same picture on the camera-facing
    /// billboard (View25D.Tilt). Driven by its ClericLightFx host clock: grows from the foot (x 0.6 -> 1, y 0 -> 1.03 at the peak -> 1.0 by
    /// +50 ms), inner light keyed by WizardAbsoluteFrost3DFx, dissolves tip -> foot over the collapse.
    /// </summary>
    public sealed class AbsoluteFrost3DPaintedCrystal : MonoBehaviour
    {
        public const string Atlas = "crystals";
        static Material material;
        static bool tried;
        static Mesh quad;
        static MaterialPropertyBlock block;
        static int cellId, emisId, coreId, alphaId, dissolveId, flipId, whiteId, edgeId;

        ClericLightFx host;
        MeshRenderer r;
        Vector2 foot;
        float w, h, lean, start, peak, dis0, dis1, coreK;
        int cell; bool flip;

        public static bool Ready { get { return Material != null; } }

        static Material Material
        {
            get
            {
                if (tried) return material;
                tried = true;
                Shader sh = Resources.Load<Shader>("Shaders/AbsoluteFrost3DCrystalPainted");
                Texture2D tex = Resources.Load<Texture2D>(WizardAbsoluteFrost3DFx.Folder + Atlas);
                if (sh == null || !sh.isSupported || tex == null) { Debug.LogWarning("[ZenoniaProto] Absolute Frost 3D V7: painted crystal shader / atlas missing"); return null; }
                tex.wrapMode = TextureWrapMode.Clamp;
                material = new Material(sh) { name = "AF3D_PaintedCrystal" };
                material.SetTexture("_MainTex", tex);
                block = new MaterialPropertyBlock();
                cellId = Shader.PropertyToID("_Cell"); emisId = Shader.PropertyToID("_Emis"); coreId = Shader.PropertyToID("_Core");
                alphaId = Shader.PropertyToID("_Alpha"); dissolveId = Shader.PropertyToID("_Dissolve"); flipId = Shader.PropertyToID("_Flip");
                whiteId = Shader.PropertyToID("_WhiteEmis"); edgeId = Shader.PropertyToID("_EdgeEmis");
                quad = new Mesh { name = "AF3D_FootQuad" };
                quad.vertices = new[] { new Vector3(-0.5f, 0f, 0f), new Vector3(0.5f, 0f, 0f), new Vector3(0.5f, 1f, 0f), new Vector3(-0.5f, 1f, 0f) };
                quad.uv = new[] { new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(1f, 1f), new Vector2(0f, 1f) };
                quad.triangles = new[] { 0, 2, 1, 0, 3, 2 };
                quad.RecalculateBounds();
                return material;
            }
        }

        /// <summary>A crystal of `width` x `height` units standing at world ground point `foot` (cell 0-3 of the atlas), growing from `startMs`
        /// to full at `peakMs`, dissolving over `dis0` .. `dis1`; `core` = share of the foot core glow it carries.</summary>
        public static AbsoluteFrost3DPaintedCrystal Spawn(ClericLightFx host, Vector2 foot, int cell, bool flip, float width, float height, float leanDeg,
            float startMs, float peakMs, float dis0, float dis1, float core)
        {
            if (!Ready || host == null) return null;
            var go = new GameObject("AF3D_Crystal");
            go.transform.SetParent(host.transform, false);
            var c = go.AddComponent<AbsoluteFrost3DPaintedCrystal>();
            go.AddComponent<MeshFilter>().sharedMesh = quad;
            c.r = go.AddComponent<MeshRenderer>();
            c.r.sharedMaterial = material;
            c.r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            c.r.receiveShadows = false;
            c.r.enabled = false;
            c.host = host; c.foot = foot; c.cell = cell & 3; c.flip = flip; c.w = width; c.h = height; c.lean = leanDeg;
            c.start = startMs; c.peak = Mathf.Max(startMs + 20f, peakMs); c.dis0 = dis0; c.dis1 = dis1; c.coreK = core;
            return c;
        }

        void LateUpdate()
        {
            if (host == null) return;
            float age = host.AgeMs;
            bool on = age >= start && age < dis1 && FeelConfig.FxOn;
            r.enabled = on;
            if (!on) return;
            float u = Mathf.Clamp01((age - start) / (peak - start));
            float gy = age < peak ? Mathf.Lerp(0.03f, 1.03f, u * u * (3f - 2f * u)) : Mathf.Lerp(1.03f, 1f, Mathf.Clamp01((age - peak) / 50f));
            float gx = Mathf.Lerp(0.6f, 1f, Mathf.Sqrt(u));
            bool deep = ClericLightFx.Deep;
            Quaternion q = deep ? View25D.Tilt : Quaternion.identity;
            float rise = deep ? ClericLightFx.PictureRise : 1f;
            transform.position = new Vector3(foot.x, foot.y, 0f);
            transform.rotation = q * Quaternion.Euler(0f, 0f, -lean);
            transform.localScale = new Vector3(w * gx, h * gy * rise, 1f);
            r.sortingOrder = GameConfig.OrderBase(foot.y) + 3;
            float rel = age - peak;
            float emis = rel < -100f ? 0.3f : rel < 0f ? Mathf.Lerp(0.3f, 0.7f, (rel + 100f) / 100f) : rel < 400f ? Mathf.Lerp(0.7f, 0.24f, rel / 400f) : 0.24f;   // V7.1: 0.6-0.8 hit, 0.2-0.28 +400
            float wE = rel < -60f ? 0.12f : rel < 0f ? Mathf.Lerp(0.12f, 0.42f, (rel + 60f) / 60f) : rel < 300f ? Mathf.Lerp(0.42f, 0.15f, rel / 300f) : 0.15f;
            float eE = rel < 0f ? 0.25f : rel < 300f ? Mathf.Lerp(0.4f, 0.28f, rel / 300f) : 0.28f;
            float core = rel < -150f ? 0f : rel < 0f ? Mathf.Lerp(0f, 0.65f, (rel + 150f) / 150f) : rel < 300f ? Mathf.Lerp(0.65f, 0.15f, rel / 300f) : 0.15f;
            float lod = host.Lod == FxTier.Own ? 1f : host.Lod == FxTier.Near ? 0.7f : 0.45f;
            r.GetPropertyBlock(block);
            int col = cell % 2, row = cell / 2;
            block.SetVector(cellId, new Vector4(col * 0.5f, 0.5f - row * 0.5f, 0.5f, 0.5f));
            block.SetFloat(emisId, emis * lod);
            block.SetFloat(coreId, core * coreK * lod * Polish(0.88f));   // outer glow x0.88 (Harmony P2, ChatGPT 12/12)
            block.SetFloat(alphaId, Mathf.Clamp01((age - start) / 40f));
            block.SetFloat(dissolveId, Mathf.Clamp01((age - dis0) / Mathf.Max(1f, dis1 - dis0)));
            block.SetFloat(flipId, flip ? -1f : 1f);
            block.SetFloat(whiteId, wE * lod * Polish(0.95f));   // white core light x0.95
            block.SetFloat(edgeId, eE * lod);
            r.SetPropertyBlock(block);
        }
            /// <summary>Absolute Frost polish multiplier (Harmony round 2); 1 with `--atm-off af-polish` for the A/B shots.</summary>
        internal static float Polish(float m) { return m; } // the Atmosphere debug switch (`--atm-off af-polish`) is not on this branch
    }
}
