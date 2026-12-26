using UnityEngine;

namespace ZenoniaProto
{
    /// <summary>
    /// BM01 Arcane Cleave, 22/12/2026 (user: "đừng tự vẽ hình lưỡi liềm bằng công thức toán học nữa"): the hand-painted crescent
    /// (Resources/Sprites/classes/wizard/skills/astral-kin/arcane-cleave/vfx-crescent-blade.png) on a SpriteRenderer with
    /// Shaders/ArcaneCleaveSpriteSwipe, its colours untouched, animated only through shader values:
    ///   _SwipeProgress 0 -> 1 over SwipeMs (ease-out) from t0: the crescent appears round its arc from one end to the other;
    ///   _GlowIntensity: 0.3 while it swipes, flash 1.2 at the hit, back to 0 over 140 ms (2.6 washed the whole blade white under Bloom);
    ///   _DissolveAmount 0 -> 1 from hit + 60 ms over DissolveMs: the tail erodes into energy strands, then the rest.
    /// Placement: sprite pivot = the painted circle centre (measured on the PNG: uv 0.0007, 0.465; arc -82..82 deg; outer edge 0.54 of the
    /// height), the pivot sits on the caster's chest, the convex side (+x of the sprite) turned to the aim; a parent squashes y by
    /// ClericLightFx.Squash on the flat view (ground ellipse like every arc), 2.5D maps: real plane + lift along the billboard up axis.
    /// The same values can be keyed in an Animation clip on the material properties instead of code.
    /// </summary>
    public sealed class BattlemageArcaneCleaveSpriteSwipe : MonoBehaviour
    {
        // Plan C3 (`hybrid`, ChatGPT pham tan bm01-a-vs-c2-pham-tan.txt §3) keeps A's own painted crescent WITH its stars (C2's star-less
        // BodyClean read weaker than A) and moves it: radius 75 % -> 115 % (170-330 ms) and +10 % while dissolving, arc turned 30 deg onto the
        // aim, thickness 60 % -> 115 % (300 ms) -> 45 % (540 ms) via _Thick, energy flow overlay 0.42 scrolling 3.2 UV/s.
        const string Art = "Sprites/classes/wizard/skills/astral-kin/arcane-cleave/vfx-crescent-blade";
        const float PivotU = 0.0007f, PivotV = 0.465f, OuterR = 0.54f;
        public const float SwipeMs = 110f, DissolveMs = 300f;

        static Material mat;
        static Sprite sprite;
        static bool tried;

        ClericLightFx host;
        SpriteRenderer sr;
        MaterialPropertyBlock block;
        float t0, hitMs, aimDeg, lift;
        int order;
        bool hybrid;
        float baseScale, flowOffset, lastAge;

        static readonly int ThickId = Shader.PropertyToID("_Thick"), FlowScrollId = Shader.PropertyToID("_FlowScroll"), FlowOffsetId = Shader.PropertyToID("_FlowOffset");
        static readonly int SwipeId = Shader.PropertyToID("_SwipeProgress"), DissolveId = Shader.PropertyToID("_DissolveAmount"),
            GlowId = Shader.PropertyToID("_GlowIntensity"), MainTexId = Shader.PropertyToID("_MainTex"),
            FlowId = Shader.PropertyToID("_FlowTex"), FlowAlphaId = Shader.PropertyToID("_FlowAlpha"),
            BrightLoId = Shader.PropertyToID("_BrightLo"), DissolveDirId = Shader.PropertyToID("_DissolveDir");

        public static bool Ready
        {
            get
            {
                if (!tried)
                {
                    tried = true;
                    Shader s = Resources.Load<Shader>("Shaders/ArcaneCleaveSpriteSwipe");
                    Texture2D tex = Resources.Load<Texture2D>(Art);
                    if (s != null && s.isSupported && tex != null)
                    {
                        mat = new Material(s) { name = "BmCleaveSpriteSwipe", hideFlags = HideFlags.DontSave };
                        mat.SetTexture("_NoiseTex", BattlemageArcaneCleaveNoiseTexture.Get);
                        mat.SetFloat("_Aspect", (float)tex.width / tex.height);
                        mat.SetVector("_Center", new Vector4(PivotU, PivotV, 0f, 0f));
                        sprite = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(PivotU, PivotV), tex.height, 0, SpriteMeshType.FullRect);
                    }
                    else Debug.LogWarning("[ZenoniaProto] Arcane Cleave: ArcaneCleaveSpriteSwipe shader or crescent sprite missing");
                }
                return mat != null;
            }
        }

        /// <summary>Spawns the painted swipe on `host` at host time `t0` (ms); `hitMs` = hit flash time, `reach` = outer edge radius (units).
        /// `hybrid` = plan C3: A's sprite expanding / turning / breathing in thickness, flow overlay 0.42, swipe 140 ms (reveal ends at the hit),
        /// 30 ms hit flash, directional dissolve 330 -> 540 ms.</summary>
        public static BattlemageArcaneCleaveSpriteSwipe Spawn(ClericLightFx host, float t0, float hitMs, float aimDeg, float reach, float lift, int order, bool hybrid = false)
        {
            if (host == null || !Ready) return null;
            var root = new GameObject("BmCleaveSpriteSwipe");
            root.transform.SetParent(host.transform, false);
            var s = root.AddComponent<BattlemageArcaneCleaveSpriteSwipe>();
            s.host = host; s.t0 = t0; s.hitMs = hitMs; s.aimDeg = aimDeg; s.lift = lift; s.order = order; s.hybrid = hybrid;
            var body = new GameObject("Blade");
            body.transform.SetParent(root.transform, false);
            body.transform.localRotation = Quaternion.Euler(0f, 0f, aimDeg); // sprite +x (convex side) -> aim
            float k = reach / OuterR;                                         // sprite is 1 unit tall at scale 1 (ppu = height)
            s.baseScale = k;
            body.transform.localScale = new Vector3(k, k, 1f);
            s.sr = body.AddComponent<SpriteRenderer>();
            s.sr.sprite = sprite;
            s.sr.sharedMaterial = mat;
            s.sr.enabled = false;
            s.block = new MaterialPropertyBlock();
            return s;
        }

        void LateUpdate()
        {
            if (host == null) { Destroy(gameObject); return; }
            // C4 (bm01-c3-hold-pham-tan.txt, user: "C3 nên giữ hiệu ứng lâu lại 1 tí"): full shape held 300 -> 450 ms, dissolve 450 -> 680 ms
            float age = host.AgeMs, dStart = hybrid ? hitMs + 150f : hitMs + 60f, dMs = hybrid ? 230f : DissolveMs, swipeMs = hybrid ? hitMs - t0 : SwipeMs;
            if (age > dStart + dMs + 20f) { Destroy(gameObject); return; }

            Vector2 at = host.Anchor;
            bool deep = ClericLightFx.Deep;
            transform.rotation = Quaternion.identity;
            transform.localScale = new Vector3(1f, deep ? 1f : ClericLightFx.Squash, 1f);
            transform.position = deep ? new Vector3(at.x, at.y, 0f) + View25D.Tilt * new Vector3(0f, lift * ClericLightFx.PictureRise, 0f)
                                      : new Vector3(at.x, at.y + lift, 0f);

            bool on = FeelConfig.FxOn && age >= t0;
            sr.enabled = on;
            if (!on) return;

            float a = aimDeg * Mathf.Deg2Rad;
            Vector2 dir = new Vector2(Mathf.Cos(a), Mathf.Sin(a)), upScreen = deep ? View25D.GroundForward : Vector2.up;
            sr.sortingOrder = Vector2.Dot(dir, upScreen) > 0.35f ? GameConfig.OrderBase(at.y) - 3 + Mathf.Min(order, 2) : FeelConfig.FxOrder - 20 + order;

            float u = Mathf.Clamp01((age - t0) / swipeMs);
            float swipe = hybrid ? u * u * (3f - 2f * u) : 1f - (1f - u) * (1f - u); // C1: smoothstep, ~30 % at 0.20 s, full at the hit
            float glow = age < hitMs ? 0.3f
                : hybrid ? (age < hitMs + 30f ? 0.96f : Mathf.Lerp(0.96f, 0f, Mathf.Clamp01((age - hitMs - 30f) / 60f))) // C1: 30 ms flash, C2: x0.8
                : Mathf.Lerp(1.2f, 0f, Mathf.Clamp01((age - hitMs) / 140f));
            float dissolve = Mathf.Clamp01((age - dStart) / dMs);
            sr.GetPropertyBlock(block);
            block.SetTexture(MainTexId, sprite.texture);
            if (hybrid)
            {
                // C3 motion: radius 75 % -> 115 % over 170-330 ms (smoothstep = eases out into the hold), turned 30 deg onto the aim;
                // C4: locked 330-450 ms, +5 % while dissolving; thickness 0.6 -> 1.15 (300 ms), held to 450, -> 0.45 at 680
                float m = Smooth((age - 170f) / 160f), r = Mathf.Lerp(0.75f, 1.15f, m) + 0.05f * dissolve;
                float thick = age < 300f ? Mathf.Lerp(0.6f, 1.15f, Smooth((age - t0) / (300f - t0))) : Mathf.Lerp(1.15f, 0.45f, Smooth((age - dStart) / dMs));
                sr.transform.localScale = new Vector3(baseScale * r, baseScale * r, 1f);
                sr.transform.localRotation = Quaternion.Euler(0f, 0f, aimDeg + 30f * (1f - m));
                block.SetFloat(ThickId, thick);
                // energy flow: fast and strong while it swings (3.2 UV/s, 0.42), calm during the hold so the painted stars read (1.35 UV/s, 0.28)
                float calm = Smooth((age - 300f) / 30f);
                flowOffset -= Mathf.Lerp(3.2f, 1.35f, calm) * Mathf.Max(0f, age - lastAge) * 0.001f;
                lastAge = age;
                if (BattlemageArcaneCleaveMeshFx.Flow != null)
                {
                    block.SetTexture(FlowId, BattlemageArcaneCleaveMeshFx.Flow);
                    block.SetFloat(FlowAlphaId, Mathf.Lerp(0.42f, 0.28f, calm)); block.SetFloat(FlowScrollId, 0f); block.SetFloat(FlowOffsetId, flowOffset);
                }
                block.SetFloat(BrightLoId, 0.76f); block.SetFloat(DissolveDirId, 1f); // C2: flash width x0.85, directional dissolve
            }
            if (hybrid && BattlemageArcaneCleaveMeshFx.ParticlesOnly) sr.enabled = false;      // `--cleave-particles-only` debug capture
            block.SetFloat(SwipeId, swipe);
            block.SetFloat(GlowId, glow * (host.Lod == FxTier.Far ? 0.5f : 1f));
            block.SetFloat(DissolveId, dissolve);
            sr.SetPropertyBlock(block);
        }

        /// <summary>The painted body's renderer (C3 wisps ride on its transform: BattlemageArcaneCleaveMeshLayer.AttachTo).</summary>
        public SpriteRenderer Blade { get { return sr; } }

        static float Smooth(float x) { x = Mathf.Clamp01(x); return x * x * (3f - 2f * x); }
    }
}
