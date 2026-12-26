using UnityEngine;

namespace ZenoniaProto
{
    /// <summary>
    /// BM05 Phase Step hybrid: the painted gold star (t05) and violet shards (t06 / t06b / t06c) as real ParticleSystems (world space, fed by hand
    /// with EmitParams, like BattlemageArcaneCleaveMeshParticles). Sizes are the VISIBLE part of the texture as a share of the hero height
    /// (HeroH = 38 units, 1.85 x BattlemageLook.H): big star 10-14 %, small 5-8 %, shards 3-6 %. Stars / shards rise and fade; nothing is additive
    /// (alpha blended Sprites/Default), so the sand never burns white.
    /// </summary>
    internal sealed class BattlemagePhaseStepHybridParticles
    {
        const float HeroH = 1.85f * BattlemageLook.H;
        readonly ParticleSystem stars, shards, shardsSmall;
        readonly float lod;

        public BattlemagePhaseStepHybridParticles(Transform parent, int order, float lod)
        {
            this.lod = lod;
            stars = Make(parent, "Stars", BattlemagePhaseStepHybridArt.Tex("t05-gold-star"), order, 40);
            shards = Make(parent, "Shards", BattlemagePhaseStepHybridArt.Tex("t06-phase-shard"), order - 1, 16);
            shardsSmall = Make(parent, "ShardsSmall", BattlemagePhaseStepHybridArt.Tex("t06b-shard-small") ?? BattlemagePhaseStepHybridArt.Tex("t06c-shard-tiny"), order - 1, 24);
        }

        static ParticleSystem Make(Transform parent, string name, Texture2D tex, int order, int max)
        {
            if (tex == null) return null; // piece missing: that particle kind is skipped
            var go = new GameObject("BmPhase" + name);
            go.transform.SetParent(parent, false);
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main;
            main.playOnAwake = false; main.loop = false; main.duration = 1f; main.maxParticles = max;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            var em = ps.emission; em.enabled = false;
            var shape = ps.shape; shape.enabled = false;
            var drag = ps.limitVelocityOverLifetime; drag.enabled = true; drag.drag = 1.6f; drag.limit = 1e4f;
            var col = ps.colorOverLifetime; col.enabled = true;
            var g = new Gradient(); // in 60 ms, hold, out over the last 45 %
            g.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                      new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.12f), new GradientAlphaKey(0.9f, 0.55f), new GradientAlphaKey(0f, 1f) });
            col.color = new ParticleSystem.MinMaxGradient(g);
            var size = ps.sizeOverLifetime; size.enabled = true;
            size.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(new Keyframe(0f, 0.55f), new Keyframe(0.2f, 1f), new Keyframe(1f, 0.35f)));
            var r = go.GetComponent<ParticleSystemRenderer>();
            var m = new Material(Shader.Find("Sprites/Default")) { name = "BmPhase" + name, hideFlags = HideFlags.DontSave };
            m.mainTexture = tex;
            r.sharedMaterial = m; r.renderMode = ParticleSystemRenderMode.Billboard; r.sortingOrder = order;
            ps.Play();
            return ps;
        }

        static void Emit(ParticleSystem ps, Vector3 at, Vector3 vel, float size, float life, float alpha)
        {
            if (ps == null) return;
            ps.Emit(new ParticleSystem.EmitParams
            {
                position = at, velocity = vel, startSize = size, startLifetime = life, startColor = new Color(1f, 1f, 1f, alpha), rotation = Random.Range(-25f, 25f)
            }, 1);
        }

        /// <summary>`n` gold stars rising from the ground point `ground` within `radius` of it (rising 0.8-1.6 heroes / s, 0.35-0.55 s).</summary>
        public void StarsRise(Vector2 ground, int n, float radius, bool big)
        {
            n = Mathf.Max(1, Mathf.RoundToInt(n * lod));
            for (int i = 0; i < n; i++)
            {
                Vector2 off = Random.insideUnitCircle * radius;
                Vector3 at = BattlemagePhaseStepHybridArt.Pt(ground + new Vector2(off.x, off.y * ClericLightFx.Squash), new Vector2(0f, Random.Range(0.05f, 0.6f) * HeroH));
                float vis = (big && i == 0 ? Random.Range(0.10f, 0.14f) : Random.Range(0.05f, 0.08f)) * HeroH;
                Emit(stars, at, ClericLightFx.Deep ? View25D.Tilt * new Vector3(0f, Random.Range(0.8f, 1.6f) * HeroH, 0f) : new Vector3(Random.Range(-3f, 3f), Random.Range(0.8f, 1.6f) * HeroH, 0f),
                     vis, Random.Range(0.35f, 0.55f), 1f);
            }
        }

        /// <summary>`n` violet shards thrown off point `at` (world), drifting up and out.</summary>
        public void ShardsAt(Vector3 at, int n)
        {
            n = Mathf.Max(1, Mathf.RoundToInt(n * lod));
            for (int i = 0; i < n; i++)
            {
                bool small = i % 2 == 1;
                Vector3 v = new Vector3(Random.Range(-0.5f, 0.5f), Random.Range(0.2f, 1.0f), 0f) * HeroH * 0.8f;
                if (ClericLightFx.Deep) v = View25D.Tilt * v;
                Emit(small ? shardsSmall : shards, at + (Vector3)(Random.insideUnitCircle * 0.1f * HeroH), v,
                     (small ? Random.Range(0.03f, 0.04f) : Random.Range(0.045f, 0.06f)) * HeroH, Random.Range(0.3f, 0.5f), 0.9f);
            }
        }
    }
}
