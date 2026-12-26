using System.Collections.Generic;
using UnityEngine;

namespace ZenoniaProto
{
    /// <summary>
    /// BM06 Rune Ward hybrid VFX (23/12/2026): loader for the painted pieces (Resources/Sprites/classes/wizard/skills/astral-kin/rune-ward/hybrid/,
    /// transparent PNG cut from ChatGPT pham tan's sheet) and the one shared material (Shaders/RuneWardSprite). Every sprite is made 1 unit wide at
    /// scale 1 with the pivot in the middle, so `localScale.x` = the width wanted in world units.
    /// `--ward-old` on the command line keeps the old all-light-quad picture (same A/B idea as `--cleave-a`, `--lance-old`); new = default.
    /// </summary>
    static class BattlemageRuneWardArt
    {
        public const string Shell = "t01-ward-shell", Orbit = "t02-ward-orbit", Rune = "t03-rune-diamond", Hit = "t04-ward-hit", Crack = "t05-ward-crack",
            Rebound = "t06-rebound-ring", Shard = "t07-ward-shard", ShardSmall = "t07b-shard-small", ShardTiny = "t07c-shard-tiny";
        const string Dir = "Sprites/classes/wizard/skills/astral-kin/rune-ward/hybrid/";

        static readonly Dictionary<string, Sprite> sprites = new Dictionary<string, Sprite>();
        static readonly Dictionary<string, Material> particleMats = new Dictionary<string, Material>();
        static Material mat;
        static bool tried;
        static int oldMode = -1;

        /// <summary>True when the old picture was asked for with `--ward-old`.</summary>
        public static bool UseOld
        {
            get
            {
                if (oldMode < 0) oldMode = System.Array.IndexOf(Bootstrap.LaunchArgs ?? System.Environment.GetCommandLineArgs(), "--ward-old") >= 0 ? 1 : 0;
                return oldMode == 1;
            }
        }

        /// <summary>Shader + the main pieces loaded (false = the caller falls back to the old picture).</summary>
        public static bool Ready
        {
            get
            {
                if (!tried)
                {
                    tried = true;
                    Shader s = Resources.Load<Shader>("Shaders/RuneWardSprite");
                    if (s != null && s.isSupported && Get(Shell) != null && Get(Orbit) != null && Get(Rune) != null)
                        mat = new Material(s) { name = "BmRuneWardSprite", hideFlags = HideFlags.DontSave };
                    else Debug.LogWarning("[ZenoniaProto] Rune Ward: RuneWardSprite shader or hybrid sprites missing, using the old picture");
                }
                return mat != null && !UseOld;
            }
        }

        /// <summary>Shared material for SpriteRenderers (per-renderer values go through a MaterialPropertyBlock + SpriteRenderer.color).</summary>
        public static Material Mat { get { return mat; } }

        /// <summary>Sprite `name` (null when the PNG is missing), 1 unit wide, centre pivot.</summary>
        public static Sprite Get(string name)
        {
            Sprite sp;
            if (sprites.TryGetValue(name, out sp)) return sp;
            Texture2D tex = Resources.Load<Texture2D>(Dir + name);
            if (tex != null)
            {
                tex.wrapMode = TextureWrapMode.Clamp;
                sp = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f), tex.width, 0, SpriteMeshType.FullRect);
            }
            sprites[name] = sp;
            return sp;
        }

        /// <summary>Height of sprite `name` in units when its width is 1 (art aspect).</summary>
        public static float Aspect(string name)
        {
            Sprite sp = Get(name);
            return sp != null ? sp.rect.height / sp.rect.width : 1f;
        }

        /// <summary>Particle material (alpha blend, painted colours kept) for sprite `name`.</summary>
        public static Material ParticleMat(string name)
        {
            Material m;
            if (particleMats.TryGetValue(name, out m) && m != null) return m;
            Sprite sp = Get(name);
            if (sp == null || mat == null) return null;
            m = new Material(mat) { name = "BmRuneWard_" + name, mainTexture = sp.texture, hideFlags = HideFlags.DontSave };
            particleMats[name] = m;
            return m;
        }

        /// <summary>Creates a hidden SpriteRenderer child of `parent` showing sprite `name` with the shared material.</summary>
        public static SpriteRenderer Make(Transform parent, string name, string art)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = Get(art);
            sr.sharedMaterial = mat;
            sr.enabled = false;
            return sr;
        }
    }
}
