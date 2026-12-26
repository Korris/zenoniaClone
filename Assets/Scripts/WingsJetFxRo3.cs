using UnityEngine;

namespace ZenoniaProto
{
    /// <summary>
    /// Mechanic T3 "Astral Overdrive" jet thrust, RO3 look (08/12/2026; Particle System + mesh + shader, no sprite frames, docs/sprite-rules.md).
    /// Two engines (WingsJetFxRo3Nozzle: flame cone, plasma, sparks, hover steam, flight trail, heat haze) ride the wing half that carries them,
    /// so they swing with the code flap; the back reactor (seen on the up / up-right views only) pulses a soft #3FA8FF light + an expanding ring,
    /// 1.1 s per beat hovering, 0.55 s flying. Nozzle mouths measured on Sprites/wings/mechanic-t3.png (no painted flame since 08/12: src *-noflame.png) (cell px, y down) per painted view;
    /// left dirs mirror x about the pivot. Budget: 34 particles per engine max (68 + 0 reactor) for the local hero, ~15 per engine for others.
    /// </summary>
    public static class WingsJetFxRo3
    {
        /// <summary>One engine in a painted view: mouth centre (cell px), axis towards the flame tip (px, y down), mouth width px.</summary>
        struct Jet { public float x, y, dx, dy, w; public Jet(float x, float y, float dx, float dy, float w) { this.x = x; this.y = y; this.dx = dx; this.dy = dy; this.w = w; } }

        // views: down, down-right, right (far engine hidden behind the near wing), up-right, up
        // down = the intact up view mirrored since 26/12/2026 (user: keep the whole wings behind the back); `--wings-old-cut` keeps the cut cell's mouths
        // down-right = the intact up-right cell as is (seen from the opposite side, a back piece mirrors twice)
        static readonly Jet[][] CutOld =
        {
            new[] { new Jet(255, 502, -15, 85, 34), new Jet(505, 505, 10, 85, 34) },
            new[] { new Jet(262, 507, -45, 120, 44), new Jet(480, 502, -10, 70, 18) },
        };
        internal static bool UsesCutOld(int view) { return view <= 1 && HeroLayeredView.OldCutWings; }
        static Jet[] JetsOf(int view) { return UsesCutOld(view) ? CutOld[view] : Jets[view]; }
        static readonly Jet[][] Jets =
        {
            new[] { new Jet(291, 507, -75, 130, 50), new Jet(498, 507, 60, 130, 50) },
            new[] { new Jet(267, 505, -60, 105, 40), new Jet(380, 512, 10, 105, 36) },
            new[] { new Jet(252, 525, -60, 140, 46) },
            new[] { new Jet(267, 505, -60, 105, 40), new Jet(380, 512, 10, 105, 36) },
            new[] { new Jet(300, 507, -60, 130, 50), new Jet(507, 507, 75, 130, 50) },
        };
        // reactor centre + radius (cell px) on the views that show the back; null = hidden behind the body
        static readonly Vector3?[] Reactors = { null, null, null, new Vector3(350, 430, 26), new Vector3(405, 437, 32) };

        public static WingsJetFx.Handle Attach(Transform wingRoot)
        {
            Transform l = wingRoot.Find("L_WingL"), r = wingRoot.Find("L_WingR");
            if (l == null || r == null) return null;
            return new Ro3Handle(wingRoot, l, r);
        }

        sealed class Ro3Handle : WingsJetFx.Handle
        {
            readonly Transform root, wingL, wingR;
            readonly WingsJetFxRo3Nozzle[] nozzles = new WingsJetFxRo3Nozzle[2];
            readonly MeshRenderer reactor, ring;
            readonly MaterialPropertyBlock block = new MaterialPropertyBlock();
            int shownView = -1; bool shownFlip, shownFull, shownHeat; float shownPpu;
            float beat;
            static readonly int FadeId = Shader.PropertyToID("_Fade");
            static Mesh centred;

            public Ro3Handle(Transform wingRoot, Transform l, Transform r)
            {
                root = wingRoot; wingL = l; wingR = r;
                nozzles[0] = new WingsJetFxRo3Nozzle(l, "L_JetRo3A", 0.37f);
                nozzles[1] = new WingsJetFxRo3Nozzle(r, "L_JetRo3B", 2.71f);
                reactor = Blob("L_JetRo3Reactor", WingsJetFxRo3Look.Reactor);
                ring = Blob("L_JetRo3Ring", WingsJetFxRo3Look.Ring);
                Hide();
            }

            MeshRenderer Blob(string name, Material m)
            {
                if (centred == null)
                {
                    centred = new Mesh { name = "WingsJetRo3Centred" };
                    centred.vertices = new[] { new Vector3(-0.5f, -0.5f, 0f), new Vector3(0.5f, -0.5f, 0f), new Vector3(-0.5f, 0.5f, 0f), new Vector3(0.5f, 0.5f, 0f) };
                    centred.uv = new[] { new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0f, 1f), new Vector2(1f, 1f) };
                    centred.triangles = new[] { 0, 2, 1, 2, 3, 1 };
                    centred.RecalculateBounds();
                }
                var go = new GameObject(name);
                go.transform.SetParent(root, false);
                go.AddComponent<MeshFilter>().sharedMesh = centred;
                var mr = go.AddComponent<MeshRenderer>();
                mr.sharedMaterial = m;
                mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; mr.receiveShadows = false;
                return mr;
            }

            /// <summary>The local hero gets every layer; others fewer particles, no steam, no haze (RO3 rule 12).</summary>
            bool IsLocalHero()
            {
                HeroController h = LocalPlayer.Hero;
                return h != null && root.IsChildOf(h.transform);
            }

            public override void Place(int view, bool flip, int order, float ppu, bool flying)
            {
                view = Mathf.Clamp(view, 0, 4);
                if (ppu <= 0f) ppu = 1f;
                bool full = IsLocalHero();
                bool heatOn = full && !Application.isMobilePlatform && GraphicsQuality.Current != GraphicsQuality.Level.Low;
                if (view != shownView || flip != shownFlip || full != shownFull || heatOn != shownHeat || !Mathf.Approximately(ppu, shownPpu))
                    Layout(view, flip, full, heatOn, ppu);
                Jet[] jets = JetsOf(view);
                for (int i = 0; i < nozzles.Length; i++)
                    if (i < jets.Length) nozzles[i].Tick(order, flying); else nozzles[i].Hide();
                Vector3? rc = Reactors[view];
                if (rc == null) { reactor.enabled = ring.enabled = false; return; }
                // reactor beat: a soft swell of the core + a thin ring that grows and fades on each beat
                beat += Time.deltaTime / (flying ? 0.55f : 1.1f);
                if (beat > 1f) beat -= Mathf.Floor(beat);
                float rad = rc.Value.z / ppu;
                float swell = Mathf.Exp(-beat * 6f);
                reactor.enabled = ring.enabled = true;
                reactor.sortingOrder = ring.sortingOrder = order;
                reactor.transform.localScale = Vector3.one * rad * (2.6f + 0.5f * swell);
                block.Clear(); block.SetFloat(FadeId, 0.5f + 0.5f * swell); reactor.SetPropertyBlock(block);
                ring.transform.localScale = Vector3.one * rad * Mathf.Lerp(1.6f, 4.2f, beat);
                block.SetFloat(FadeId, (1f - beat) * (1f - beat) * 0.9f); ring.SetPropertyBlock(block);
            }

            void Layout(int view, bool flip, bool full, bool heatOn, float ppu)
            {
                shownView = view; shownFlip = flip; shownFull = full; shownHeat = heatOn; shownPpu = ppu;
                Jet[] jets = JetsOf(view);
                float px = Mathf.Round(PivotX(view));
                float sx = flip ? -1f : 1f;
                for (int i = 0; i < nozzles.Length; i++)
                {
                    WingsJetFxRo3Nozzle n = nozzles[i];
                    n.Hide();
                    if (i >= jets.Length) continue;
                    Jet j = jets[i];
                    float x = (j.x - px) * sx; // screen-side offset from the spine
                    // the screen-left engine rides wingL (which draws the right half mirrored on left dirs); the side view is one whole sprite on wingL
                    Transform parent = view == 2 || x < 0f ? wingL : wingR;
                    if (n.Root.parent != parent) n.Root.SetParent(parent, false);
                    n.Root.localPosition = new Vector3(x / ppu, (PivotY(view) - j.y) / ppu, -0.0003f);
                    Vector2 a = new Vector2(j.dx * sx, -j.dy).normalized;
                    n.Root.localRotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(a.x, -a.y) * Mathf.Rad2Deg);
                    n.Configure(j.w / ppu, full, heatOn);
                }
                Vector3? rc = Reactors[view];
                if (rc != null)
                {
                    Vector3 p = new Vector3((rc.Value.x - px) * sx / ppu, (PivotY(view) - rc.Value.y) / ppu, -0.0004f);
                    reactor.transform.localPosition = p; ring.transform.localPosition = p + new Vector3(0f, 0f, 0.0001f);
                }
            }

            // pivots of Data/wings/mechanic-t3.json (the cut sprites hang from them); kept here so the table above stays in the same pixel frame
            static float PivotX(int v) { return UsesCutOld(v) ? OldPX[v] : PX[v]; }
            static float PivotY(int v) { return UsesCutOld(v) ? OldPY[v] : PY[v]; }
            static readonly float[] PX = { 395.5f, 407f, 387f, 407f, 402.5f }, PY = { 417f, 391f, 399f, 391f, 417f };
            static readonly float[] OldPX = { 389.5f, 401f }, OldPY = { 401f, 404f };

            public override void Hide()
            {
                for (int i = 0; i < nozzles.Length; i++) nozzles[i].Hide();
                reactor.enabled = ring.enabled = false;
                shownView = -1; // re-layout (and restart the emitters) on the next Place
            }
        }
    }
}
