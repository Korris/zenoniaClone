using UnityEngine;

namespace ZenoniaProto
{
    /// <summary>
    /// One painted "Glacial Lance" of Frost Barrage v5 (WizardFrostBarrageHybridFx; ChatGPT docs/reference/vfx-hybrid-recipe/
    /// frost-barrage-v5-glacial-storm-chatgpt.md section B) shot down out of the cloud onto a ground point: a thick faceted ice crystal
    /// (frost-lance-v5: 2 x 2, cells 0-2 normal, 3 = finisher; painted LYING, tip RIGHT at ~0.9 of the cell width) drawn as painted GLASS like the
    /// approved Absolute Frost crystals (shader HybridFxGlassShard / PaintedGlass.cginc, painted alpha x 1.3 so it reads on snow), turned along
    /// the fall as seen on screen, accelerating (P = start + (end - start) t^1.7), stretched a little at the end, dragging TWO ribbons (a sharp
    /// white-cyan core + a soft cold-air band) that never swallow the crystal. Fallback: v3 frost-shard (tip right) as a hybrid sprite.
    /// The tip touches the ground exactly `fallMs` after launch (caller launches at hit - fallMs). Driven by GameClock; parented under the
    /// skill's host, so a map change clears it. Strangers' lances: no ribbon (rule 12).
    /// </summary>
    public sealed class WizardFrostShardFall : MonoBehaviour
    {
        const float LanceAlpha = 1.12f;                                           // review r1 P1.3: pale faces ~0.38, deep ~0.56, white 0.85+
        static readonly Material[] Lances = new Material[4];
        static Shader fistGlass;
        static bool fistGlassFailed;
        Transform root;

        /// <summary>Lance cell `v` drawn as painted glass with the flying-object readability boost of HybridFxGlassFist (Cryo Punch glass test:
        /// plain AF glass turned a fast crystal into a white ghost on snow / sand, r1 capture too): pale-face alpha floor, the painted dark outline
        /// near opaque (review r1 P1.3: outline 0.9-0.95), inner light 0.15 (-20 %). Falls back to HybridFxGlassShard, then to the hybrid sprite.</summary>
        static Material LanceLook(int v)
        {
            if (Lances[v] != null) return Lances[v];
            Material src = HybridFxAssets.GlassCell(WizardFrostBarrageHybridFx.LanceV5, 2, v, LanceAlpha);
            if (fistGlass == null && !fistGlassFailed)
            {
                fistGlass = Resources.Load<Shader>("Shaders/HybridFxGlassFist");
                fistGlassFailed = fistGlass == null || !fistGlass.isSupported;
            }
            if (fistGlassFailed || src == null) return Lances[v] = src;
            var m = new Material(fistGlass) { name = "FrostLance_" + v };
            m.mainTexture = src.mainTexture; m.mainTextureScale = src.mainTextureScale; m.mainTextureOffset = src.mainTextureOffset;
            m.SetFloat("_MinAlpha", 0.62f); m.SetFloat("_OutlineAlpha", 0.95f);   // review V3 P1.2: 0.93 -> 0.95 m.SetFloat("_Core", 0.06f);
            // review r2 P1.2 (white facets still ruled on snow): inner light 0.12, white facet x0.9, deep faces a little richer (sat x1.1)
            m.SetFloat("_Emis", 0.12f); m.SetFloat("_WhiteAlpha", 0.7f); m.SetFloat("_WhiteEmis", 0.135f); m.SetFloat("_Sat", 1.32f);
            return Lances[v] = m;
        }
        MeshRenderer head;
        TrailRenderer core, band;
        Vector2 ground, from;
        Vector3 tipToCentre;
        float fallMs, age, q, stretch, alpha0;
        bool landed;

        /// <summary>Lance landing on ground point `ground` after `fallMs`, from picture offset `sky` (x right, y up) of it. `len` = visible
        /// crystal length (units), `trailW` (units) / `trailS` (s) = ribbon (0 = none), `variant` 0..3 of the sheet, `stretch` = extra length at the end.</summary>
        public static void Launch(ClericLightFx host, Vector2 ground, Vector2 sky, float fallMs, float len, float alpha, float trailW, float trailS, int variant, float stretch = 0.12f)
        {
            if (!FeelConfig.FxOn) return;
            var go = new GameObject("BmFrostLance");
            go.transform.SetParent(host.transform, false);
            var s = go.AddComponent<WizardFrostShardFall>();
            s.root = go.transform; s.ground = ground; s.from = sky; s.fallMs = Mathf.Max(30f, fallMs); s.stretch = stretch;
            s.root.position = HybridFxAssets.Point(ground, sky);
            bool v5 = WizardFrostBarrageHybridFx.Has(WizardFrostBarrageHybridFx.LanceV5);
            Material m = v5 ? LanceLook(variant & 3) : HybridFxAssets.Cell(WizardFrostBarrageHybridFx.ShardTex, 1, 0, 0.6f);
            s.q = len / (v5 ? 0.8f : 180f / 256f);                                // painted crystal length share of its cell
            s.head = LightSkillAssets.Quad(s.root, "Lance", m, false, FeelConfig.FxOrder - 12);
            s.alpha0 = alpha * (host.Own ? 1f : host.Lod == FxTier.Near ? 0.85f : 0.6f);
            LightSkillAssets.Set(s.head, 0f);                                     // review r2 P1.1: born in the cloud's belly, fading in over 65 ms
            s.head.transform.rotation = HybridFxAssets.Billboard(ScreenDeg(ground, sky));   // tip = cell +x
            s.tipToCentre = new Vector3(v5 ? -0.4f : -0.35f, 0f, 0f);             // keep the TIP on the flight point (the root), the body behind it
            if (trailW > 0f)
            {
                // review r1 P2: soft cold-air band ~0.14 H alpha 0.28 + a thin bright core, 100-130 ms: never swallowing the crystal
                s.band = HybridRibbonTrail.Make(s.root, BattlemageHybridArt.IceStrip, trailW * 0.45f, Mathf.Max(0.1f, trailS * 1.4f), new Color(0.77f, 0.96f, 1f, len < BattlemageLook.H ? 0.22f : 0.28f), new Color(0.21f, 0.6f, 0.93f), host.Lod, -2);
                s.core = HybridRibbonTrail.Make(s.root, BattlemageHybridArt.IceStrip, trailW * 0.2f, trailS, new Color(0.95f, 0.99f, 1f, 0.9f), new Color(0.49f, 0.86f, 0.96f), host.Lod, -1);
            }
            s.Place(0f);
        }

        /// <summary>Screen angle (deg) of the fall from picture offset `sky` down to `ground` (any camera on the 2.5D maps).</summary>
        static float ScreenDeg(Vector2 ground, Vector2 sky)
        {
            Camera cam = Camera.main;
            if (!ClericLightFx.Deep || cam == null) return Mathf.Atan2(-sky.y, -sky.x) * Mathf.Rad2Deg;
            Vector3 a = cam.WorldToScreenPoint(HybridFxAssets.Point(ground, sky)), b = cam.WorldToScreenPoint(HybridFxAssets.Point(ground, Vector2.zero));
            return Mathf.Atan2(b.y - a.y, b.x - a.x) * Mathf.Rad2Deg;
        }

        void Place(float u)
        {
            float p = Mathf.Pow(u, 1.7f), k = 1f + stretch * u * u;              // accelerating; stretched in the last part of the fall
            // review r2 P1.1: the lance is pushed OUT of the cloud's belly: its tail stays near the release point until it has travelled its own length
            k *= Mathf.Clamp(0.45f + from.magnitude * p / Mathf.Max(0.01f, q * 0.8f), 0.45f, 1f);
            root.position = HybridFxAssets.Point(ground, from * (1f - p));
            head.transform.localScale = new Vector3(q * k, q, 1f);               // lying lance: length along x
            head.transform.position = root.position + head.transform.rotation * Vector3.Scale(tipToCentre, head.transform.localScale);
        }

        void Update()
        {
            if (root == null) return;
            age += GameClock.Dt * 1000f;
            float u = Mathf.Clamp01(age / fallMs);
            Place(u);
            if (age < 90f) LightSkillAssets.Set(head, alpha0 * Mathf.Clamp01(age / 65f));
            // review r2 P1.1: for the first 25 % of its fall the lance sorts BEHIND the cloud (Band.Over -8 = FxOrder - 28): born inside the belly
            head.sortingOrder = age < fallMs * 0.25f ? FeelConfig.FxOrder - 29 : FeelConfig.FxOrder - 12;
            head.enabled = FeelConfig.FxOn && !landed;
            bool emit = FeelConfig.FxOn && !landed;
            if (core != null) core.emitting = emit;
            if (band != null) band.emitting = emit;
            if (u >= 1f && !landed)
            {
                landed = true;                                                    // the impact (WizardFrostBarrageImpactFx) takes over now
                head.enabled = false;
                if (core != null) core.emitting = false;
                if (band != null) band.emitting = false;
                Destroy(gameObject, 0.15f);
            }
        }
    }
}
