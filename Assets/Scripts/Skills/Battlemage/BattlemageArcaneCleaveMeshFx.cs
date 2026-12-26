using UnityEngine;

namespace ZenoniaProto
{
    /// <summary>
    /// BM01 Arcane Cleave "cách 3" (22/12/2026, user: "cùng chatgpt pham tan plus làm cách mới này"; ChatGPT plan ASTERIA ARCANE CLEAVE VFX
    /// MODERNIZATION V1.0, chat https://chatgpt.com/c/6b2a920c-a988-83ec-a0e5-79a7586fbdd4): procedural crescent meshes + custom shader +
    /// Particle System, textures hand-painted by ChatGPT on black (Resources/Sprites/classes/wizard/skills/astral-kin/arcane-cleave/mesh/):
    ///  L01 core edge  + L02 energy body : one crescent mesh, T02 edge mask + T01 energy flow scrolling along the arc;
    ///  L03 secondary trails             : two thinner crescents (T06 wisp) inside / outside, later and shorter;
    ///  L04 celestial stars              : ParticleSystem, T04 stars born at the sweep head + a burst along the arc at the hit, spinning, shrinking;
    ///  L05 glow                         : ParticleSystem, T05 soft glows at the staff (release) and along the arc (hit), low opacity;
    ///  L06 dissolve                     : shader noise dissolve (tail first) + violet dust (T05, tiny) drifting up from the arc.
    /// Timing (ms from cast): swing 170, reveal 160 -> 290, hit 300 flash, trails 190-520, stars 160-700, dissolve 330 -> 650.
    /// </summary>
    public static class BattlemageArcaneCleaveMeshFx
    {
        const string Dir = "Sprites/classes/wizard/skills/astral-kin/arcane-cleave/mesh/";
        static Material slash, particle;
        static Texture2D flow, edge, wisp, star, glow;
        static bool tried;

        public static bool Ready
        {
            get
            {
                if (!tried)
                {
                    tried = true;
                    Shader s = Resources.Load<Shader>("Shaders/ArcaneCleaveMeshSlash"), p = Resources.Load<Shader>("Shaders/ArcaneCleaveMeshParticle");
                    flow = Tex("t01-energy-flow", TextureWrapMode.Repeat); edge = Tex("t02-edge-mask", TextureWrapMode.Clamp);
                    wisp = Tex("t06-energy-wisp", TextureWrapMode.Repeat); star = Tex("t04-celestial-star", TextureWrapMode.Clamp);
                    glow = Tex("t05-soft-glow", TextureWrapMode.Clamp);
                    if (s != null && s.isSupported && p != null && p.isSupported && flow != null && edge != null && wisp != null && star != null && glow != null)
                    {
                        slash = new Material(s) { name = "BmCleaveMeshSlash", hideFlags = HideFlags.DontSave };
                        slash.SetTexture("_NoiseTex", BattlemageArcaneCleaveNoiseTexture.Get);
                        particle = new Material(p) { name = "BmCleaveMeshParticle", hideFlags = HideFlags.DontSave };
                    }
                    else Debug.LogWarning("[ZenoniaProto] Arcane Cleave mesh VFX: shader or texture missing under " + Dir + ", sprite swipe kept");
                }
                return slash != null;
            }
        }

        static Texture2D Tex(string name, TextureWrapMode wrap)
        {
            Texture2D t = Resources.Load<Texture2D>(Dir + name);
            if (t != null) t.wrapMode = wrap;
            return t;
        }

        static int particlesOnly = -1;
        /// <summary>`--cleave-particles-only` (ChatGPT C2 capture "Particle Only"): plan C draws only its stars / glows / dust.</summary>
        public static bool ParticlesOnly
        {
            get
            {
                if (particlesOnly < 0) particlesOnly = System.Array.IndexOf(Bootstrap.LaunchArgs ?? System.Environment.GetCommandLineArgs(), "--cleave-particles-only") >= 0 ? 1 : 0;
                return particlesOnly == 1;
            }
        }

        /// <summary>T01 energy flow (R3), also scrolled inside the painted body by the plan C sprite shader.</summary>
        public static Texture2D Flow { get { return Ready ? flow : null; } }

        /// <summary>
        /// Plan C1 "Hybrid" (ChatGPT pham tan, bm01-ab-score-r3-pham-tan.txt §6): the painted crescent (BattlemageArcaneCleaveSpriteSwipe) is the
        /// body; this adds B's moving parts on the SAME arc: an invisible guide arc (sprite geometry: ground deg aim+82 -> aim-82, outer edge
        /// `reach`, inner ~0.59 reach, ground squash) that the particles follow, the two wisp meshes (alpha 0.28 / 0.15, delay 30 / 55 ms, 78 % /
        /// 52 % long) and the star / glow / dust particles. Reveal 160 -> 300 ms like the sprite, dissolve 330 -> 540 ms.
        /// </summary>
        public static void SpawnHybridExtras(ClericLightFx fx, float swingMs, float hitMs, float aim, float reach, float lift, Vector2 staffTip, int order,
            SpriteRenderer blade)
        {
            if (fx == null || !Ready) return;
            float t0 = swingMs - 10f, a0 = aim + 82f, a1 = aim - 82f, sq = ClericLightFx.Squash, w = ParticlesOnly ? 0f : 1f;
            // C4 (bm01-c3-hold-pham-tan.txt): body held 300-450 ms, dissolving 450-680 ms: guide / wisps / dust follow that window
            var guide = BattlemageArcaneCleaveMeshLayer.Add(fx, slash, null, null, 1f, t0, hitMs - t0, hitMs + 150f, 230f, a0, a1, 1.1f * reach, 0.45f * reach, lift, 0f, order, sq);
            // C3 fix (bm01-c3-offset-pham-tan.txt): the wisps ride on the painted body's transform (same pivot / turn / grow / squash) so they can
            // never drift into a second slash; sprite-local units: body outer radius BodyR, thickness BodyT; wisps at 104 % / 108 % of the
            // body radius, 12 % / 7 % of its thickness, alpha 0.55 / 0.30, delay 25 / 50 ms (reveal / opacity only), tint #D9B0FF / #AC69F0
            const float BodyR = 0.54f, BodyT = 0.25f, Span = 164f;
            if (blade != null)
            {
                BattlemageArcaneCleaveMeshLayer.Add(fx, slash, wisp, null, 1f, t0 + 25f, 140f, hitMs + 140f, 220f, 82f - Span * 0.14f, -82f + Span * 0.08f,
                    1.04f * BodyR, 0.12f * BodyT, 0f, 0.55f * w, order - 1, 1f)?.AttachTo(blade, new Color(0.851f, 0.690f, 1f));
                BattlemageArcaneCleaveMeshLayer.Add(fx, slash, wisp, null, 1.2f, t0 + 50f, 120f, hitMs + 150f, 200f, 82f - Span * 0.38f, -82f + Span * 0.1f,
                    1.08f * BodyR, 0.07f * BodyT, 0f, 0.3f * w, order - 1, 1f)?.AttachTo(blade, new Color(0.675f, 0.412f, 0.941f));
            }
            if (guide == null) return;
            var go = new GameObject("BmCleaveHybridParticles");
            go.transform.SetParent(fx.transform, false);
            go.AddComponent<BattlemageArcaneCleaveMeshParticles>().Init(fx, guide, particle, star, glow, t0, hitMs, staffTip, order + 2);
        }

        /// <summary>Builds the 6 layers on `fx` (host clock = ms since cast). `aim` ground deg, `half` half cone (deg), `r` reach (units).</summary>
        public static void Spawn(ClericLightFx fx, float swingMs, float hitMs, float aim, float half, float r, float lift, Vector2 staffTip, int order)
        {
            if (fx == null || !Ready) return;
            // R2 (bm01-ab-score-r1-pham-tan.txt): arc 12 deg wider, body 14 % thinner, centre raised 0.12 hero heights; reveal ends at the hit,
            // dissolve 330 -> 600 ms (only particles left at 0.60 s); wisps faint (0.35 / 0.20) and thin (~12 % of the body)
            float t0 = swingMs - 10f, a0 = aim + half + 6f, a1 = aim - half - 6f, lifted = lift + 0.12f * BattlemageLook.H;
            // R3: main mesh gone by ~540 ms (dissolve 330 -> 540); wisps fainter (0.28 / 0.15) and shorter (78 % / 52 % of the main arc)
            float span = a0 - a1;
            var main = BattlemageArcaneCleaveMeshLayer.Add(fx, slash, flow, edge, 1.5f, t0, hitMs - t0, hitMs + 30f, 210f, a0, a1, 0.98f * r, 0.36f * r, lifted, 1f, order);
            BattlemageArcaneCleaveMeshLayer.Add(fx, slash, wisp, null, 1f, t0 + 30f, 140f, hitMs, 190f, a0 - span * 0.14f, a1 + span * 0.08f, 0.8f * r, 0.05f * r, lifted, 0.28f, order - 1);
            BattlemageArcaneCleaveMeshLayer.Add(fx, slash, wisp, null, 1.2f, t0 + 55f, 120f, hitMs + 20f, 170f, a0 - span * 0.38f, a1 + span * 0.1f, 1.07f * r, 0.04f * r, lifted, 0.15f, order - 1);
            if (main == null) return;
            var go = new GameObject("BmCleaveMeshParticles");
            go.transform.SetParent(fx.transform, false);
            var d = go.AddComponent<BattlemageArcaneCleaveMeshParticles>();
            d.Init(fx, main, particle, star, glow, t0, hitMs, staffTip, order + 2);
        }
    }
}
