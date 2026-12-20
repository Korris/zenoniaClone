using System.Collections.Generic;
using UnityEngine;

namespace ZenoniaProto
{
    /// <summary>
    /// Art of the Warrior's INFERNO CRASH V2: the painted atlas (ChatGPT pieces sheet cut by Tools/build-inferno-crash-atlas.py to
    /// Resources/Sprites/classes/warrior/fx/inferno-crash/inferno-crash-atlas.png), its UV rects, the shader kinds of Resources/Shaders/InfernoCrash.shader
    /// and the flying particles (embers, coal chips, ash smoke) that are drawn as quads of the same batch with closed-form motion (no ParticleSystem:
    /// one draw call, deterministic, nothing allocated while casting).
    /// </summary>
    internal static class InfernoCrashArt
    {
        /// <summary>Kinds read by InfernoCrash.shader (uv0.z).</summary>
        public const float Painted = 1, Mote = 3, Slash = 7, Ring = 8, Crack = 9, Runes = 10, Scorch = 11, Flash = 12, Trail = 13, RingFire = 14, Burst = 15, Glow = 16, Wisp = 17, Flip = 18, FlipAdd = 19;

        /// <summary>V5 "Ember Shockwave" flipbook sheets in the 3x3 atlas (Tools/build-inferno-flipbook-atlas.py, ChatGPT 20/12/2026), all one-shot 4x4.</summary>
        public const int LeapTrail = 0, Shockwave = 1, ImpactBurst = 2, Crescent = 3, Rising = 4, FinalRing = 5, SnowDust = 6, Steam = 7, Embers = 8;

        /// <summary>Atlas rect (left, bottom, right, top) of frame `frame` (0..15, read left to right, top to bottom) of flipbook sheet `sheet`.</summary>
        public static Vector4 FrameRect(int sheet, int frame)
        {
            const float S = 1f / 3f, C = S / 4f;
            frame = Mathf.Clamp(frame, 0, 15);
            float left = (sheet % 3) * S + (frame % 4) * C, top = 1f - ((sheet / 3) * S + (frame / 4) * C);
            return new Vector4(left, top - C, left + C, top);
        }

        // Atlas rects (left, bottom, right, top) and aspect (w / h) of each piece, printed by the atlas tool.
        public static readonly Vector4 LaunchUv = new Vector4(.0146f, .6748f, .2354f, .9922f), TrailUv = new Vector4(.2539f, .6768f, .4961f, .9902f),
            SlashUv = new Vector4(.5039f, .7393f, .7461f, .9287f), ImpactUv = new Vector4(.7539f, .7578f, .9961f, .9102f),
            WaveUv = new Vector4(.0039f, .4219f, .2461f, .5791f), FissureUv = new Vector4(.2539f, .4062f, .4961f, .5947f),
            TongueUv = new Vector4(.5176f, .3418f, .7319f, .6592f), BurstUv = new Vector4(.7817f, .3418f, .9678f, .6592f),
            CrownUv = new Vector4(.0039f, .0117f, .2461f, .3232f), EmberUv = new Vector4(.3247f, .0439f, .4253f, .2920f),
            ChipUv = new Vector4(.5684f, .0518f, .6816f, .2842f), SmokeUv = new Vector4(.7954f, .0088f, .9541f, .3262f);
        public const float LaunchAsp = 1.391f, TrailAsp = 1.545f, SlashAsp = 2.557f, ImpactAsp = 3.179f, WaveAsp = 3.081f, FissureAsp = 2.570f,
            TongueAsp = 1.351f, BurstAsp = 1.172f, CrownAsp = 1.555f, EmberAsp = .811f, ChipAsp = .975f, SmokeAsp = 1f;

        static Shader shader;
        static Texture2D atlas;

        /// <summary>Loads shader + atlas ahead of the first cast (class spawn) so the cast never hitches; false when either is missing.</summary>
        public static bool Load()
        {
            if (!NetMode.RendersFx) return false;
            if (shader == null) shader = Resources.Load<Shader>("Shaders/InfernoCrash");
            if (atlas == null) atlas = Resources.Load<Texture2D>("Sprites/classes/warrior/fx/inferno-crash/inferno-flipbook-atlas");
            return shader != null && shader.isSupported && atlas != null;
        }

        /// <summary>Draws every shader kind once, invisibly (alpha ~0), in front of the camera for 3 frames at class spawn: the first cast hitched ~180 ms
        /// compiling the shader variant and uploading the atlas on its first real draw.</summary>
        public static void Warm()
        {
            if (!NetMode.RendersFx) return;
            new GameObject("InfernoCrash warm-up").AddComponent<Warmup>();
        }

        /// <summary>Waits until a camera exists, then draws every shader kind (flipbook, additive, ring, ...) invisibly for 3 frames at the camera centre, so the
        /// shader variant, the 2048 atlas upload and the quad meshes are all paid for at class spawn, not on the first cast (which hitched 110-180 ms).</summary>
        sealed class Warmup : MonoBehaviour
        {
            ClericRiteQuads q;
            Material m;
            int frames;

            void LateUpdate()
            {
                Camera cam = Camera.main;
                if (cam == null) return;
                if (q == null)
                {
                    m = Make();
                    if (m == null) { Destroy(gameObject); return; }
                    transform.position = new Vector3(cam.transform.position.x, cam.transform.position.y, 0f);
                    q = new ClericRiteQuads(transform, m, 16, FeelConfig.FxOrder - 30);
                    float[] kinds = { Flip, FlipAdd, Mote, Ring, Crack, Runes, Flash, Trail, Glow };
                    for (int i = 0; i < kinds.Length; i++) q.Tile(i, kinds[i], FrameRect(i % 9, 5));
                    q.Seal();
                    for (int i = 0; i < kinds.Length; i++) q.Draw(i, transform.position, 16f, 16f, 0f, .02f);
                    q.Upload();
                    m.SetVector("_Geo", Vector4.one); m.SetVector("_Geo2", Vector4.one); m.SetVector("_Fire", Vector4.one);
                }
                if (++frames >= 3) { Destroy(q.mesh); Destroy(m); Destroy(gameObject); }
            }
        }

        /// <summary>A new material for one cast (its _Clock belongs to that cast), or null when the art is missing.</summary>
        public static Material Make()
        {
            if (!Load()) return null;
            return new Material(shader) { mainTexture = atlas };
        }

        public static float Ease(float x) { return Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(x)); }
        public static float Out(float x) { x = Mathf.Clamp01(x); return 1f - (1f - x) * (1f - x) * (1f - x); }
        /// <summary>Ease-out with an overshoot (a flame pops up out of the ground with a little bounce).</summary>
        public static float Back(float x) { x = Mathf.Clamp01(x) - 1f; return 1f + 2.70158f * x * x * x + 1.70158f * x * x; }
    }

    /// <summary>
    /// Flying bits of the rite (embers, coal chips, ash smoke): all spawned (with their closed-form motion) when the rite is built, the crowd tier
    /// decides how many survive, then every frame each live one is placed on a quad of the shared batch. p = p0 + v s + g s^2 / 2.
    /// </summary>
    internal sealed class InfernoCrashParticles
    {
        public enum Kind { Mote, Spark, Ember, Chip, Smoke }

        struct Bit { public float T0, Life, G, S0, S1, Spin, Alpha, Variant, Drag; public Vector2 P0, V; public Kind K; public float Rot; }

        readonly List<Bit> bits = new List<Bit>(160);
        readonly float keep;
        ClericRiteQuads quads;
        int first;

        /// <summary>keep = share of spawned bits that survive (1 own, ~0.5 party, ~0.2 strangers: particles are cut before alpha).</summary>
        public InfernoCrashParticles(float keep) { this.keep = keep; }

        public int Count { get { return bits.Count; } }

        /// <summary>A bit born at t0 ms at p0, lasting life ms; v in units / s, g in units / s^2 (negative = falls); size s0 -> s1 units.</summary>
        public void Add(Kind k, float t0, float life, Vector2 p0, Vector2 v, float g, float s0, float s1, float alpha, float variant = 0f, float spin = 0f, float drag = 0f)
        {
            if (k == Kind.Smoke || Random.value > keep) return;      // V4: no painted debris / smoke any more
            if (k == Kind.Ember || k == Kind.Chip) { k = Kind.Spark; s0 *= .6f; variant = Mathf.Max(variant, .35f); }
            bits.Add(new Bit { K = k, T0 = t0, Life = life, P0 = p0, V = v, G = g, S0 = s0, S1 = s1, Alpha = alpha, Variant = variant, Spin = spin, Drag = drag, Rot = Random.value * 6.28f });
        }

        /// <summary>Gives each bit a quad of `q` from index `firstQuad` (call after all Add, before q.Seal).</summary>
        public void Attach(ClericRiteQuads q, int firstQuad)
        {
            quads = q; first = firstQuad;
            for (int i = 0; i < bits.Count; i++)
            {
                switch (bits[i].K)
                {
                    case Kind.Mote: case Kind.Spark: q.Tile(first + i, InfernoCrashArt.Mote); break;
                    case Kind.Ember: q.Tile(first + i, InfernoCrashArt.Painted, InfernoCrashArt.EmberUv); break;
                    case Kind.Chip: q.Tile(first + i, InfernoCrashArt.Painted, InfernoCrashArt.ChipUv); break;
                    default: q.Tile(first + i, InfernoCrashArt.Painted, InfernoCrashArt.SmokeUv); break;
                }
            }
        }

        public void Draw(float tMs, float dim)
        {
            for (int i = 0; i < bits.Count; i++)
            {
                Bit b = bits[i];
                float u = (tMs - b.T0) / b.Life;
                if (u < 0f || u >= 1f) { quads.Hide(first + i); continue; }
                float s = u * b.Life * .001f, size = Mathf.Lerp(b.S0, b.S1, u);
                Vector2 p = b.P0 + b.V * (b.Drag > 0f ? (1f - Mathf.Exp(-b.Drag * s)) / b.Drag : s) + new Vector2(0f, .5f * b.G * s * s);
                float fade = InfernoCrashArt.Ease(u / .12f) * (1f - InfernoCrashArt.Ease((u - .45f) / .55f)) * b.Alpha * dim;
                if (b.K == Kind.Ember || b.K == Kind.Chip)
                {
                    float angle = b.K == Kind.Ember ? Mathf.Atan2(b.V.y + b.G * s, b.V.x) - 1.5708f : b.Rot + b.Spin * s;
                    float asp = b.K == Kind.Ember ? InfernoCrashArt.EmberAsp : InfernoCrashArt.ChipAsp;
                    quads.Draw(first + i, p, size * asp, size, angle, fade, b.K == Kind.Chip ? Mathf.Clamp01((u - .6f) / .4f) : 0f, 0f, b.Variant);
                }
                else if (b.K == Kind.Spark)
                {
                    Vector2 vel = b.V * Mathf.Exp(-b.Drag * s) + new Vector2(0f, b.G * s);
                    quads.Draw(first + i, p, size * 1.7f, size * 1.15f, Mathf.Atan2(vel.y, vel.x), fade, 0f, 0f, b.Variant); // a streak along its flight, not a round dot
                }
                else if (b.K == Kind.Smoke) quads.Draw(first + i, p, size, size, b.Rot + b.Spin * s, fade, 0f, 0f, 0f);
                else quads.Draw(first + i, p, size, size, 0f, fade, 0f, 0f, b.Variant);
            }
        }
    }
}
