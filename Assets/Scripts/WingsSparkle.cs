using UnityEngine;

namespace ZenoniaProto
{
    /// <summary>
    /// Sparkle motes around worn wings of the higher tiers (plans/261208-1100-warrior-wings: glow = Particle System, never sprite frames).
    /// Glow 1 (T2): a few warm-gold motes drifting up; glow 2 (T3): denser champagne + white motes, a little larger. Additive, local space under the
    /// wings root so they follow the hover bob. Only the local hero and nearby heroes pay for it (it lives on the hero's view).
    /// </summary>
    public sealed class WingsSparkle
    {
        ParticleSystem ps;
        ParticleSystemRenderer pr;
        int glow = -1;
        float glowMul = 1f;   // Visual Harmony wing glow factor of the map (EntityHarmony.WingGlow)
        string tint;
        static Material mat;

        public static WingsSparkle Attach(Transform wingsRoot)
        {
            var go = new GameObject("L_WingsSparkle");
            go.transform.SetParent(wingsRoot, false);
            go.transform.localPosition = new Vector3(0f, -1.5f, -0.001f);
            var s = new WingsSparkle { ps = go.AddComponent<ParticleSystem>() };
            s.ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            s.pr = go.GetComponent<ParticleSystemRenderer>();
            if (mat == null)
            {
                // same particle shader + soft mote as the map portals (MapPortalLightLook), Warrior champagne palette (sprite-rules RO trailer table)
                Shader sh = Resources.Load<Shader>("Shaders/LightParticle");
                Texture2D mote = Resources.Load<Texture2D>("Sprites/fx/light-skill/portal-mote");
                mat = new Material(sh != null && sh.isSupported ? sh : Shader.Find("Sprites/Default")) { name = "WingsSparkle (shared)" };
                if (mote != null) mat.SetTexture("_MainTex", mote);
                if (mat.HasProperty("_EmissionColor")) mat.SetColor("_EmissionColor", new Color(0.96f, 0.86f, 0.45f) * 0.9f);
                if (mat.HasProperty("_CoreWhite")) mat.SetFloat("_CoreWhite", 0.6f);
                if (mat.HasProperty("_BodyColor")) mat.SetColor("_BodyColor", new Color(0.96f, 0.92f, 0.49f, 0.8f));
            }
            s.pr.sharedMaterial = mat;
            var main = s.ps.main;
            main.loop = true; main.playOnAwake = false; main.startSpeed = 0f; main.gravityModifier = 0f;
            main.simulationSpace = ParticleSystemSimulationSpace.Local; main.scalingMode = ParticleSystemScalingMode.Hierarchy;
            var shape = s.ps.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            var vel = s.ps.velocityOverLifetime;
            vel.enabled = true; vel.space = ParticleSystemSimulationSpace.Local;
            vel.x = new ParticleSystem.MinMaxCurve(-0.6f, 0.6f); vel.y = new ParticleSystem.MinMaxCurve(1.2f, 2.6f); vel.z = new ParticleSystem.MinMaxCurve(0f, 0f);
            var col = s.ps.colorOverLifetime;
            col.enabled = true;
            var g = new Gradient();
            g.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                      new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.2f), new GradientAlphaKey(0.7f, 0.7f), new GradientAlphaKey(0f, 1f) });
            col.color = g;
            return s;
        }

        /// <summary>glow 0 stops; widths in local units from the body's ppu (the wings span ~0.9 H on T2, ~1.1 H on T3).</summary>
        public void Set(int level, int order, float ppu, string glowColor = null)
        {
            pr.sortingOrder = order;
            const float wg = 1f; // the Visual Harmony per-map wing glow (EntityHarmony.WingGlow) is not on this branch: full glow
            if (!Mathf.Approximately(wg, glowMul))   // the map changed: scale the particle alpha over lifetime (wing glow x0.85 in Frost Hollow)
            {
                glowMul = wg;
                var cg = ps.colorOverLifetime; var gr = new Gradient();
                gr.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                           new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(wg, 0.2f), new GradientAlphaKey(0.7f * wg, 0.7f), new GradientAlphaKey(0f, 1f) });
                cg.color = gr;
            }
            if (level == glow && glowColor == tint) return;
            glow = level; tint = glowColor;
            if (level <= 0) { ps.Stop(true, ParticleSystemStopBehavior.StopEmitting); return; }
            var main = ps.main;
            bool strong = level >= 2;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.7f, strong ? 1.3f : 1.0f);
            main.startSize = new ParticleSystem.MinMaxCurve(strong ? 0.85f : 0.5f, strong ? 1.8f : 1.0f); // T3 +20 % (ChatGPT in-game review 08/12: hard to see on snow)
            Color c;
            if (!string.IsNullOrEmpty(glowColor) && ColorUtility.TryParseHtmlString(glowColor, out c)) // class colour (WingsDef.GlowColor): its hue, a lighter core
                main.startColor = new ParticleSystem.MinMaxGradient(new Color(c.r, c.g, c.b, strong ? 1f : 0.9f), Color.Lerp(c, Color.white, strong ? 0.45f : 0.3f));
            else
                main.startColor = new ParticleSystem.MinMaxGradient(strong ? new Color(1f, 0.83f, 0.42f, 1f) : new Color(0.96f, 0.92f, 0.49f, 0.9f), strong ? new Color(1f, 0.9f, 0.6f, 1f) : new Color(0.84f, 0.76f, 0.47f, 0.8f)); // T3 warm gold #FFD36A; T2 Warrior Bright #F5EA7C / Body #D5C378
            main.maxParticles = strong ? 40 : 12;
            var em = ps.emission;
            em.rateOverTime = strong ? 7f : 4f; // ~5-8 motes alive at once on T3 (ChatGPT)
            var shape = ps.shape;
            shape.scale = new Vector3(strong ? 22f : 17f, 7f, 0f);
            ps.Play();
        }
    }
}
