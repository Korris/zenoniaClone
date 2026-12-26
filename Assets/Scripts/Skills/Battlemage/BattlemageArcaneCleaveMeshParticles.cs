using UnityEngine;

namespace ZenoniaProto
{
    /// <summary>
    /// L04 / L05 / L06 particles of the BM01 "cách 3" slash (BattlemageArcaneCleaveMeshFx), real ParticleSystems simulated in world space and fed
    /// by hand (EmitParams) from the main crescent layer's geometry:
    ///  stars (T04): born at the sweep head while it grows, a burst along the arc at the hit; spin, drift out, shrink and fade;
    ///  glows (T05): one at the staff tip at the release, three along the arc at the hit (big, short, low opacity: never burns the sand white);
    ///  dust  (T05 tiny): violet motes drifting up from the arc while it dissolves.
    /// Destroys itself when the host dies or its particles are gone.
    /// </summary>
    public sealed class BattlemageArcaneCleaveMeshParticles : MonoBehaviour
    {
        static Material starMat, glowMat, burstMat;

        ClericLightFx host;
        BattlemageArcaneCleaveMeshLayer arc;
        ParticleSystem stars, glows, bursts;
        float t0, hitMs, lastAge, dustDebt;
        int nextStar;
        /// <summary>Arc positions (u) of the signature stars; HeroH = visible anime figure height in BattlemageLook.H units (~38 units = 1.85 H,
        /// measured on the Sunshore capture); StarQuad = quad size / visible star size of the T04 texture.</summary>
        static readonly float[] StarAt = { 0.18f, 0.38f, 0.58f, 0.76f, 0.9f };
        const float DustFrom = 150f; // C4: the body dissolves 450-680 ms (hit + 150 .. + 380), so does the dust
        const float HeroH = 1.85f, StarQuad = 1.0f; // C2 stars by pham tan fill their quad tip to tip (the old T04 filled ~45 %: 2.2)
        Vector2 tip;
        bool released, struck;
        // R2: the painted star is already gold (#FFF1C4 core / #F8D58A body), so stars are tinted white / cream only, never violet
        static readonly Color Gold = Color.white, Cream = new Color(1f, 0.95f, 0.85f), Lilac = new Color(0.78f, 0.55f, 1f), Violet = new Color(0.45f, 0.22f, 0.82f);

        public void Init(ClericLightFx host, BattlemageArcaneCleaveMeshLayer arc, Material baseMat, Texture2D star, Texture2D glow, float t0, float hitMs, Vector2 tip, int order)
        {
            // C2: star shape alpha blended (alpha 1 at peak), the soft glows stay additive-ish
            if (starMat == null) { starMat = new Material(baseMat) { name = "BmCleaveStars", mainTexture = star, hideFlags = HideFlags.DontSave }; starMat.SetFloat("_AlphaBlend", 1f); starMat.SetFloat("_Boost", 1.15f); }
            if (glowMat == null) { glowMat = new Material(baseMat) { name = "BmCleaveGlows", mainTexture = glow, hideFlags = HideFlags.DontSave }; glowMat.SetFloat("_Boost", 0.9f); }
            this.host = host; this.arc = arc; this.t0 = t0; this.hitMs = hitMs; this.tip = tip;
            bool far = host.Lod == FxTier.Far;
            stars = System("Stars", starMat, far ? 16 : 48, order);
            // hit burst: pham tan's second C2 star (T04b, with small curved sparks); falls back to the main star
            Texture2D burstTex = Resources.Load<Texture2D>("Sprites/classes/wizard/skills/astral-kin/arcane-cleave/mesh/t04b-burst-star");
            if (burstMat == null) { burstMat = new Material(starMat) { name = "BmCleaveBurstStars", mainTexture = burstTex != null ? burstTex : star, hideFlags = HideFlags.DontSave }; }
            bursts = System("Bursts", burstMat, far ? 8 : 16, order);
            // C2: stars cling to the arc for the first ~35 % of their life (~115 ms of 0.30-0.37 s), then fly out; full size while clinging
            var vel = stars.velocityOverLifetime; vel.enabled = true;
            vel.speedModifier = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(new Keyframe(0f, 0f), new Keyframe(0.34f, 0f), new Keyframe(0.42f, 1f), new Keyframe(1f, 1f)));
            var ssz = stars.sizeOverLifetime;
            ssz.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(new Keyframe(0f, 0.8f), new Keyframe(0.08f, 1f), new Keyframe(0.6f, 1f), new Keyframe(1f, 0.3f)));
            glows = System("Glows", glowMat, far ? 24 : 80, order - 1);
            lastAge = host.AgeMs;
        }

        ParticleSystem System(string name, Material m, int max, int order)
        {
            var go = new GameObject("BmCleave" + name);
            go.transform.SetParent(transform, false);
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main;
            main.playOnAwake = false; main.loop = false; main.duration = 1f; main.maxParticles = max;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            var em = ps.emission; em.enabled = false;
            var shape = ps.shape; shape.enabled = false;
            var drag = ps.limitVelocityOverLifetime; drag.enabled = true; drag.drag = 2.5f; drag.limit = 1e4f;
            var col = ps.colorOverLifetime; col.enabled = true;
            var g = new Gradient();
            g.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                      new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.1f), new GradientAlphaKey(0.8f, 0.55f), new GradientAlphaKey(0f, 1f) });
            col.color = new ParticleSystem.MinMaxGradient(g);
            var size = ps.sizeOverLifetime; size.enabled = true;
            size.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(new Keyframe(0f, 0.5f), new Keyframe(0.15f, 1.1f), new Keyframe(1f, 0.25f)));
            var rot = ps.rotationOverLifetime; rot.enabled = true; rot.z = new ParticleSystem.MinMaxCurve(-3f, 3f);
            var r = go.GetComponent<ParticleSystemRenderer>();
            r.sharedMaterial = m; r.renderMode = ParticleSystemRenderMode.Billboard;
            r.sortingOrder = FeelConfig.FxOrder - 20 + order;
            ps.Play();
            return ps;
        }

        void Emit(ParticleSystem ps, Vector3 at, Vector3 vel, float size, float life, Color c, float alpha)
        {
            c.a = alpha;
            ps.Emit(new ParticleSystem.EmitParams { position = at, velocity = vel, startSize = size, startLifetime = life, startColor = c, rotation = Random.Range(0f, 360f) }, 1);
        }

        void LateUpdate()
        {
            if (host == null) { Destroy(gameObject); return; }
            float age = host.AgeMs, dt = Mathf.Max(0f, (age - lastAge) * 0.001f), H = BattlemageLook.H, lod = host.Lod == FxTier.Far ? 0.35f : 1f;
            lastAge = age;
            if (age > hitMs + 1100f) { Destroy(gameObject); return; }
            if (arc == null) return;
            Vector3 up = Vector3.up * H;
            if (!released && age >= t0)
            {
                released = true;
                Emit(glows, (Vector3)(host.Anchor + tip), Vector3.zero, 0.64f * H, 0.2f, Lilac, 0.18f); // R2 -60 %, R3 another -28 % / -20 % width
            }
            float head = arc.Head;
            // R2 particle table (bm01-ab-score-r1-pham-tan.txt P1): 3-5 stars along the sweep, 4-6 at the hit, life 180-350 ms,
            // 0.5-1.2 hero heights / s; sizes kept a little above the table (BattlemageLook.H is the body unit, smaller than the anime figure)
            // R3: 4-5 signature stars ON the arc, born as the head passes them, clinging ~70 ms (speed curve 0 for the first part of their
            // life) then flung out; biggest ~10 % of the visible hero (HeroH), the others 4-7 %
            while (nextStar < StarAt.Length && head >= StarAt[nextStar] && (lod >= 1f || nextStar % 2 == 0))
            {
                Vector3 at = arc.World(StarAt[nextStar], Random.Range(0.75f, 0.95f));
                Vector3 outward = (at - arc.transform.position).normalized;
                // C2 (bm01-c1-score-pham-tan.txt P0): biggest 12-14 %, others 5-8 % of the hero, as SEEN: the painted star fills only ~45 % of
                // its quad (T04 cut with dark margin), so the quad is StarQuad x the visible size (C1 stars were ~7 px and read as missing)
                float size = (nextStar == 2 ? 0.14f : Random.Range(0.07f, 0.08f)) * HeroH * H * StarQuad; // top of the C2 ranges: at least 3-4 read at 250-300 ms
                Emit(stars, at, outward * Random.Range(0.5f, 1.2f) * H * 1.6f + up * 0.15f, size, Random.Range(0.3f, 0.37f), nextStar % 2 == 0 ? Gold : Cream, 1f);
                nextStar++;
            }
            if (!struck && age >= hitMs) // L04 burst + L05 glows along the arc
            {
                struck = true;
                int n = Mathf.RoundToInt(5 * lod);
                for (int i = 0; i < n; i++)
                {
                    Vector3 at = arc.World(Random.Range(0.1f, 0.95f), Random.Range(0.5f, 1f));
                    bool big = i % 2 == 0;
                    Emit(bursts, at, (at - arc.transform.position).normalized * Random.Range(0.5f, 1.2f) * H * 1.6f + up * 0.2f,
                        (big ? Random.Range(0.06f, 0.08f) : Random.Range(0.05f, 0.06f)) * HeroH * H * StarQuad, Random.Range(0.25f, 0.33f), big ? Gold : Cream, 1f);
                }
                for (int i = 0; i < 3; i++) Emit(glows, arc.World(0.25f + i * 0.3f, 0.7f), Vector3.zero, 0.72f * H, 0.22f, Violet, 0.13f); // R3: -28 % / -20 % width
            }
            if (age >= hitMs + DustFrom && age < hitMs + DustFrom + 230f) // L06 dust while it dissolves (12-20 motes, 120-250 ms), tail towards head
            {
                dustDebt += dt * 60f * lod;
                float from = Mathf.Clamp01((age - hitMs - DustFrom) / 230f);
                for (; dustDebt >= 1f; dustDebt -= 1f)
                    Emit(glows, arc.World(Random.Range(from * 0.8f, Mathf.Min(1f, from + 0.35f)), Random.Range(0.3f, 1f)),
                        up * Random.Range(0.3f, 0.7f) + Random.insideUnitSphere * 0.15f * H, Random.Range(0.05f, 0.09f) * H, Random.Range(0.12f, 0.25f), Random.value < 0.5f ? Lilac : Violet, 0.8f);
            }
        }
    }
}
