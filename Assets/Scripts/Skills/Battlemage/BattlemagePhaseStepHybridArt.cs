using System.Collections.Generic;
using UnityEngine;

namespace ZenoniaProto
{
    /// <summary>
    /// BM05 Phase Step hybrid picture, assets + placement helpers (plan 261223-0041-battlemage-hybrid-vfx): loads the painted pieces
    /// (Resources/Sprites/classes/wizard/skills/astral-kin/phase-step/hybrid/t01..t06), the Shaders/PhaseStepSprite material, and puts quads / a bent
    /// ribbon mesh into the world the way ClericLightFx does (flat view: ground pieces squashed by ClericLightFx.Squash; 2.5D maps: ground pieces
    /// flat in the real plane, standing pieces billboarded with View25D.Tilt and scaled by PictureRise).
    /// Flag `--phase-old` keeps the previous code-drawn picture (BattlemagePhaseStepFx); the hybrid is the default.
    /// </summary>
    internal static class BattlemagePhaseStepHybridArt
    {
        const string Dir = "Sprites/classes/wizard/skills/astral-kin/phase-step/hybrid/";
        static Shader shader;
        static bool tried, oldLook;
        static int oldMode = -1;
        static readonly Dictionary<string, Texture2D> textures = new Dictionary<string, Texture2D>();
        static readonly Dictionary<Texture2D, Sprite> sprites = new Dictionary<Texture2D, Sprite>();

        /// <summary>`--phase-old` restores the old code-drawn picture.</summary>
        public static bool UseOld
        {
            get
            {
                if (oldMode < 0)
                {
                    string[] a = Bootstrap.LaunchArgs ?? System.Environment.GetCommandLineArgs();
                    oldMode = System.Array.IndexOf(a, "--phase-old") >= 0 ? 1 : 0;
                    oldLook = oldMode == 1;
                }
                return oldLook;
            }
        }

        /// <summary>The shader and the four big pieces are there (otherwise the caller falls back to the old picture).</summary>
        public static bool Ready
        {
            get
            {
                if (!tried)
                {
                    tried = true;
                    shader = Resources.Load<Shader>("Shaders/PhaseStepSprite");
                    if (shader == null || !shader.isSupported) { shader = null; Debug.LogWarning("[ZenoniaProto] Phase Step: PhaseStepSprite shader missing, old picture used"); }
                }
                return shader != null && Tex("t01-phase-portal") != null && Tex("t02-phase-ribbon") != null && Tex("t03-arrival-pillar") != null && Tex("t04-arrival-spiral") != null;
            }
        }

        public static Texture2D Tex(string name)
        {
            Texture2D t;
            if (!textures.TryGetValue(name, out t)) textures[name] = t = Resources.Load<Texture2D>(Dir + name);
            return t;
        }

        /// <summary>Sprite over the whole texture, 1 unit tall at scale 1 (size it with <see cref="Size"/>), `pivot` in uv.</summary>
        public static Sprite SpriteOf(Texture2D t, Vector2 pivot)
        {
            Sprite s;
            if (!sprites.TryGetValue(t, out s))
                sprites[t] = s = Sprite.Create(t, new Rect(0, 0, t.width, t.height), pivot, t.height, 0, SpriteMeshType.FullRect);
            return s;
        }

        /// <summary>A fresh material of the shader (one per element, driven by values each frame).</summary>
        public static Material NewMaterial(Texture2D main)
        {
            var m = new Material(shader) { name = "BmPhaseStep", hideFlags = HideFlags.DontSave };
            m.SetTexture("_NoiseTex", BattlemageArcaneCleaveNoiseTexture.Get);
            if (main != null) m.mainTexture = main;
            return m;
        }

        /// <summary>Scale of a 1-unit-tall sprite of texture `t` so it shows `w` x `h` world units.</summary>
        public static Vector3 Size(Texture2D t, float w, float h) { return new Vector3(w * t.height / t.width, h, 1f); }

        /// <summary>World point of picture offset `pic` (x right, y up) from the ground point `ground`.</summary>
        public static Vector3 Pt(Vector2 ground, Vector2 pic)
        {
            return ClericLightFx.Deep ? ClericLightFx.PicturePoint(ground, pic) : new Vector3(ground.x + pic.x, ground.y + pic.y, 0f);
        }

        /// <summary>Standing piece: camera-facing on 2.5D maps (height x PictureRise), plain on the flat view.</summary>
        public static void Stand(Transform t, Vector2 ground, float lift, Vector3 size)
        {
            bool deep = ClericLightFx.Deep;
            t.position = Pt(ground, new Vector2(0f, lift));
            t.rotation = deep ? View25D.Tilt : Quaternion.identity;
            t.localScale = deep ? new Vector3(size.x, size.y * ClericLightFx.PictureRise, 1f) : size;
        }

        /// <summary>Ground piece (seen from above): y squashed on the flat view, lying flat on 2.5D maps. Spin the CHILD, never this root.</summary>
        public static void Lay(Transform root, Vector2 ground, float scale)
        {
            bool deep = ClericLightFx.Deep;
            root.position = new Vector3(ground.x, ground.y, 0f);
            root.rotation = Quaternion.identity;
            root.localScale = new Vector3(scale, deep ? scale : scale * ClericLightFx.Squash, 1f);
        }

        /// <summary>Strip along a gentle curve from `from` to `dest` (ground points) at chest height `lift`, bulging up by `bulge` in the middle;
        /// uv.x 0 (tail) -> 1 (head at `dest`), `width` units across. Built once in world space.</summary>
        public static Mesh Ribbon(Vector2 from, Vector2 dest, float lift, float width, float bulge, int seg = 20)
        {
            var verts = new Vector3[(seg + 1) * 2];
            var uv = new Vector2[verts.Length];
            var col = new Color[verts.Length];
            var tris = new int[seg * 6];
            Vector2 d = dest - from;
            for (int i = 0; i <= seg; i++)
            {
                float u = i / (float)seg;
                Vector2 g = Vector2.Lerp(from, dest, u);
                float rise = lift + bulge * 4f * u * (1f - u);
                // picture-space tangent (ground y is foreshortened by Squash), perpendicular = the strip's width direction
                Vector2 tan = new Vector2(d.x, d.y * ClericLightFx.Squash + bulge * 4f * (1f - 2f * u));
                tan = tan.sqrMagnitude > 1e-4f ? tan.normalized : Vector2.right;
                Vector2 perp = new Vector2(-tan.y, tan.x) * (width * 0.5f);
                verts[i * 2] = Pt(g, new Vector2(0f, rise) - perp);
                verts[i * 2 + 1] = Pt(g, new Vector2(0f, rise) + perp);
                uv[i * 2] = new Vector2(u, 0f); uv[i * 2 + 1] = new Vector2(u, 1f);
                col[i * 2] = col[i * 2 + 1] = Color.white;
                if (i == seg) break;
                int k = i * 6, v = i * 2;
                tris[k] = v; tris[k + 1] = v + 1; tris[k + 2] = v + 2; tris[k + 3] = v + 2; tris[k + 4] = v + 1; tris[k + 5] = v + 3;
            }
            var m = new Mesh { name = "BmPhaseRibbon", hideFlags = HideFlags.DontSave, vertices = verts, uv = uv, colors = col, triangles = tris };
            m.RecalculateBounds();
            return m;
        }
    }
}
