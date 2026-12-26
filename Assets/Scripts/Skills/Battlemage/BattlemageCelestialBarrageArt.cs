using UnityEngine;

namespace ZenoniaProto
{
    /// <summary>
    /// BM07 Celestial Barrage, Hybrid VFX (23/12/2026, plans/261223-0041-battlemage-hybrid-vfx): loads the hand-painted pieces cut from ChatGPT's sheet
    /// (Resources/Sprites/classes/wizard/skills/astral-kin/celestial-barrage/hybrid/t01..t07) with the shared shader Shaders/CelestialBarrageSprite.
    /// Every sprite is 1 unit TALL (ppu = height) so a piece is sized with SetSize(w, h) whatever its aspect; pivots measured on the PNGs.
    /// `--barrage-old` on the command line keeps the old all-light-toolkit picture (BattlemageCelestialBarrageFx old path), like `--cleave-a`.
    /// </summary>
    public static class BattlemageCelestialBarrageArt
    {
        const string Dir = "Sprites/classes/wizard/skills/astral-kin/celestial-barrage/hybrid/";

        public static Material Mat { get; private set; }                       // sprite material (SpriteRenderer + MaterialPropertyBlock)
        public static Sprite Star, Orbit, Tail, Seal, Impact, Ring;            // T01 (centre), T02, T03 (pivot = tip), T04, T05 (pivot = ground ring), T06
        public static float StarAspect, OrbitAspect, TailAspect, SealAspect, ImpactAspect, RingAspect; // texture width / height
        public static Material ShardMat;                                       // particle material (T07 gold shard star)

        // V2 "Astral Meteor Storm" (23/12/2026, user: "đơn điệu, chưa lực"; ChatGPT pham tan bm07-barrage-fix-pham-tan.txt, sheet
        // BM07_CelestialBarrage_Components_V2-chatgpt.png cut to hybrid/v2/): M01 meteor head (star at the bottom, flames up), M02 tail (pivot = bottom tip),
        // M03 compression V (pivot = V tip), M04 ground splash (pivot = bottom centre), M05 shockwave + M07 / M08 seal (painted squashed: SetRound), M06 fragment
        public static Sprite MHead, MTail, MCompress, MSplash, MShock, MSealOuter, MSealInner;
        public static float MHeadAspect, MTailAspect, MCompressAspect, MSplashAspect, MShockAspect, MSealOuterAspect, MSealInnerAspect;
        public static Material FragmentMat;                                    // particle material (M06 astral fragment)

        static int mode = -1, v1Mode = -1;
        static bool tried, triedV2;

        /// <summary>V2 meteors / splash / seal (default); `--barrage-v1` keeps the first hybrid picture (StarFx + T04 seal).</summary>
        public static bool UseV2
        {
            get
            {
                if (v1Mode < 0) v1Mode = System.Array.IndexOf(Bootstrap.LaunchArgs ?? System.Environment.GetCommandLineArgs(), "--barrage-v1") >= 0 ? 1 : 0;
                if (!triedV2 && Ready)
                {
                    triedV2 = true;
                    const string V = "v2/";
                    Texture2D h = Tex(V + "m01-meteor-head"), tl = Tex(V + "m02-meteor-tail"), c = Tex(V + "m03-compression-burst"), sp = Tex(V + "m04-impact-splash"),
                        sh = Tex(V + "m05-shockwave-ring"), fr = Tex(V + "m06-astral-fragment"), so = Tex(V + "m07-seal-outer"), si = Tex(V + "m08-seal-inner");
                    if (h && tl && c && sp && sh && fr && so && si)
                    {
                        MHead = Make(h, 0.5f, 0.28f);        // the gold star in the lower part of the painting
                        MTail = Make(tl, 0.5f, 0.02f);       // bottom tip = where the head sits
                        MCompress = Make(c, 0.5f, 0.02f);    // V tip
                        MSplash = Make(sp, 0.5f, 0.06f);     // bottom centre on the ground
                        MShock = Make(sh, 0.5f, 0.5f);
                        MSealOuter = Make(so, 0.5f, 0.5f);
                        MSealInner = Make(si, 0.5f, 0.5f);
                        MHeadAspect = Aspect(h); MTailAspect = Aspect(tl); MCompressAspect = Aspect(c); MSplashAspect = Aspect(sp);
                        MShockAspect = Aspect(sh); MSealOuterAspect = Aspect(so); MSealInnerAspect = Aspect(si);
                        FragmentMat = new Material(Mat) { name = "BmBarrageFragment", mainTexture = fr };
                    }
                    else Debug.LogWarning("[ZenoniaProto] Celestial Barrage: V2 pieces missing, using the first hybrid picture");
                }
                return v1Mode == 0 && FragmentMat != null;
            }
        }

        /// <summary>The painted picture is production; only `--barrage-old` (or a missing asset) draws the old picture.</summary>
        public static bool UseOld
        {
            get
            {
                if (mode < 0)
                {
                    string[] a = Bootstrap.LaunchArgs ?? System.Environment.GetCommandLineArgs();
                    mode = System.Array.IndexOf(a, "--barrage-old") >= 0 ? 1 : 0;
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
                    Shader s = Resources.Load<Shader>("Shaders/CelestialBarrageSprite");
                    Texture2D t1 = Tex("t01-summon-star"), t2 = Tex("t02-celestial-orbit"), t3 = Tex("t03-meteor-tail"), t4 = Tex("t04-target-seal"),
                        t5 = Tex("t05-star-impact"), t6 = Tex("t06-impact-ring"), t7 = Tex("t07-star-shard");
                    if (s != null && s.isSupported && t1 && t2 && t3 && t4 && t5 && t6 && t7)
                    {
                        Mat = new Material(s) { name = "BmBarrageSprite", hideFlags = HideFlags.DontSave };
                        Mat.SetTexture("_NoiseTex", BattlemageArcaneCleaveNoiseTexture.Get);
                        Star = Make(t1, 0.53f, 0.5f);     // star centre
                        Orbit = Make(t2, 0.5f, 0.5f);
                        Tail = Make(t3, 0.5f, 0.02f);     // sharp point DOWN at the bottom = where the star sits
                        Seal = Make(t4, 0.5f, 0.5f);      // painted squashed: callers size it 1:1 round (SetRound)
                        Impact = Make(t5, 0.5f, 0.19f);   // pivot on the centre of the ground ring under the burst
                        Ring = Make(t6, 0.5f, 0.5f);      // painted squashed too
                        StarAspect = Aspect(t1); OrbitAspect = Aspect(t2); TailAspect = Aspect(t3);
                        SealAspect = Aspect(t4); ImpactAspect = Aspect(t5); RingAspect = Aspect(t6);
                        ShardMat = new Material(Mat) { name = "BmBarrageShard", mainTexture = t7 };
                    }
                    else Debug.LogWarning("[ZenoniaProto] Celestial Barrage: CelestialBarrageSprite shader or hybrid sprites missing, using the old picture");
                }
                return Mat != null;
            }
        }

        static Texture2D Tex(string name) { return Resources.Load<Texture2D>(Dir + name); }
        static float Aspect(Texture2D t) { return (float)t.width / t.height; }

        /// <summary>1 unit tall, FullRect so the shader's uv runs 0..1 over the picture.</summary>
        static Sprite Make(Texture2D t, float pivotU, float pivotV)
        {
            return Sprite.Create(t, new Rect(0, 0, t.width, t.height), new Vector2(pivotU, pivotV), t.height, 0, SpriteMeshType.FullRect);
        }

        /// <summary>A SpriteRenderer of painted `sprite` under `parent` (order = FeelConfig.FxOrder + order).</summary>
        public static SpriteRenderer Renderer(Transform parent, string name, Sprite sprite, int order)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            sr.sharedMaterial = Mat;
            sr.sortingOrder = FeelConfig.FxOrder + order;
            sr.enabled = false;
            return sr;
        }

        /// <summary>World size w x h of a piece of texture aspect `aspect` (sprites are 1 unit tall).</summary>
        public static void SetSize(Transform t, float aspect, float w, float h) { t.localScale = new Vector3(w / aspect, h, 1f); }

        /// <summary>A painted-squashed piece (T04 / T06) restored to a 1:1 round shape of `diameter`.</summary>
        public static void SetRound(Transform t, float aspect, float diameter) { t.localScale = new Vector3(diameter / aspect, diameter, 1f); }

        static readonly int DissolveId = Shader.PropertyToID("_Dissolve"), DissolveTopId = Shader.PropertyToID("_DissolveTop"), FlashId = Shader.PropertyToID("_Flash"),
            FlowAId = Shader.PropertyToID("_FlowAlpha"), FlowOId = Shader.PropertyToID("_FlowOffset"), MainId = Shader.PropertyToID("_MainTex");

        /// <summary>Pushes the shader values to `sr` (tint = white with `alpha`: the painting's own colours).</summary>
        public static void Apply(SpriteRenderer sr, MaterialPropertyBlock b, float dissolve, float dissolveTop, float flash, float flowAlpha, float flowOffset, float alpha)
        {
            sr.GetPropertyBlock(b);
            b.SetTexture(MainId, sr.sprite.texture);
            b.SetFloat(DissolveId, dissolve); b.SetFloat(DissolveTopId, dissolveTop);
            b.SetFloat(FlashId, flash); b.SetFloat(FlowAId, flowAlpha); b.SetFloat(FlowOId, flowOffset);
            sr.SetPropertyBlock(b);
            sr.color = new Color(1f, 1f, 1f, alpha);
        }

        /// <summary>World-space ParticleSystem fed by hand (Emit): painted gold shard with fade in, shrink out, drag.</summary>
        public static ParticleSystem Particles(Transform parent, string name, int max, int order)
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
            var drag = ps.limitVelocityOverLifetime; drag.enabled = true; drag.drag = 1.8f; drag.limit = 1e4f;
            var col = ps.colorOverLifetime; col.enabled = true;
            var g = new Gradient();
            g.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                      new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.1f), new GradientAlphaKey(0.85f, 0.6f), new GradientAlphaKey(0f, 1f) });
            col.color = new ParticleSystem.MinMaxGradient(g);
            var size = ps.sizeOverLifetime; size.enabled = true;
            size.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(new Keyframe(0f, 0.6f), new Keyframe(0.15f, 1f), new Keyframe(1f, 0.2f)));
            var rot = ps.rotationOverLifetime; rot.enabled = true; rot.z = new ParticleSystem.MinMaxCurve(-2.5f, 2.5f);
            var r = go.GetComponent<ParticleSystemRenderer>();
            r.sharedMaterial = ShardMat; r.renderMode = ParticleSystemRenderMode.Billboard;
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
