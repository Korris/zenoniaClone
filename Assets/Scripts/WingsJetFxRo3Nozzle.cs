using UnityEngine;

namespace ZenoniaProto
{
    /// <summary>
    /// One jet engine of the Mechanic T3 wings (WingsJetFxRo3). Lives under the wing half that carries the engine so it follows the code flap.
    /// Its local -Y is the nozzle axis. Layers, all sized from the mouth width w (local units):
    ///  flame  quad + JetFlameRo3 shader: white-cyan core cone, #3FA8FF plume, dark violet rim, alpha-blended deep-blue body (readable on sand / snow), flicker; hover 2.2 w long, fly 3.8 w + shock diamonds (the only flame: the painted ones were cut out of the art 08/12).
    ///  plasma soft #3FA8FF puffs pushed down the plume (Local, max 14 / 7 for other heroes).
    ///  sparks tiny stretched white-cyan sparks flung out of the plume (Local, max 8 / 3).
    ///  steam  thin pale vapour curling off the flame tip while hovering (Local, max 4, local hero / full LOD only).
    ///  trail  World-space puffs left behind while flying (max 8 / 4): the streak behind a moving hero.
    ///  heat   GrabPass haze quad (local hero on desktop, quality above Low).
    /// </summary>
    sealed class WingsJetFxRo3Nozzle
    {
        public readonly Transform Root;
        readonly MeshRenderer flame, heat;
        readonly ParticleSystem plasma, sparks, steam, trail;
        readonly MaterialPropertyBlock block = new MaterialPropertyBlock();
        readonly float seed;
        float w = 1f, power, shownLen;
        bool full, wantHeat, playing;

        static readonly int PowerId = Shader.PropertyToID("_Power"), SeedId = Shader.PropertyToID("_Seed"), DiamondsId = Shader.PropertyToID("_Diamonds"),
            StrengthId = Shader.PropertyToID("_Strength");

        public WingsJetFxRo3Nozzle(Transform parent, string name, float seed)
        {
            this.seed = seed;
            Root = new GameObject(name).transform;
            Root.SetParent(parent, false);
            flame = Quad("Flame", WingsJetFxRo3Look.Flame);
            Material hm = WingsJetFxRo3Look.Heat;
            if (hm != null) heat = Quad("Heat", hm);
            plasma = WingsJetFxRo3Look.System(Root, "Plasma", WingsJetFxRo3Look.Plasma, false, false);
            sparks = WingsJetFxRo3Look.System(Root, "Sparks", WingsJetFxRo3Look.Spark, false, true);
            steam = WingsJetFxRo3Look.System(Root, "Steam", WingsJetFxRo3Look.Steam, false, false);
            trail = WingsJetFxRo3Look.System(Root, "Trail", WingsJetFxRo3Look.Plasma, true, false);
            WingsJetFxRo3Look.Fade(plasma, 0.1f, 0.5f); WingsJetFxRo3Look.Shrink(plasma, 0.25f);
            WingsJetFxRo3Look.Fade(sparks, 0.05f, 0.6f);
            WingsJetFxRo3Look.Fade(steam, 0.25f, 0.55f);
            WingsJetFxRo3Look.Fade(trail, 0.05f, 0.4f); WingsJetFxRo3Look.Shrink(trail, 0.15f);
            var sg = steam.sizeOverLifetime; sg.enabled = true; sg.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 0.5f, 1f, 1.4f));
            Hide();
        }

        MeshRenderer Quad(string name, Material m)
        {
            var go = new GameObject(name);
            go.transform.SetParent(Root, false);
            go.AddComponent<MeshFilter>().sharedMesh = WingsJetFxRo3Look.Quad;
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = m;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; r.receiveShadows = false;
            return r;
        }

        /// <summary>Sets the mouth width (local units) and the detail level; restarts the emitters with the new sizes.</summary>
        public void Configure(float mouth, bool fullDetail, bool heatOn)
        {
            w = mouth; full = fullDetail; wantHeat = heatOn && heat != null;
            var m = plasma.main;
            m.startLifetime = new ParticleSystem.MinMaxCurve(0.2f, 0.32f);
            m.startSize = new ParticleSystem.MinMaxCurve(0.5f * w, 0.8f * w);
            m.startColor = new ParticleSystem.MinMaxGradient(Color.white, new Color(0.82f, 0.78f, 1f)); // tint over the material's deep-blue body
            m.maxParticles = full ? 14 : 7;
            { var sh = plasma.shape; sh.scale = new Vector3(0.35f * w, 0.05f * w, 0f); }
            m = sparks.main;
            m.startLifetime = new ParticleSystem.MinMaxCurve(0.12f, 0.28f);
            m.startSize = new ParticleSystem.MinMaxCurve(0.07f * w, 0.13f * w);
            m.startColor = new ParticleSystem.MinMaxGradient(Color.white, WingsJetFxRo3Look.Core);
            m.maxParticles = full ? 8 : 3;
            { var sh = sparks.shape; sh.scale = new Vector3(0.3f * w, 0.4f * w, 0f); }
            m = steam.main;
            m.startLifetime = new ParticleSystem.MinMaxCurve(0.8f, 1.2f);
            m.startSize = new ParticleSystem.MinMaxCurve(0.7f * w, 1.0f * w);
            m.startRotation = new ParticleSystem.MinMaxCurve(0f, 6.28f);
            m.maxParticles = full ? 4 : 0;
            { var sh = steam.shape; sh.scale = new Vector3(0.5f * w, 0.2f * w, 0f); }
            m = trail.main;
            m.startLifetime = new ParticleSystem.MinMaxCurve(0.3f, 0.42f);
            m.startSize = new ParticleSystem.MinMaxCurve(0.55f * w, 0.75f * w);
            m.startColor = new ParticleSystem.MinMaxGradient(Color.white, new Color(0.8f, 0.9f, 1f));
            m.maxParticles = full ? 8 : 4;
            { var sh = trail.shape; sh.scale = new Vector3(0.3f * w, 0.1f * w, 0f); }
            Velocity(sparks, 1f); Velocity(plasma, 1f); Velocity(steam, 1f); Velocity(trail, 1f);
            playing = false;
        }

        // speeds along the nozzle axis (local -Y) in units of w per second; steam drifts sideways
        void Velocity(ParticleSystem ps, float k)
        {
            var v = ps.velocityOverLifetime;
            v.enabled = true; v.space = ParticleSystemSimulationSpace.Local;
            float s = k * w;
            if (ps == plasma) { v.x = new ParticleSystem.MinMaxCurve(-0.4f * s, 0.4f * s); v.y = new ParticleSystem.MinMaxCurve(-7f * s, -5f * s); }
            else if (ps == sparks) { v.x = new ParticleSystem.MinMaxCurve(-3.5f * s, 3.5f * s); v.y = new ParticleSystem.MinMaxCurve(-13f * s, -7f * s); }
            else if (ps == steam) { v.x = new ParticleSystem.MinMaxCurve(-0.9f * w, 0.9f * w); v.y = new ParticleSystem.MinMaxCurve(-0.8f * w, -0.2f * w); }
            else { v.x = new ParticleSystem.MinMaxCurve(-0.3f * w, 0.3f * w); v.y = new ParticleSystem.MinMaxCurve(-1.5f * w, -0.8f * w); }
            v.z = new ParticleSystem.MinMaxCurve(0f, 0f);
        }

        /// <summary>Per frame: order = sorting order of the wings; flying = long strong thrust.</summary>
        public void Tick(int order, bool flying, float scale = 1f)
        {
            float t = Time.time;
            float target = flying ? 1f : 0.62f;
            power += (target - power) * (1f - Mathf.Exp(-Time.deltaTime / 0.15f));
            float flick = 1f + 0.07f * Mathf.Sin(t * 37f + seed * 5f) + 0.05f * Mathf.Sin(t * 23f + seed);
            float len = w * Mathf.Lerp(2.2f, 3.8f, (power - 0.62f) / 0.38f) * flick * scale;
            shownLen = len;
            flame.enabled = true;
            flame.sortingOrder = order;
            flame.transform.localScale = new Vector3(w * 1.6f * scale, len, 1f);
            block.SetFloat(PowerId, Mathf.Clamp01(power * (0.94f + 0.06f * flick)));
            block.SetFloat(SeedId, seed * 17f);
            block.SetFloat(DiamondsId, Mathf.Clamp01((power - 0.62f) / 0.38f));
            flame.SetPropertyBlock(block);
            if (heat != null)
            {
                heat.enabled = wantHeat;
                if (wantHeat)
                {
                    heat.sortingOrder = order;
                    heat.transform.localScale = new Vector3(w * 1.8f * scale, len * 1.3f, 1f);
                    block.SetFloat(StrengthId, flying ? 0.006f : 0.0035f);
                    heat.SetPropertyBlock(block);
                }
            }
            SetOrder(plasma, order); SetOrder(sparks, order); SetOrder(steam, order); SetOrder(trail, order);
            var pe = plasma.emission; pe.rateOverTime = flying ? 42f : 22f;
            var se = sparks.emission; se.rateOverTime = flying ? 14f : 5f;
            var ve = steam.emission; ve.rateOverTime = flying ? 0f : 3f;
            var te = trail.emission; te.rateOverTime = 0f; te.rateOverDistance = flying ? 0.16f : 0f;
            var pm = plasma.main; pm.simulationSpeed = flying ? 1.25f : 1f;
            steam.transform.localPosition = new Vector3(0f, -len / flick * 0.85f, 0f);
            if (!playing) { plasma.Play(); sparks.Play(); if (full) steam.Play(); trail.Play(); playing = true; }
        }

        static void SetOrder(ParticleSystem ps, int order) { ps.GetComponent<ParticleSystemRenderer>().sortingOrder = order; }

        public float Length { get { return shownLen; } }

        public void Hide()
        {
            flame.enabled = false;
            if (heat != null) heat.enabled = false;
            plasma.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            sparks.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            steam.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            trail.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            playing = false;
        }
    }
}
