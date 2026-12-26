using UnityEngine;

namespace ZenoniaProto
{
    /// <summary>
    /// BM02 Astral Lance, Hybrid VFX (23/12/2026, plans/261223-0041-battlemage-hybrid-vfx): loads the hand-painted pieces cut from ChatGPT's sheet
    /// (Resources/Sprites/classes/wizard/skills/astral-kin/astral-lance/hybrid/t01..t07) and the shared shader Shaders/AstralLanceSprite, builds the
    /// sprites (pivots measured on the PNGs) and the helpers every Astral Lance class uses (SpriteRenderer, particle systems).
    /// `--lance-old` on the command line keeps the old all-shader picture (BattlemageAstralLanceFx old path), same idea as `--cleave-a`.
    /// </summary>
    public static class BattlemageAstralLanceArt
    {
        /// <summary>Visible hero height incl. ears in world units (BattlemageLook.H = BodyUnits 20.5 is only the body; the cat measures ~38 = 2.4 tiles).
        /// The painted pieces of the user's 23/12 feedback are sized in these: spear 2.75 x, tail 1.6 -> 4 x.</summary>
        public const float HeroH = 38f;

        const string Dir ="Sprites/classes/wizard/skills/astral-kin/astral-lance/hybrid/";

        public static Material Mat { get; private set; }               // sprite material (SpriteRenderer + MaterialPropertyBlock)
        public static Sprite Spear, Trail, Crescent, Ring, Impact;      // T01 (pivot = tip), T02 (pivot = head end), T03, T04, T05 (pivot = centre)
        public static Material StarMat, ShardMat;                       // particle materials (T06 gold star, T07 crystal shard)
        public static float SpearAspect, TrailAspect;                   // texture width / height

        static int mode = -1;
        static bool tried;

        /// <summary>The painted picture is production; only `--lance-old` (or a missing asset) draws the old shader picture.</summary>
        public static bool UseOld
        {
            get
            {
                if (mode < 0)
                {
                    string[] a = Bootstrap.LaunchArgs ?? System.Environment.GetCommandLineArgs();
                    mode = System.Array.IndexOf(a, "--lance-old") >= 0 ? 1 : 0;
                }
                return mode == 1 || !Ready;
            }
        }

        public static bool Ready
        {
            get
            {
                if (!tried)
                {
                    tried = true;
                    Shader s = Resources.Load<Shader>("Shaders/AstralLanceSprite");
                    Texture2D t1 = Tex("t01-lance-body"), t2 = Tex("t02-lance-trail"), t3 = Tex("t03-celestial-crescent"), t4 = Tex("t04-orbit-ring"),
                        t5 = Tex("t05-pierce-impact"), t6 = Tex("t06-gold-star"), t7 = Tex("t07-crystal-shard");
                    if (s != null && s.isSupported && t1 && t2 && t3 && t4 && t5 && t6 && t7)
                    {
                        Mat = new Material(s) { name = "BmAstralLanceSprite", hideFlags = HideFlags.DontSave };
                        Mat.SetTexture("_NoiseTex", BattlemageArcaneCleaveNoiseTexture.Get);
                        // pivots measured on the PNGs: spear tip at (0.99, 0.52); tail head end at (0.97, 0.45); the rest centred
                        Spear = Make(t1, 0.99f, 0.52f);
                        Trail = Make(t2, 0.97f, 0.45f);
                        Crescent = Make(t3, 0.5f, 0.5f);
                        Ring = Make(t4, 0.5f, 0.5f);
                        Impact = Make(t5, 0.5f, 0.5f);
                        SpearAspect = (float)t1.width / t1.height; TrailAspect = (float)t2.width / t2.height;
                        StarMat = new Material(Mat) { name = "BmAstralLanceStar", mainTexture = t6 };
                        ShardMat = new Material(Mat) { name = "BmAstralLanceShard", mainTexture = t7 };
                    }
                    else Debug.LogWarning("[ZenoniaProto] Astral Lance: AstralLanceSprite shader or hybrid sprites missing, using the old picture");
                }
                return Mat != null;
            }
        }

        static Texture2D Tex(string name) { return Resources.Load<Texture2D>(Dir + name); }

        /// <summary>Sprite 1 world unit wide (scale it to the size wanted), FullRect so the shader's uv runs 0..1 over the picture.</summary>
        static Sprite Make(Texture2D t, float pivotU, float pivotV)
        {
            return Sprite.Create(t, new Rect(0, 0, t.width, t.height), new Vector2(pivotU, pivotV), t.width, 0, SpriteMeshType.FullRect);
        }

        /// <summary>A SpriteRenderer of painted `sprite` under `parent` (order = FeelConfig.FxOrder + order); drive it through `block`.</summary>
        public static SpriteRenderer Renderer(Transform parent, string name, Sprite sprite, int order)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            sr.sharedMaterial = Mat;
            sr.sortingOrder = FeelConfig.FxOrder + order;
            return sr;
        }

        static readonly int RevealId = Shader.PropertyToID("_Reveal"), RevDirId = Shader.PropertyToID("_RevDir"), DissolveId = Shader.PropertyToID("_Dissolve"),
            FlashId = Shader.PropertyToID("_Flash"), FlowAId = Shader.PropertyToID("_FlowAlpha"), FlowOId = Shader.PropertyToID("_FlowOffset"),
            MainId = Shader.PropertyToID("_MainTex");

        /// <summary>Pushes the shader values to `sr` (alpha = tint alpha, colour stays white: the painting's own colours).</summary>
        public static void Apply(SpriteRenderer sr, MaterialPropertyBlock b, float reveal, float revDir, float dissolve, float flash, float flowAlpha, float flowOffset, float alpha)
        {
            sr.GetPropertyBlock(b);
            b.SetTexture(MainId, sr.sprite.texture);
            b.SetFloat(RevealId, reveal); b.SetFloat(RevDirId, revDir); b.SetFloat(DissolveId, dissolve);
            b.SetFloat(FlashId, flash); b.SetFloat(FlowAId, flowAlpha); b.SetFloat(FlowOId, flowOffset);
            sr.SetPropertyBlock(b);
            sr.color = new Color(1f, 1f, 1f, alpha);
        }

        /// <summary>World-space ParticleSystem fed by hand (Emit): painted star / shard with fade in, shrink out, drag. Sizes are quad sizes in world units.</summary>
        public static ParticleSystem Particles(Transform parent, string name, Material m, int max, int order)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main;
            main.playOnAwake = false; main.loop = false; main.duration = 1f; main.maxParticles = max;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            var em = ps.emission; em.enabled = false;
            var shape = ps.shape; shape.enabled = false;
            var drag = ps.limitVelocityOverLifetime; drag.enabled = true; drag.drag = 2.2f; drag.limit = 1e4f;
            var col = ps.colorOverLifetime; col.enabled = true;
            var g = new Gradient();
            g.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                      new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.1f), new GradientAlphaKey(0.85f, 0.6f), new GradientAlphaKey(0f, 1f) });
            col.color = new ParticleSystem.MinMaxGradient(g);
            var size = ps.sizeOverLifetime; size.enabled = true;
            size.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(new Keyframe(0f, 0.55f), new Keyframe(0.15f, 1f), new Keyframe(1f, 0.25f)));
            var rot = ps.rotationOverLifetime; rot.enabled = true; rot.z = new ParticleSystem.MinMaxCurve(-2.5f, 2.5f);
            var r = go.GetComponent<ParticleSystemRenderer>();
            r.sharedMaterial = m; r.renderMode = ParticleSystemRenderMode.Billboard;
            r.sortingOrder = FeelConfig.FxOrder + order;
            ps.Play();
            return ps;
        }

        public static void Emit(ParticleSystem ps, Vector3 at, Vector3 vel, float size, float life, float alpha, float rotationDeg)
        {
            if (ps == null) return;
            ps.Emit(new ParticleSystem.EmitParams
            {
                position = at, velocity = vel, startSize = size, startLifetime = life, startColor = new Color(1f, 1f, 1f, alpha), rotation = rotationDeg
            }, 1);
        }

        public static float Smooth(float x) { x = Mathf.Clamp01(x); return x * x * (3f - 2f * x); }
    }
}
