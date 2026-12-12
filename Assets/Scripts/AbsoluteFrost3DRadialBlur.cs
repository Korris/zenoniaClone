using UnityEngine;

namespace ZenoniaProto
{
    /// <summary>
    /// Short radial blur on the Absolute Frost 3D eruption (design G: hit 2, 6 samples, 0.035 -> 0.018 -> 0 over 100 ms, centred on the skill,
    /// masked to ~2.8 H). Added to the main camera on demand (after BloomEffect: blurs the bloomed frame), disables itself when the pulse ends,
    /// so it costs one full-screen pass for 0.1 s of the local player's own cast only. Off on weak mobiles / unsupported shader (no blur).
    /// </summary>
    [RequireComponent(typeof(Camera))]
    public sealed class AbsoluteFrost3DRadialBlur : MonoBehaviour
    {
        static Material mat;
        static bool tried;
        Vector3 centre; float maskUnits, t, ms, peak;
        Camera cam;

        static Material Mat
        {
            get
            {
                if (tried) return mat;
                tried = true;
                Shader s = Resources.Load<Shader>("Shaders/AbsoluteFrost3DRadialBlur");
                if (s != null && s.isSupported) mat = new Material(s) { hideFlags = HideFlags.HideAndDontSave };
                return mat;
            }
        }

        /// <summary>True when this device runs the blur (shader supported, not a low-end mobile).</summary>
        public static bool Supported
        {
            get { return Mat != null && (!Application.isMobilePlatform || SystemInfo.systemMemorySize >= 4000); }
        }

        /// <summary>A pulse of `peak` strength over `durMs` round the world point `world` (mask radius `maskUnits` world units).</summary>
        public static void Pulse(Vector3 world, float maskUnits, float peak, float durMs)
        {
            if (!Supported || !FeelConfig.FxOn) return;
            Camera c = Camera.main;
            if (c == null) return;
            var b = c.GetComponent<AbsoluteFrost3DRadialBlur>();
            if (b == null) b = c.gameObject.AddComponent<AbsoluteFrost3DRadialBlur>();
            b.cam = c; b.centre = world; b.maskUnits = maskUnits; b.peak = peak; b.ms = Mathf.Max(30f, durMs); b.t = 0f;
            b.enabled = true;
        }

        void Update()
        {
            t += Time.unscaledDeltaTime * 1000f;
            if (t > ms) enabled = false;
        }

        void OnRenderImage(RenderTexture src, RenderTexture dst)
        {
            if (Mat == null || cam == null || t > ms) { Graphics.Blit(src, dst); return; }
            float u = t / ms, k = u < 0.5f ? Mathf.Lerp(1f, 0.5f, u / 0.5f) : Mathf.Lerp(0.5f, 0f, (u - 0.5f) / 0.5f); // peak -> half -> 0
            Vector3 vp = cam.WorldToViewportPoint(centre);
            float halfH = cam.orthographic ? cam.orthographicSize : Mathf.Max(1f, vp.z) * Mathf.Tan(cam.fieldOfView * 0.5f * Mathf.Deg2Rad);
            mat.SetVector("_Centre", new Vector4(vp.x, vp.y, peak * k * 5f, maskUnits / (2f * halfH)));
            mat.SetFloat("_Aspect", cam.aspect);
            Graphics.Blit(src, dst, mat);
        }
    }
}
