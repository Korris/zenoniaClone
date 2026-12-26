using UnityEngine;

namespace ZenoniaProto
{
    /// <summary>
    /// BM04 Moon Prison particles (hybrid picture 23/12/2026): two world-space ParticleSystems fed by hand (EmitParams) with the painted pieces,
    /// drawn by Shaders/MoonPrisonSprite (colour untouched, vertex colour = alpha envelope):
    ///  fragments (T06 moon fragment): fly out of the broken cage at the release, spin, slow down (drag) and fade;
    ///  stars (T07 gold star): drift up inside the cage during the hold, burst at the rise / release.
    /// Sizes are the VISIBLE height in units (the pieces are cut tight): big star 10-14 % of the hero (~38 units), small 5-8 %.
    /// </summary>
    public sealed class BattlemageMoonPrisonParticles
    {
        readonly ParticleSystem frags, stars;
        readonly float fragAspect, starAspect;

        public BattlemageMoonPrisonParticles(Transform parent, bool far)
        {
            fragAspect = BattlemageMoonPrisonPiece.Aspect(BattlemageMoonPrisonPiece.Fragment);
            starAspect = BattlemageMoonPrisonPiece.Aspect(BattlemageMoonPrisonPiece.Star);
            frags = Make(parent, "Fragments", BattlemageMoonPrisonPiece.Fragment, far ? 20 : 48, 1, 2.2f);
            stars = Make(parent, "Stars", BattlemageMoonPrisonPiece.Star, far ? 24 : 72, 2, 1f);
        }

        static ParticleSystem Make(Transform parent, string name, string piece, int max, int order, float drag)
        {
            var go = new GameObject("BmPrison" + name);
            go.transform.SetParent(parent, false);
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main;
            main.playOnAwake = false; main.loop = false; main.duration = 1f; main.maxParticles = max;
            main.simulationSpace = ParticleSystemSimulationSpace.World; main.startSize3D = true;
            var em = ps.emission; em.enabled = false;
            var shape = ps.shape; shape.enabled = false;
            var lim = ps.limitVelocityOverLifetime; lim.enabled = true; lim.drag = drag; lim.limit = 1e4f;
            var col = ps.colorOverLifetime; col.enabled = true;
            var g = new Gradient();
            g.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                      new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.12f), new GradientAlphaKey(0.9f, 0.55f), new GradientAlphaKey(0f, 1f) });
            col.color = new ParticleSystem.MinMaxGradient(g);
            var sz = ps.sizeOverLifetime; sz.enabled = true;
            sz.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(new Keyframe(0f, 0.6f), new Keyframe(0.15f, 1f), new Keyframe(1f, 0.35f)));
            var rot = ps.rotationOverLifetime; rot.enabled = true; rot.z = new ParticleSystem.MinMaxCurve(-2.5f, 2.5f);
            var r = go.GetComponent<ParticleSystemRenderer>();
            r.sharedMaterial = BattlemageMoonPrisonPiece.MatOf(piece);
            r.renderMode = ParticleSystemRenderMode.Billboard;
            r.sortingOrder = FeelConfig.FxOrder - 20 + order;
            ps.Play();
            return ps;
        }

        static void Emit(ParticleSystem ps, Vector3 at, Vector3 vel, float h, float aspect, float life, float spin)
        {
            ps.Emit(new ParticleSystem.EmitParams
            {
                position = at, velocity = vel, startSize3D = new Vector3(h * aspect, h, 1f), startLifetime = life,
                startColor = Color.white, rotation = spin
            }, 1);
        }

        /// <summary>A moon fragment of visible height `h` units, thrown with velocity `vel` (units / s).</summary>
        public void Fragment(Vector3 at, Vector3 vel, float h, float life) { Emit(frags, at, vel, h, fragAspect, life, Random.Range(0f, 360f)); }

        /// <summary>A gold star of visible height `h` units.</summary>
        public void Star(Vector3 at, Vector3 vel, float h, float life) { Emit(stars, at, vel, h, starAspect, life, Random.Range(-15f, 15f)); }
    }
}
