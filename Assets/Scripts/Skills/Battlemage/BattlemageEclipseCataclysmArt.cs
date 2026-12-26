using System.Collections.Generic;
using UnityEngine;

namespace ZenoniaProto
{
    /// <summary>
    /// BM08 Eclipse Cataclysm hybrid VFX (23/12/2026): loader for the painted pieces (Resources/Sprites/classes/wizard/skills/astral-kin/eclipse-cataclysm/hybrid/,
    /// transparent PNG cut from ChatGPT pham tan's sheet) + the one shared material (Shaders/EclipseCataclysmSprite, alpha blend, painted RGB kept).
    /// Every sprite is 1 unit wide at scale 1; its pivot is where the plan says (beam: foot ring, ground burst: ring centre, others: centre), so
    /// localScale.x = width in world units and localScale.y = height / Aspect.
    /// `--eclipse-old` on the command line keeps the old all-light-toolkit picture (same A/B idea as `--cleave-a`); new = default.
    /// </summary>
    static class BattlemageEclipseCataclysmArt
    {
        public const string Core = "t01-eclipse-core", Orbit = "t02-eclipse-orbit", Seal = "t03-grand-astral-seal", Beam = "t04-cataclysm-beam",
            Burst = "t05-ground-cataclysm", Shock = "t06-eclipse-shockwave", Debris = "t07-crystal-debris", Star = "t08-grand-star";
        // beam V2 (23/12/2026, user: "tia chưởng xài nguyên sprite nên cứng đơ"; ChatGPT pham tan bm08-beam-fix-pham-tan.txt): the T04 beam split
        // into 8 independent painted pieces (sheet BM08_Cataclysm_Beam_Components_V2-chatgpt.png), moved by BattlemageEclipseCataclysmBeam
        public const string BCore = "beam-v2/b01-beam-core", BMantle = "beam-v2/b02-beam-mantle", BStreak = "beam-v2/b03-energy-streak",
            BHelix = "beam-v2/b04-helix-ribbon", BCrown = "beam-v2/b05-impact-crown", BFlare = "beam-v2/b06-impact-flare", BArc = "beam-v2/b07-impact-arc",
            BShard = "beam-v2/b08-energy-shard";
        const string Dir = "Sprites/classes/wizard/skills/astral-kin/eclipse-cataclysm/hybrid/";

        static readonly Dictionary<string, Sprite> sprites = new Dictionary<string, Sprite>();
        static readonly int RevealId = Shader.PropertyToID("_Reveal"), ModeId = Shader.PropertyToID("_RevealMode"), DissolveId = Shader.PropertyToID("_Dissolve"),
            TopFadeId = Shader.PropertyToID("_TopFade"), GlowId = Shader.PropertyToID("_Glow"), TexId = Shader.PropertyToID("_MainTex"),
            DarkAlphaId = Shader.PropertyToID("_DarkAlpha");
        static Material mat, flowMat;
        static bool tried, triedV2;
        static int oldMode = -1, oldBeamMode = -1;

        /// <summary>True when the one-sprite T04 beam was asked for with `--eclipse-beam-old` (the rest of the new picture stays).</summary>
        public static bool UseOldBeam
        {
            get
            {
                if (oldBeamMode < 0) oldBeamMode = System.Array.IndexOf(Bootstrap.LaunchArgs ?? System.Environment.GetCommandLineArgs(), "--eclipse-beam-old") >= 0 ? 1 : 0;
                return oldBeamMode == 1;
            }
        }

        /// <summary>The beam V2 pieces + flow shader are loaded and wanted (call after Ready).</summary>
        public static bool BeamV2Ready
        {
            get
            {
                if (!triedV2)
                {
                    triedV2 = true;
                    Shader s = Resources.Load<Shader>("Shaders/EclipseCataclysmBeamFlow");
                    bool all = s != null && s.isSupported;
                    foreach (string n in new[] { BCore, BMantle, BStreak, BHelix, BCrown, BFlare, BArc, BShard }) all &= Get(n) != null;
                    if (all) flowMat = new Material(s) { name = "BmEclipseBeamFlow", hideFlags = HideFlags.DontSave };
                    else Debug.LogWarning("[ZenoniaProto] Eclipse Cataclysm: beam V2 shader or pieces missing, using the T04 beam");
                }
                return flowMat != null && !UseOldBeam;
            }
        }

        /// <summary>True when the old picture was asked for with `--eclipse-old`.</summary>
        public static bool UseOld
        {
            get
            {
                if (oldMode < 0) oldMode = System.Array.IndexOf(Bootstrap.LaunchArgs ?? System.Environment.GetCommandLineArgs(), "--eclipse-old") >= 0 ? 1 : 0;
                return oldMode == 1;
            }
        }

        /// <summary>Shader + all eight pieces loaded and the new picture wanted (false = the caller draws the old picture).</summary>
        public static bool Ready
        {
            get
            {
                if (!tried)
                {
                    tried = true;
                    Shader s = Resources.Load<Shader>("Shaders/EclipseCataclysmSprite");
                    bool all = s != null && s.isSupported;
                    foreach (string n in new[] { Core, Orbit, Seal, Beam, Burst, Shock, Debris, Star }) all &= Get(n) != null;
                    if (all) mat = new Material(s) { name = "BmEclipseCataclysmSprite", hideFlags = HideFlags.DontSave };
                    else Debug.LogWarning("[ZenoniaProto] Eclipse Cataclysm: EclipseCataclysmSprite shader or hybrid sprites missing, using the old picture");
                }
                return mat != null && !UseOld;
            }
        }

        /// <summary>Sprite `name` (null when the PNG is missing), 1 unit wide. Beam pivot = its foot ring (v 0.075), ground burst = ring centre (v 0.2).</summary>
        public static Sprite Get(string name)
        {
            Sprite sp;
            if (sprites.TryGetValue(name, out sp)) return sp;
            Texture2D tex = Resources.Load<Texture2D>(Dir + name);
            if (tex != null)
            {
                // the flowing beam layers sample the paint with a vertical wrap (the flow shader slides it down); everything else clamps
                bool flows = name == BCore || name == BMantle;
                tex.wrapModeU = TextureWrapMode.Clamp;
                tex.wrapModeV = flows ? TextureWrapMode.Repeat : TextureWrapMode.Clamp;
                // pivots: T04 foot ring, T05 ring centre, V2 core / mantle / crown stand on their bottom, V2 arc = the centre of its ring
                float pv = name == Beam ? 0.075f : name == Burst ? 0.2f : flows ? 0f : name == BCrown ? 0.03f : name == BArc ? 0.38f : 0.5f;
                sp = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, pv), tex.width, 0, SpriteMeshType.FullRect);
            }
            sprites[name] = sp;
            return sp;
        }

        /// <summary>Sprite height / width of piece `name`.</summary>
        public static float Aspect(string name) { Sprite sp = Get(name); return sp != null ? sp.rect.height / sp.rect.width : 1f; }

        /// <summary>Pivot height as a fraction of the sprite height (beam foot 0.075): the part above the pivot = H * (1 - this).</summary>
        public static float PivotV(string name) { Sprite sp = Get(name); return sp != null ? sp.pivot.y / sp.rect.height : 0.5f; }

        /// <summary>A hidden SpriteRenderer child of `parent` showing piece `art` with the shared material.</summary>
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

        /// <summary>Like Make, but with the beam flow material (Shaders/EclipseCataclysmBeamFlow) for the V2 core / mantle.</summary>
        public static SpriteRenderer MakeFlow(Transform parent, string name, string art)
        {
            SpriteRenderer sr = Make(parent, name, art);
            sr.sharedMaterial = flowMat;
            return sr;
        }

        /// <summary>Alpha through the vertex colour, shader values through the block (reveal 1 = whole, mode 0 radial / 1 top-down);
        /// darkAlpha &lt; 1 makes the dark fill see-through (the seal).</summary>
        public static void Set(SpriteRenderer r, MaterialPropertyBlock blk, float alpha, float reveal = 1f, float mode = 0f, float dissolve = 0f, float topFade = 0f, float glow = 0f, float darkAlpha = 1f)
        {
            r.color = new Color(1f, 1f, 1f, Mathf.Clamp01(alpha));
            r.GetPropertyBlock(blk);
            blk.SetTexture(TexId, r.sprite.texture);
            blk.SetFloat(RevealId, Mathf.Clamp01(reveal)); blk.SetFloat(ModeId, mode); blk.SetFloat(DissolveId, Mathf.Clamp01(dissolve));
            blk.SetFloat(TopFadeId, topFade); blk.SetFloat(GlowId, glow); blk.SetFloat(DarkAlphaId, darkAlpha);
            r.SetPropertyBlock(blk);
        }

        public static float Smooth(float x) { x = Mathf.Clamp01(x); return x * x * (3f - 2f * x); }
    }
}
