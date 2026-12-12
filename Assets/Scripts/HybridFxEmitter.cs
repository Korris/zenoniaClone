using UnityEngine;

namespace ZenoniaProto
{
    /// <summary>
    /// Code-built ParticleSystem of the hybrid FX kit whose particles are PAINTED sprites (HybridFxAssets atlas), not soft dots:
    ///  - texture-sheet animation over the atlas cells: Pick = each particle keeps one random cell of a range (shards, stars, embers of
    ///    different shapes), Flip = the range plays once over the particle's life (explosion / smoke / flame flipbooks);
    ///  - optional sub-trail per particle (ParticleSystem trails module, a ribbon drawn with a painted strip or the light trail material):
    ///    combination (2) of the 09/12 rule, "each particle drags a trail";
    ///  - billboard (faces the camera on the 2.5D maps too) or stretched along its velocity (spark streaks);
    ///  - colour over life = quick fade in, hold, fade out; size over life = pop then shrink (Grow = swell instead, for smoke).
    /// No emission module: the caller emits every particle (Emit / Burst) at a world point (HybridFxAssets.Point) at the instant the skill
    /// timeline says. Parented under a ClericLightFx host: crowd LOD (counts and alpha by the host's tier, RO3 rule 12), map-change clear and
    /// lifetime come from it.
    /// </summary>
    public sealed class HybridFxEmitter
    {
        public enum Anim { Pick, Flip }
        public enum Shape { Billboard, Stretch }

        public readonly ParticleSystem Ps;
        readonly ClericLightFx host;
        readonly int total;
        readonly float f0, f1;

        /// <summary>`grid` x `grid` atlas, cells first .. first + count - 1. gravity in units / s^2 (down), drag 0..1 per second-ish.</summary>
        public HybridFxEmitter(ClericLightFx host, string name, Material atlas, int grid, int first, int count, Anim anim, Shape shape = Shape.Billboard,
            float gravity = 0f, float drag = 0f, bool grow = false, int orderOffset = 0, int max = 128)
        {
            this.host = host;
            total = grid * grid;
            f0 = (first + 0.02f) / total;
            f1 = (first + count - 0.02f) / total;
            var go = new GameObject("Hybrid_" + name);
            go.transform.SetParent(host.transform, false);
            Ps = go.AddComponent<ParticleSystem>();
            Ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

            var main = Ps.main;
            main.duration = 5f; main.loop = false; main.playOnAwake = false;
            main.startSpeed = 0f; main.startColor = Color.white; main.maxParticles = max;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.scalingMode = ParticleSystemScalingMode.Local;
            var em = Ps.emission; em.enabled = false;
            if (gravity != 0f)                                   // "down" of the picture (world -y on the flat view, the billboard's down on 2.5D)
            {
                Vector3 down = HybridFxAssets.Vel(new Vector2(0f, -gravity));
                var force = Ps.forceOverLifetime;
                force.enabled = true; force.space = ParticleSystemSimulationSpace.World;
                force.x = down.x; force.y = down.y; force.z = down.z;
            }

            if (drag > 0f)
            {
                var lv = Ps.limitVelocityOverLifetime;
                lv.enabled = true; lv.limit = 0f; lv.dampen = Mathf.Clamp01(drag * 0.1f); lv.drag = drag;
            }

            var tsa = Ps.textureSheetAnimation;
            tsa.enabled = true;
            tsa.mode = ParticleSystemAnimationMode.Grid;
            tsa.numTilesX = grid; tsa.numTilesY = grid;
            tsa.animation = ParticleSystemAnimationType.WholeSheet;
            tsa.cycleCount = 1;
            tsa.frameOverTime = anim == Anim.Pick
                ? new ParticleSystem.MinMaxCurve(f0, f1)                                                     // one random cell, kept for life
                : new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, f0, 1f, f1));                // the range played once

            var col = Ps.colorOverLifetime; col.enabled = true;
            var g = new Gradient();
            g.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                      anim == Anim.Flip
                        ? new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(1f, 0.7f), new GradientAlphaKey(0f, 1f) }   // flipbooks fade only at the end
                        : new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.1f), new GradientAlphaKey(0.9f, 0.6f), new GradientAlphaKey(0f, 1f) });
            col.color = g;

            var size = Ps.sizeOverLifetime; size.enabled = true;
            size.size = grow ? new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(new Keyframe(0f, 0.55f), new Keyframe(1f, 1.35f)))
                             : anim == Anim.Flip ? new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(new Keyframe(0f, 0.8f), new Keyframe(0.25f, 1f), new Keyframe(1f, 1.08f)))
                             : new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(new Keyframe(0f, 0.7f), new Keyframe(0.2f, 1f), new Keyframe(1f, 0.45f)));

            var r = go.GetComponent<ParticleSystemRenderer>();
            r.sharedMaterial = atlas;
            r.renderMode = shape == Shape.Stretch ? ParticleSystemRenderMode.Stretch : ParticleSystemRenderMode.Billboard;
            if (shape == Shape.Stretch) { r.velocityScale = 0.03f; r.lengthScale = 1.6f; }
            r.alignment = ParticleSystemRenderSpace.View;
            r.sortingOrder = FeelConfig.FxOrder - 18 + orderOffset;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = false;
            Ps.Play();
        }

        /// <summary>Each particle drags a ribbon `lifeShare` of its own life long, `width` x its size, drawn with `trailMat`
        /// (a HybridFxAssets strip or a light trail); head colour = the particle's, fading to 0 at the tail.</summary>
        public HybridFxEmitter Trails(Material trailMat, float lifeShare, float width)
        {
            if (trailMat == null || host.Lod == FxTier.Far) return this;           // strangers' particles drag no ribbon (rule 12)
            var t = Ps.trails;
            t.enabled = true;
            t.mode = ParticleSystemTrailMode.PerParticle;
            t.ratio = 1f;
            t.lifetime = lifeShare;
            t.minVertexDistance = 0.4f;
            t.dieWithParticles = true;
            t.inheritParticleColor = true;
            t.sizeAffectsWidth = true;
            t.textureMode = ParticleSystemTrailTextureMode.Stretch;
            t.widthOverTrail = new ParticleSystem.MinMaxCurve(width, new AnimationCurve(new Keyframe(0f, 1f), new Keyframe(1f, 0f)));
            var g = new Gradient();
            g.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                      new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(0f, 1f) });
            t.colorOverTrail = g;
            var r = Ps.GetComponent<ParticleSystemRenderer>();
            r.trailMaterial = trailMat;
            return this;
        }

        /// <summary>One particle at world `pos`, `vel` world units / s, `size` units, `rotDeg` screen turn, `spin` deg / s, life in seconds.</summary>
        public void Emit(Vector3 pos, Vector3 vel, float size, Color c, float life, float rotDeg = 0f, float spin = 0f)
        {
            if (!FeelConfig.FxOn || Ps == null) return;
            float a = host.Lod == FxTier.Own ? 1f : host.Lod == FxTier.Near ? 0.85f : 0.6f;
            var p = new ParticleSystem.EmitParams
            {
                position = pos, velocity = vel, startSize = size, startLifetime = life,
                startColor = new Color(c.r, c.g, c.b, c.a * a), rotation = rotDeg, angularVelocity = spin, applyShapeToPosition = false,
            };
            Ps.Emit(p, 1);
        }

        /// <summary>`n` particles (thinned by the crowd LOD) from picture point `ground` + `off`, flying out in a cone of half-angle `spreadDeg`
        /// around screen angle `dirDeg` at speed min..max; sizes min..max, lives min..max (s), random turn, spin +-`spin`.</summary>
        public void Burst(int n, Vector2 ground, Vector2 off, float dirDeg, float spreadDeg, float speedMin, float speedMax,
            float sizeMin, float sizeMax, Color c, float lifeMin, float lifeMax, float spin = 0f, bool alignToVelocity = false)
        {
            n = host.Count(n);
            for (int i = 0; i < n; i++)
            {
                float a = (dirDeg + Random.Range(-spreadDeg, spreadDeg)) * Mathf.Deg2Rad;
                Vector2 d = new Vector2(Mathf.Cos(a), Mathf.Sin(a));
                Vector2 jitter = Random.insideUnitCircle * sizeMax * 0.3f;
                float rot = alignToVelocity ? -(a * Mathf.Rad2Deg - 90f) : Random.Range(0f, 360f);   // particle rotation runs clockwise in degrees
                Emit(HybridFxAssets.Point(ground, off + jitter), HybridFxAssets.Vel(d * Random.Range(speedMin, speedMax)), Random.Range(sizeMin, sizeMax), c,
                     Random.Range(lifeMin, lifeMax), rot, Random.Range(-spin, spin));
            }
        }

        /// <summary>One flipbook (Anim.Flip emitter) at picture point `ground` + `off`: `size` units, plays over `ms`.</summary>
        public void Flipbook(Vector2 ground, Vector2 off, float size, float ms, Color c, float rotDeg = 0f)
        {
            Emit(HybridFxAssets.Point(ground, off), Vector3.zero, size, c, ms / 1000f, rotDeg);
        }
    }
}
