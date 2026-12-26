using System.Collections.Generic;
using UnityEngine;

namespace ZenoniaProto
{
    /// <summary>
    /// BM05 Phase Step "Hybrid VFX" (plan 261223-0041-battlemage-hybrid-vfx, pham tan bm-hybrid-plan-pham-tan.txt): painted pieces (t01 portal,
    /// t02 ribbon, t03 pillar, t04 spiral) animated by Shaders/PhaseStepSprite values + transforms, painted stars / shards as ParticleSystems.
    /// LOCK: pure picture, never a dash and never a delay of control: it starts at the REAL teleport event T (BattlemagePhaseStepFx.OnBlink) and
    /// every time below is ms since T (game clock). Visual weight low: alpha 0.85-0.9, glow only 0.35 for ~50 ms, nothing additive.
    ///   0..140    portals at the start and at the landing spot open 65 % -> 100 %, turning slowly (40 deg/s); fade in 70 ms
    ///   0..95     the caster's real sprites left at the start dissolve violet (BattlemagePhaseStepHybridGhost)
    ///   10..130   the ribbon (t02) is revealed tail -> head along a gentle upward curve from start to landing spot
    ///   0..150    the pillar (t03) rises from the landing portal (reveal from the base, 70 -> 100 % tall); the spiral (t04) winds round the caster
    ///   150..350  pillar + ribbon erode away along their length (tail / base first)
    ///   330..550  portals fade out and are gone
    /// Stars / shards: at 0 stars rise from both portals, at 40 shards are shed along the ribbon, at 150 stars + shards burst round the caster.
    /// </summary>
    internal sealed class BattlemagePhaseStepHybridFx : MonoBehaviour
    {
        const float H = BattlemageLook.H, LifeMs = 900f;
        // 23/12 user: "vòng triệu hồi ở chân bé tí". H (20.5) is the body only; the cat is ~38 units incl. ears (2.4 tiles of 16), so the sizes
        // below are in hero heights: portal 1.7 x = 65 units (~4 tiles) across (squashed to 0.7 on the flat view by BattlemagePhaseStepHybridArt.Lay),
        // pillar 1.5 x = 57 tall (texture 385x500 -> 44 wide), spiral 1.45 x = 55 tall (texture 320x460 -> 38 wide): both wrap the whole hero.
        const float HeroH = 38f, PortalD = 1.7f * HeroH, PillarH = 1.5f * HeroH, PillarW = PillarH * 0.77f, SpiralH = 1.45f * HeroH, SpiralW = SpiralH * 0.70f;
        static readonly int AlphaId = Shader.PropertyToID("_Alpha"), RevealId = Shader.PropertyToID("_Reveal"), AxisId = Shader.PropertyToID("_Axis"),
            DissolveId = Shader.PropertyToID("_Dissolve"), AlongId = Shader.PropertyToID("_DissolveAlong"), GlowId = Shader.PropertyToID("_Glow");

        sealed class Piece { public Transform Root, Spin; public Material Mat; public Texture2D Tex; }

        readonly List<Object> owned = new List<Object>(8);
        Piece portalA, portalB, pillar, spiral, ribbon;
        BattlemagePhaseStepHybridGhost ghost;
        BattlemagePhaseStepHybridParticles particles;
        Vector2 from, dest;
        int orderFrom, orderDest;
        float age;
        bool shed, burst;

        /// <summary>Starts the picture at the blink `from` -> `dest`; `parts` = the caster's figure snapshot (BattlemagePhaseStepGhostRecorder).</summary>
        public static void Spawn(HeroController hero, Vector2 from, Vector2 dest, List<PhaseStepGhostPart> parts)
        {
            if (!FeelConfig.FxOn || !BattlemagePhaseStepHybridArt.Ready) return;
            var fx = new GameObject("BmPhaseStepHybrid").AddComponent<BattlemagePhaseStepHybridFx>();
            fx.Build(from, dest, parts, ClericLightFx.TierOf(ClericLightFx.DimFor(hero, hero)) == FxTier.Far ? 0.4f : 1f);
        }

        void Build(Vector2 a, Vector2 b, List<PhaseStepGhostPart> parts, float lod)
        {
            from = a; dest = b;
            orderFrom = GameConfig.OrderBase(a.y); orderDest = GameConfig.OrderBase(b.y);
            portalA = Quad("t01-phase-portal", new Vector2(0.5f, 0.5f), orderFrom - 6);
            portalB = Quad("t01-phase-portal", new Vector2(0.5f, 0.5f), orderDest - 6);
            pillar = Quad("t03-arrival-pillar", new Vector2(0.5f, 0.14f), orderDest - 3);
            spiral = Quad("t04-arrival-spiral", new Vector2(0.5f, 0.12f), orderDest + 5);
            // ribbon: strip bent along a curve at chest height, same material path (PhaseStepSprite, uv.x = tail -> head)
            Texture2D rt = BattlemagePhaseStepHybridArt.Tex("t02-phase-ribbon");
            float len = Vector2.Distance(a, b);
            var go = new GameObject("Ribbon");
            go.transform.SetParent(transform, false);
            var mesh = BattlemagePhaseStepHybridArt.Ribbon(a, b, 0.45f * HeroH, Mathf.Clamp(len * 0.24f, 0.5f * HeroH, 0.9f * HeroH), 0.14f * len + 0.2f * H);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var mr = go.AddComponent<MeshRenderer>();
            ribbon = new Piece { Root = go.transform, Mat = BattlemagePhaseStepHybridArt.NewMaterial(rt) };
            mr.sharedMaterial = ribbon.Mat; mr.sortingOrder = orderDest + 9;
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; mr.receiveShadows = false;
            owned.Add(mesh); owned.Add(ribbon.Mat);
            ghost = new BattlemagePhaseStepHybridGhost(transform, parts);
            particles = new BattlemagePhaseStepHybridParticles(transform, orderDest + 10, lod);
            particles.StarsRise(a, 5, 0.5f * H, false);
            particles.StarsRise(b, 6, 0.5f * H, true);
            Apply();
        }

        /// <summary>One painted quad: root (placed / scaled each frame) -> child with the SpriteRenderer (the child spins on ground pieces).</summary>
        Piece Quad(string tex, Vector2 pivot, int order)
        {
            Texture2D t = BattlemagePhaseStepHybridArt.Tex(tex);
            var p = new Piece { Tex = t, Mat = BattlemagePhaseStepHybridArt.NewMaterial(null) };
            p.Root = new GameObject(tex).transform;
            p.Root.SetParent(transform, false);
            p.Spin = new GameObject("Sprite").transform;
            p.Spin.SetParent(p.Root, false);
            var sr = p.Spin.gameObject.AddComponent<SpriteRenderer>();
            sr.sprite = BattlemagePhaseStepHybridArt.SpriteOf(t, pivot);
            sr.sharedMaterial = p.Mat; sr.sortingOrder = order;
            owned.Add(p.Mat);
            return p;
        }

        void Update()
        {
            age += GameClock.Dt * 1000f;
            if (age >= LifeMs) { Destroy(gameObject); return; }
            Apply();
        }

        void OnDestroy() { foreach (Object o in owned) if (o != null) Destroy(o); }

        static float Smooth(float x) { x = Mathf.Clamp01(x); return x * x * (3f - 2f * x); }

        void Apply()
        {
            // one-shot cues
            if (!shed && age >= 40f)
            {
                shed = true;
                for (int i = 1; i <= 3; i++)
                    particles.ShardsAt(BattlemagePhaseStepHybridArt.Pt(Vector2.Lerp(from, dest, i / 4f), new Vector2(0f, 0.5f * H + 0.14f * Vector2.Distance(from, dest) * i * (4 - i) / 4f)), 2);
            }
            if (!burst && age >= 150f)
            {
                burst = true;
                particles.StarsRise(dest, 5, 0.35f * H, false);
                particles.ShardsAt(BattlemagePhaseStepHybridArt.Pt(dest, new Vector2(0f, 0.8f * H)), 3);
            }
            if (ghost != null && !ghost.Tick(age)) ghost = null;

            // portals: 65 -> 100 % over 140 ms, in 70 ms, out 330 -> 550 ms; slow turn
            float open = Mathf.Lerp(0.65f, 1f, Smooth(age / 140f)), pa = 0.85f * Smooth(age / 70f) * (1f - Smooth((age - 330f) / 220f));
            Portal(portalA, from, open, pa);
            Portal(portalB, dest, open, pa);

            // pillar: rises from the landing portal 0 -> 150 ms (70 -> 100 % tall), erodes 150 -> 350 ms; glow 0.35 for ~50 ms at the peak
            float up = Smooth(age / 150f), fade = Smooth((age - 150f) / 200f);
            Upright(pillar, PillarW, Mathf.Lerp(0.7f, 1f, up) * PillarH, 0.9f, up, fade, age > 90f && age < 140f ? 0.35f : 0f);
            // spiral: winds round the caster in 150 ms (reveal from the base, x-width breathing = turning), erodes a little later
            float turn = 0.88f + 0.12f * Mathf.Cos(age * 0.02f);
            Upright(spiral, SpiralW * turn, SpiralH, 0.7f, up, Smooth((age - 190f) / 200f), 0f);

            // ribbon: revealed tail -> head over 10..130 ms, erodes 150 -> 350 ms
            bool rOn = age < 360f;
            ribbon.Root.gameObject.SetActive(rOn);
            Drive(ribbon, 0.9f, Smooth((age - 10f) / 120f), 0f, Smooth((age - 150f) / 200f), 0f);
        }

        void Portal(Piece p, Vector2 at, float scale, float alpha)
        {
            bool on = alpha > 0.002f;
            p.Root.gameObject.SetActive(on);
            if (!on) return;
            BattlemagePhaseStepHybridArt.Lay(p.Root, at, PortalD * scale);
            p.Spin.localScale = BattlemagePhaseStepHybridArt.Size(p.Tex, 1f, 1f);
            p.Spin.localRotation = Quaternion.Euler(0f, 0f, age * 0.04f);
            Drive(p, alpha, 1f, 0f, 0f, 0f);
        }

        void Upright(Piece p, float w, float h, float alpha, float reveal, float dissolve, float glow)
        {
            bool on = reveal > 0.001f && dissolve < 0.999f;
            p.Root.gameObject.SetActive(on);
            if (!on) return;
            // the sprite is 1 unit tall at scale 1: Size gives the root scale that shows w x h world units
            BattlemagePhaseStepHybridArt.Stand(p.Root, dest, 0f, BattlemagePhaseStepHybridArt.Size(p.Tex, w, h));
            p.Spin.localScale = Vector3.one; p.Spin.localRotation = Quaternion.identity;
            Drive(p, alpha, reveal, 1f, dissolve, glow);
        }

        void Drive(Piece p, float alpha, float reveal, float axis, float dissolve, float glow)
        {
            p.Mat.SetFloat(AlphaId, alpha * (1f - 0.5f * dissolve * dissolve));
            p.Mat.SetFloat(RevealId, reveal); p.Mat.SetFloat(AxisId, axis);
            p.Mat.SetFloat(DissolveId, dissolve); p.Mat.SetFloat(AlongId, 1f);
            p.Mat.SetFloat(GlowId, glow);
        }
    }
}
