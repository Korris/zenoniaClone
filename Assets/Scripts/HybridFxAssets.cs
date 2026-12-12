using System.Collections.Generic;
using UnityEngine;

namespace ZenoniaProto
{
    /// <summary>
    /// Painted-texture materials of the hybrid skill FX kit (docs/sprite-rules.md "HƯỚNG VFX MỚI TỪ 09/12/2026": every effect = SPRITE painted by
    /// ChatGPT + TRAIL + PARTICLE). An atlas is a square POT texture of grid x grid equal cells (Tools/build-vfx-hybrid-atlas.py cut), loaded from
    /// Resources as a plain Texture2D (the build copy has no .meta files, so nothing depends on the import type: Sổ lỗi 09/12 Stellar fist).
    /// Shader ZenoniaProto/HybridFxSprite: alpha-blended painted body (reads on snow / sand) + additive glow of the bright part only.
    ///  - Sheet(): the whole atlas, for ParticleSystems (texture-sheet animation picks the cell) and TrailRenderers (a strip texture).
    ///  - Cell(): one cell through _MainTex_ST, for ClericLightFx quads (ground decals, shockwave rings) with their _Fade / _Dissolve timeline.
    /// Also the 2.5D placement shared by the kit: a point given as ground anchor + picture offset (x right, y up) stands on the camera-facing
    /// picture plane on the 2.5D / 3D maps (ClericLightFx.PicturePoint), and is the plain point on the flat 2D view.
    /// </summary>
    public static class HybridFxAssets
    {
        static Shader shader;
        static bool failed;
        static readonly Dictionary<string, Texture2D> Textures = new Dictionary<string, Texture2D>();
        static readonly Dictionary<string, Material> Materials = new Dictionary<string, Material>();

        /// <summary>False when the shader is missing (the caller keeps its old mask look).</summary>
        public static bool Ready
        {
            get
            {
                if (shader == null && !failed)
                {
                    shader = Resources.Load<Shader>("Shaders/HybridFxSprite");
                    failed = shader == null || !shader.isSupported;
                    if (failed) Debug.LogWarning("[ZenoniaProto] shader HybridFxSprite missing or unsupported: hybrid FX off");
                }
                return !failed;
            }
        }

        /// <summary>True when the painted texture at Resources/`path` exists (and the shader works).</summary>
        public static bool Has(string path) { return Ready && Tex(path, false) != null; }

        static Texture2D Tex(string path, bool repeatX)
        {
            Texture2D t;
            if (!Textures.TryGetValue(path, out t))
            {
                t = Resources.Load<Texture2D>(path);
                if (t == null) t = LooseDevTexture(path);
                if (t == null) Debug.LogError("[ZenoniaProto] Missing hybrid FX texture Resources/" + path + ".png");
                else { t.wrapMode = repeatX ? TextureWrapMode.Repeat : TextureWrapMode.Clamp; t.filterMode = FilterMode.Bilinear; }
                Textures[path] = t;
            }
            return t;
        }


        /// <summary>Soft round blob (alpha 1 at the centre -> 0 at the rim, smoothstep) tinted `c`: contact shadows under painted FX
        /// (Meteor Knuckle V3 fist skimming the ground). Plain alpha, no glow.</summary>
        public static Material SoftBlob(Color c)
        {
            string key = "blob|" + ColorUtility.ToHtmlStringRGBA(c);
            Material m;
            if (Materials.TryGetValue(key, out m)) return m;
            if (!Ready) return null;
            const int n = 64;                                                   // the shader has no tint: the colour goes into the texture
            var blob = new Texture2D(n, n, TextureFormat.RGBA32, false) { name = "HybridSoftBlob", wrapMode = TextureWrapMode.Clamp };
            var px = new Color32[n * n];
            Color32 rgb = c;
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    float dx = (x + 0.5f) / n * 2f - 1f, dy = (y + 0.5f) / n * 2f - 1f, d = Mathf.Sqrt(dx * dx + dy * dy);
                    px[y * n + x] = new Color32(rgb.r, rgb.g, rgb.b, (byte)(255f * (1f - Mathf.SmoothStep(0.35f, 1f, d))));
                }
            blob.SetPixels32(px);
            blob.Apply();
            m = new Material(shader) { name = "Hybrid_SoftBlob", mainTexture = blob };
            m.SetFloat("_Glow", 0f);
            Materials[key] = m;
            return m;
        }

        /// <summary>Test builds only: a texture not baked into the player is read from `&lt;exe dir&gt;/dev-textures/&lt;path&gt;.png` (11/12/2026: a zombie
        /// Unity batch locked the build copy, so new FX art could only be tried in a player patched with a csc-built Assembly-CSharp).</summary>
        static Texture2D LooseDevTexture(string path)
        {
            if (ReleaseBuild.IsRelease || Application.isEditor) return null;
            try
            {
                string file = System.IO.Path.Combine(System.IO.Path.GetDirectoryName(Application.dataPath), "dev-textures", path + ".png");
                if (!System.IO.File.Exists(file)) return null;
                var t = new Texture2D(2, 2, TextureFormat.RGBA32, true) { name = path };
                if (!ImageConversion.LoadImage(t, System.IO.File.ReadAllBytes(file))) return null;
                Debug.Log("[ZenoniaProto] dev texture " + file);
                return t;
            }
            catch (System.Exception e) { Debug.LogWarning("[ZenoniaProto] dev texture " + path + ": " + e.Message); return null; }
        }

        /// <summary>The whole texture at Resources/`path` (atlas for particles, strip for trails). `glow` = additive strength of its bright part.</summary>
        public static Material Sheet(string path, float glow = 0.8f)
        {
            string key = path + "|" + glow.ToString("0.00");
            Material m;
            if (Materials.TryGetValue(key, out m)) return m;
            Texture2D t = Ready ? Tex(path, false) : null;
            if (t == null) return null;
            m = new Material(shader) { name = "Hybrid_" + path.Substring(path.LastIndexOf('/') + 1) };
            m.mainTexture = t;
            m.SetFloat("_Glow", glow);
            Materials[key] = m;
            return m;
        }

        /// <summary>Cell `index` (row-major from the top-left) of a grid x grid atlas, for one quad.</summary>
        public static Material Cell(string path, int grid, int index, float glow = 0.8f)
        {
            string key = path + "#" + grid + "#" + index + "|" + glow.ToString("0.00");
            Material m;
            if (Materials.TryGetValue(key, out m)) return m;
            Material sheet = Sheet(path, glow);
            if (sheet == null) return null;
            m = new Material(sheet) { name = sheet.name + "_" + index };
            float s = 1f / grid;
            int row = index / grid, col = index % grid;
            m.mainTextureScale = new Vector2(s, s);
            m.mainTextureOffset = new Vector2(col * s, 1f - (row + 1) * s); // png rows run down, uv v runs up
            Materials[key] = m;
            return m;
        }

        static Shader glassShader;
        static bool glassFailed;

        /// <summary>The whole texture at Resources/`path` drawn as painted GLASS (shader HybridFxGlassShard: see-through alpha from the painted
        /// colour, inner light, lit rim, like Absolute Frost 3D); `alphaMul` scales the painted alpha. Null when the shader or texture is missing.</summary>
        public static Material GlassSheet(string path, float alphaMul = 1f)
        {
            string key = path + "|glass" + alphaMul.ToString("0.00");
            Material m;
            if (Materials.TryGetValue(key, out m)) return m;
            if (glassShader == null && !glassFailed)
            {
                glassShader = Resources.Load<Shader>("Shaders/HybridFxGlassShard");
                glassFailed = glassShader == null || !glassShader.isSupported;
                if (glassFailed) Debug.LogWarning("[ZenoniaProto] shader HybridFxGlassShard missing or unsupported: glass FX use the hybrid sprite");
            }
            if (glassFailed) return Sheet(path, 0.6f);
            Texture2D t = Tex(path, false);
            if (t == null) return null;
            m = new Material(glassShader) { name = "Glass_" + path.Substring(path.LastIndexOf('/') + 1) };
            m.mainTexture = t;
            m.SetFloat("_AlphaMul", alphaMul);
            Materials[key] = m;
            return m;
        }

        /// <summary>Cell `index` of a grid x grid atlas drawn as painted GLASS (see GlassSheet), for one quad.</summary>
        public static Material GlassCell(string path, int grid, int index, float alphaMul = 1f)
        {
            string key = path + "#" + grid + "#" + index + "|glass" + alphaMul.ToString("0.00");
            Material m;
            if (Materials.TryGetValue(key, out m)) return m;
            Material sheet = GlassSheet(path, alphaMul);
            if (sheet == null) return null;
            m = new Material(sheet) { name = sheet.name + "_" + index };
            float s = 1f / grid;
            int row = index / grid, col = index % grid;
            m.mainTextureScale = new Vector2(s, s);
            m.mainTextureOffset = new Vector2(col * s, 1f - (row + 1) * s);
            Materials[key] = m;
            return m;
        }

        static Shader glassFistShader;
        static bool glassFistFailed;

        /// <summary>A NEW material drawing the cell of hybrid material `src` (same texture + uv rect) with the thick painted-glass shader of the
        /// flying fists (HybridFxGlassFist: alpha floor, near-solid painted outline, lit rim, core glow). The caller caches it and sets the look
        /// (Cryo Punch: icy defaults; Meteor Knuckle: molten params). Null when `src` or the shader is missing (callers keep the hybrid look).</summary>
        public static Material GlassFist(Material src, string name)
        {
            if (src == null) return null;
            if (glassFistShader == null && !glassFistFailed)
            {
                glassFistShader = Resources.Load<Shader>("Shaders/HybridFxGlassFist");
                glassFistFailed = glassFistShader == null || !glassFistShader.isSupported;
                if (glassFistFailed) Debug.LogWarning("[ZenoniaProto] shader HybridFxGlassFist missing or unsupported: glass fists use the hybrid look");
            }
            if (glassFistFailed) return null;
            return new Material(glassFistShader) { name = name, mainTexture = src.mainTexture, mainTextureScale = src.mainTextureScale, mainTextureOffset = src.mainTextureOffset };
        }

        /// <summary>World point of ground anchor `ground` + picture offset `off` (x = screen right, y = up).</summary>
        public static Vector3 Point(Vector2 ground, Vector2 off)
        {
            if (!ClericLightFx.Deep) return new Vector3(ground.x + off.x, ground.y + off.y, 0f);
            return ClericLightFx.PicturePoint(ground, off);
        }

        /// <summary>World velocity of a picture-plane velocity (x right, y up).</summary>
        public static Vector3 Vel(Vector2 v)
        {
            if (!ClericLightFx.Deep) return new Vector3(v.x, v.y, 0f);
            return View25D.Tilt * new Vector3(v.x, v.y * ClericLightFx.PictureRise, 0f);
        }

        /// <summary>World velocity of a velocity along the GROUND (a flight direction): the plain vector on the flat view, the ground plane on 2.5D.</summary>
        public static Vector3 GroundVel(Vector2 v) { return new Vector3(v.x, v.y, 0f); }

        /// <summary>Screen-space angle (deg) of a ground direction `dir` at ground point `at` (the flight on screen, any camera yaw / pitch).</summary>
        public static float ScreenAngle(Vector2 at, Vector2 dir)
        {
            Camera cam = Camera.main;
            if (!ClericLightFx.Deep || cam == null) return Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg;
            Vector3 a = cam.WorldToScreenPoint(new Vector3(at.x, at.y, 0f)), b = cam.WorldToScreenPoint(new Vector3(at.x + dir.x * 8f, at.y + dir.y * 8f, 0f));
            return Mathf.Atan2(b.y - a.y, b.x - a.x) * Mathf.Rad2Deg;
        }

        /// <summary>Rotation of a quad standing on the picture plane, turned `deg` on screen (camera-facing on 2.5D, plain z turn on 2D).</summary>
        public static Quaternion Billboard(float deg)
        {
            Quaternion z = Quaternion.Euler(0f, 0f, deg);
            return ClericLightFx.Deep ? View25D.Tilt * z : z;
        }
    }
}
