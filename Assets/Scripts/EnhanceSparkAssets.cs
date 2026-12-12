using UnityEngine;

namespace ZenoniaProto
{
    /// <summary>
    /// Shared materials of the enhance particles and swing trails (EnhanceSparkLooks), made once.
    /// Particles: ZenoniaProto/LightParticle (pass 1 alpha-blends a saturated body = vertex colour, so a mote reads on snow / yellow sand;
    /// pass 2 adds a small white-hot core for the bloom). Masks are tiny grey textures built here (sprite-rules: noise / gradient / mask textures
    /// are allowed for particles): Dot = soft round mote (+7), Diamond = pointed lozenge, stretched by the particle size into darts / stars / embers.
    /// Trail: ZenoniaProto/LightTrail with the light-skill swirl noise, body colour per renderer through a property block.
    /// Null when the shaders are missing: the effect then skips particles and trails, the glow still draws.
    /// </summary>
    public static class EnhanceSparkAssets
    {
        const int MaskPx = 64;
        static Material dot, diamond, trail;
        static bool tried;

        public static Material Dot { get { Load(); return dot; } }
        public static Material Diamond { get { Load(); return diamond; } }
        public static Material Trail { get { Load(); return trail; } }

        static void Load()
        {
            if (tried) return;
            tried = true;
            Shader ps = Resources.Load<Shader>("Shaders/LightParticle");
            if (ps != null && ps.isSupported)
            {
                dot = Particle(ps, "EnhanceSpark_Dot", Mask(false));
                diamond = Particle(ps, "EnhanceSpark_Diamond", Mask(true));
            }
            Shader ts = Resources.Load<Shader>("Shaders/LightTrail");
            if (ts != null && ts.isSupported)
            {
                trail = new Material(ts) { name = "EnhanceSpark_Trail" };
                Material light = LightSkillAssets.Ready ? LightSkillAssets.Trail : null;
                if (light != null) trail.SetTexture("_NoiseTex", light.GetTexture("_NoiseTex"));
                trail.SetVector("_NoiseTiling", new Vector4(1.5f, 1f, 0f, 0f));
                trail.SetFloat("_NoiseScroll", 3f);
                trail.SetColor("_EmissionColor", new Color(0.45f, 0.45f, 0.45f, 1f)); // ChatGPT: core intensity 0.45, the body carries the colour
                trail.SetFloat("_CoreWhite", 0.4f);
            }
        }

        static Material Particle(Shader s, string name, Texture2D mask)
        {
            var m = new Material(s) { name = name };
            m.SetTexture("_MainTex", mask);
            m.SetColor("_BodyColor", new Color(1f, 1f, 1f, EnhanceSparkLooks.PeakAlpha)); // body = vertex colour (EnhanceSparkLooks.Body of the item)
            m.SetColor("_EmissionColor", new Color(0.3f, 0.3f, 0.3f, 1f)); // additive tint low: on snow the alpha body must carry the colour
            m.SetFloat("_CoreWhite", 0.35f); // m^3: only the inner ~20-25 % turns white-hot
            return m;
        }

        /// <summary>Grey mask in R (and A): round soft mote, or a lozenge pointed at top and bottom (the long axis is texture Y).</summary>
        static Texture2D Mask(bool lozenge)
        {
            var px = new Color32[MaskPx * MaskPx];
            for (int y = 0; y < MaskPx; y++)
                for (int x = 0; x < MaskPx; x++)
                {
                    float u = (x + 0.5f) / MaskPx * 2f - 1f, v = (y + 0.5f) / MaskPx * 2f - 1f;
                    float d = lozenge ? Mathf.Abs(u) + Mathf.Abs(v) : Mathf.Sqrt(u * u + v * v); // 1 at the edge
                    // falls off from the centre (no flat plateau): the shader's m^3 core then stays in the inner ~25 %, the body m*1.4 fills almost the
                    // whole shape, and the last few % anti-alias the edge (09/12: a plateau mask turned the whole mote white-pink on snow)
                    float m = Mathf.Pow(Mathf.Clamp01(1f - d), 0.4f) * Mathf.Clamp01((1f - d) / 0.08f);
                    byte b = (byte)Mathf.RoundToInt(m * 255f);
                    px[y * MaskPx + x] = new Color32(b, b, b, b);
                }
            var tex = new Texture2D(MaskPx, MaskPx, TextureFormat.RGBA32, true, true) { // linear: mask data, not colour (sRGB decoding shrank the visible mote to ~60 %)
                name = lozenge ? "EnhanceSparkLozenge" : "EnhanceSparkDot", wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
            tex.SetPixels32(px);
            tex.Apply(true, true);
            return tex;
        }
    }
}
