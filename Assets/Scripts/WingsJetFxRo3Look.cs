using UnityEngine;

namespace ZenoniaProto
{
    /// <summary>
    /// Shared look of WingsJetFxRo3 (Mechanic T3 jet thrust, RO3 rules: Particle System + mesh + shader, no sprite frames). One material per kind
    /// for every hero (shared, never instanced), the unit quad mesh of the flame / haze, and the particle presets. Colours: wings glow #3FA8FF,
    /// white-cyan core #DCF6FF, a violet fringe #8073FF that matches the painted flame tips.
    /// </summary>
    static class WingsJetFxRo3Look
    {
        public static readonly Color Glow = new Color(0.247f, 0.659f, 1f);       // #3FA8FF (WingsCatalog mechanic glow)
        public static readonly Color Core = new Color(0.86f, 0.965f, 1f);        // #DCF6FF
        public static readonly Color Fringe = new Color(0.50f, 0.45f, 1f);       // #8073FF
        public static readonly Color Deep = new Color(0.122f, 0.435f, 0.878f);   // #1F6FE0 alpha-blended body: reads on yellow sand / snow (additive washes out, user 08/12)
        public static readonly Color Rim = new Color(0.227f, 0.133f, 0.659f);    // #3A22A8 dark violet rim

        static Material flame, heat, plasma, spark, steam, reactor, ring;
        static Mesh quad;
        static bool loaded;

        public static Material Flame { get { Load(); return flame; } }
        public static Material Heat { get { Load(); return heat; } }   // null when the GrabPass shader cannot run
        public static Material Plasma { get { Load(); return plasma; } }
        public static Material Spark { get { Load(); return spark; } }
        public static Material Steam { get { Load(); return steam; } }
        public static Material Reactor { get { Load(); return reactor; } }
        public static Material Ring { get { Load(); return ring; } }

        /// <summary>Quad from x -0.5..0.5, y +top (above the mouth) .. -1 (tip); uv.y = 0 at the mouth, 1 at the tip.</summary>
        public static Mesh Quad
        {
            get
            {
                if (quad != null) return quad;
                const float top = 0.08f;
                quad = new Mesh { name = "WingsJetRo3Quad" };
                quad.vertices = new[] { new Vector3(-0.5f, top, 0f), new Vector3(0.5f, top, 0f), new Vector3(-0.5f, -1f, 0f), new Vector3(0.5f, -1f, 0f) };
                quad.uv = new[] { new Vector2(0f, -top), new Vector2(1f, -top), new Vector2(0f, 1f), new Vector2(1f, 1f) };
                quad.triangles = new[] { 0, 1, 2, 2, 1, 3 };
                quad.bounds = new Bounds(new Vector3(0f, -0.5f, 0f), new Vector3(1.2f, 1.3f, 0.1f));
                return quad;
            }
        }

        static void Load()
        {
            if (loaded && flame != null && plasma != null) return; // re-made if a scene unload destroyed them
            loaded = true;
            Shader fallback = Shader.Find("Sprites/Default");
            Shader fs = Resources.Load<Shader>("Shaders/JetFlameRo3");
            flame = new Material(fs != null && fs.isSupported ? fs : fallback) { name = "WingsJetRo3 flame (shared)" };
            Shader hs = Resources.Load<Shader>("Shaders/JetHeatRo3");
            heat = hs != null && hs.isSupported ? new Material(hs) { name = "WingsJetRo3 heat (shared)" } : null;

            Shader ps = Resources.Load<Shader>("Shaders/LightParticle");
            if (ps == null || !ps.isSupported) ps = fallback;
            Texture2D mote = Resources.Load<Texture2D>("Sprites/fx/light-skill/portal-mote");
            Texture2D puff = Resources.Load<Texture2D>("Sprites/fx/light-skill/smoke-puff");
            plasma = Particle(ps, mote, "plasma", Glow * 1.1f, 0.45f, new Color(Deep.r, Deep.g, Deep.b, 0.85f));
            spark = Particle(ps, mote, "spark", new Color(0.7f, 1.3f, 2.2f), 0.9f, new Color(0.16f, 0.48f, 0.92f, 0.9f));
            steam = Particle(ps, puff != null ? puff : mote, "steam", new Color(0.02f, 0.04f, 0.06f), 0f, new Color(0.80f, 0.88f, 0.95f, 0.28f));

            Shader bs = Resources.Load<Shader>("Shaders/LightBlob");
            if (bs == null || !bs.isSupported) bs = fallback;
            reactor = new Material(bs) { name = "WingsJetRo3 reactor (shared)" };
            reactor.SetFloat("_Falloff", 5f);
            reactor.SetColor("_EmissionColor", new Color(0.45f, 1.0f, 2.1f));
            reactor.SetFloat("_CoreWhite", 0.9f);
            reactor.SetColor("_BodyColor", new Color(Deep.r, Deep.g, Deep.b, 0.5f));
            reactor.SetFloat("_Solid", 1.4f);
            ring = new Material(bs) { name = "WingsJetRo3 reactor ring (shared)" };
            Texture2D ringTex = Resources.Load<Texture2D>("Sprites/fx/light-skill/burst-ring");
            if (ringTex != null) ring.SetTexture("_MainTex", ringTex); else ring.SetFloat("_Hollow", 1f);
            ring.SetColor("_EmissionColor", new Color(0.3f, 0.8f, 1.7f));
            ring.SetColor("_BodyColor", new Color(0.18f, 0.36f, 0.85f, 0.75f));
            ring.SetFloat("_Solid", 1.5f);
            ring.SetColor("_RimColor", new Color(Rim.r, Rim.g, Rim.b, 0.8f));
            // same sorting order as the wing sprites (queue 3000): glow draws just after them, the haze just before (grabs the scene under the wings)
            foreach (Material m in new[] { flame, plasma, spark, steam, reactor, ring }) m.renderQueue = 3001;
            if (heat != null) heat.renderQueue = 2999;
        }

        static Material Particle(Shader sh, Texture2D tex, string name, Color emission, float coreWhite, Color body)
        {
            var m = new Material(sh) { name = "WingsJetRo3 " + name + " (shared)" };
            if (tex != null) m.SetTexture("_MainTex", tex);
            if (m.HasProperty("_EmissionColor")) m.SetColor("_EmissionColor", emission);
            if (m.HasProperty("_CoreWhite")) m.SetFloat("_CoreWhite", coreWhite);
            if (m.HasProperty("_BodyColor")) m.SetColor("_BodyColor", body);
            return m;
        }

        /// <summary>A looping Local / World particle system on a new child, stopped; renderer uses the shared material.</summary>
        public static ParticleSystem System(Transform parent, string name, Material mat, bool world, bool stretch)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main;
            main.loop = true; main.playOnAwake = false; main.startSpeed = 0f; main.gravityModifier = 0f;
            main.simulationSpace = world ? ParticleSystemSimulationSpace.World : ParticleSystemSimulationSpace.Local;
            main.scalingMode = ParticleSystemScalingMode.Hierarchy;
            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            var r = go.GetComponent<ParticleSystemRenderer>();
            r.sharedMaterial = mat;
            if (stretch) { r.renderMode = ParticleSystemRenderMode.Stretch; r.velocityScale = 0.035f; r.lengthScale = 1.2f; }
            return ps;
        }

        /// <summary>Alpha keys: fade in fast, hold, fade out (colour stays white so startColor tints).</summary>
        public static void Fade(ParticleSystem ps, float inAt, float holdTo)
        {
            var col = ps.colorOverLifetime;
            col.enabled = true;
            var g = new Gradient();
            g.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                      new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, inAt), new GradientAlphaKey(0.75f, holdTo), new GradientAlphaKey(0f, 1f) });
            col.color = g;
        }

        public static void Shrink(ParticleSystem ps, float end)
        {
            var sz = ps.sizeOverLifetime;
            sz.enabled = true;
            sz.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 1f, 1f, end));
        }
    }
}
