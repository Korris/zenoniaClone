using UnityEngine;

namespace ZenoniaProto
{
    /// <summary>
    /// Sea-floor look of an underwater map (Lunar Reef Temple, 05/12/2026; numbers from ChatGPT's design F1-F8, docs/reference/world-design/lunar-reef-temple/): it must read as the
    /// sea floor, not a land map under a blue filter, and stay cheap. Picture only (no server, no collision), never a full-screen filter / blur / distortion, hero colours untouched:
    ///  - caustics: one world quad over the painted ground, procedural shader (UnderwaterCaustics), under every unit; 36 % inside the boss court;
    ///  - glow halos (pearls, jade / violet coral, the altar): additive soft dots on the ground band, slow 4-7 s breathing +-10 %;
    ///  - kelp: swaying strips (UnderwaterSway, foot fixed) y-sorted by their foot on blocked edge tiles, ChatGPT-painted sprites;
    ///  - light shafts from the surface (top-left -> bottom-right, 25 deg, +-2 deg over 14 s), bubbles rising from fixed vents, sparse drifting plankton: above units, very faint.
    /// Crowd LOD as View25DAmbientFx (x1 / x0.5 / x0.25 particles at 8 / 20 heroes), nothing with effects off. Built by WorldBuilder for maps listed in <see cref="For"/>.
    /// </summary>
    public sealed partial class UnderwaterAmbience : MonoBehaviour
    {
        /// <summary>Placement of one underwater map (tile coordinates, y down like the rows).</summary>
        public sealed class Setup
        {
            public Vector2Int[] BubbleVents;                 // design F3: 8 vents (rock cracks, clams, coral feet), never in the middle of a camp
            public Vector3[] Shafts;                         // design F2: x tile of the foot, y tile of the foot, length tiles
            public Vector3[] Kelp;                           // design F5: foot tile x, foot tile y, variant index (12-16 clumps on edges)
            public Vector4[] Glows;                          // design F6: x, y (tiles, may be fractional), radius tiles, kind (0 pearl, 1 jade coral, 2 violet coral, 3 altar)
            public RectInt QuietRect;                        // boss court: ambient motion turned down (F7)
            public Vector2[] Jellies;                        // mood V4: glowing jellyfish drifting over the abyss (tiles, outside the walkable shelves)
        }

        public static Setup For(string mapId)
        {
            if (mapId == LunarReefTempleMap.MapId) return LunarReefTempleUnderwater.Setup;
            if (mapId == NacreveilPalaceMap.MapId) return NacreveilPalaceUnderwater.Setup; // Cancer mermaid palace village (05/12/2026)
            return null;
        }

        /// <summary>Adds the look under the map root when the map is underwater (WorldBuilder.Rebuild). 2D only: the 2.5D / 3D test views have their own lighting.</summary>
        public static void Build(Transform mapRoot, IGameMap map)
        {
            Setup s = For(map.Id);
            if (s == null || View25D.Active || Map3D.Active || !NetMode.RendersFx) return;
            var go = new GameObject("Underwater");
            go.transform.SetParent(mapRoot, false);
            var u = go.AddComponent<UnderwaterAmbience>();
            u.setup = s;
            u.BuildStatic();
        }

        const float T = 16f; // world units per tile
        static readonly Color CausticTint = new Color(0.737f, 0.910f, 0.875f, 0.28f);   // in-game review 1: 0.4 too busy -> 0.28 // #BCE8DF; design alpha 0.10-0.16 read as nothing in game (first shots), x2
        static readonly Color ShaftTint = new Color(0.78f, 0.94f, 0.906f, 1f);        // #C7F0E7 (F2)
        static readonly Color BubbleTint = new Color(0.84f, 0.96f, 0.937f, 1f);       // #D6F5EF (F3)
        static readonly Color PlanktonTint = new Color(0.77f, 0.867f, 0.83f, 1f);     // #C4DDD4 (F4)
        static readonly Color[] GlowTints = { new Color(1f, 0.945f, 0.835f), new Color(0.46f, 0.784f, 0.722f), new Color(0.647f, 0.541f, 0.812f), new Color(0.91f, 0.875f, 0.745f) };
        static readonly float[] GlowAlpha = { 0.19f, 0.13f, 0.13f, 0.15f };

        Setup setup;
        SpriteRenderer[] shafts;
        float[] shaftBaseAlpha;
        SpriteRenderer[] glows;
        float[] glowPhase;
        ParticleSystem bubbles, plankton;
        float[] ventDebt;
        float planktonDebt;

        public static Vector2 World(float tx, float ty) { return new Vector2((tx + 0.5f) * T, GameConfig.MapH - (ty + 0.5f) * T); }

        bool InQuiet(Vector2 world)
        {
            RectInt q = setup.QuietRect;
            float tx = world.x / T, ty = (GameConfig.MapH - world.y) / T;
            return q.width > 0 && tx >= q.xMin && tx <= q.xMax && ty >= q.yMin && ty <= q.yMax;
        }

        void Update()
        {
            if (!FeelConfig.FxOn) { SetVisible(false); return; }
            SetVisible(true);
            Camera cam = Camera.main;
            if (cam == null) return;
            Zone z = Zone.Main;
            int heroes = z != null ? z.Heroes.All.Count : 1;
            float lod = heroes <= 8 ? 1f : heroes <= 20 ? 0.5f : 0.25f;
            Vector2 c = cam.transform.position;
            float halfH = cam.orthographic ? cam.orthographicSize : 70f, halfW = halfH * cam.aspect;
            float t = Time.time;
            for (int i = 0; i < shafts.Length; i++)
            {
                if (shafts[i] == null) continue;
                shafts[i].transform.localRotation = Quaternion.Euler(0f, 0f, 25f + 2f * Mathf.Sin(t * 2f * Mathf.PI / 14f + i * 1.7f));
                Color k = ShaftTint; k.a = shaftBaseAlpha[i] * (0.85f + 0.15f * Mathf.Sin(t * 0.37f + i)); shafts[i].color = k;
            }
            for (int i = 0; i < glows.Length; i++)
            {
                if (glows[i] == null) continue;
                Vector4 g = setup.Glows[i];
                Color k = GlowTints[(int)g.w]; k.a = GlowAlpha[(int)g.w] * (1f + 0.1f * Mathf.Sin(t * 2f * Mathf.PI / glowPhase[i] + i));
                glows[i].color = k;
            }
            TickWater(cam, halfW, halfH, lod);
            TickBubbles(c, halfW, halfH, lod);
            TickPlankton(c, halfW, halfH, lod);
        }

        bool visible = true;
        void SetVisible(bool on)
        {
            if (visible == on) return;
            visible = on;
            foreach (Renderer r in GetComponentsInChildren<Renderer>(true)) r.enabled = on;
        }

        void TickBubbles(Vector2 c, float halfW, float halfH, float lod)
        {
            if (bubbles == null) return;
            for (int i = 0; i < setup.BubbleVents.Length; i++)
            {
                Vector2 v = World(setup.BubbleVents[i].x, setup.BubbleVents[i].y);
                if (Mathf.Abs(v.x - c.x) > halfW + 40f || Mathf.Abs(v.y - c.y) > halfH + 60f) continue;
                ventDebt[i] -= Time.deltaTime;                                           // review 1: bursts of 2-4 bubbles every 2-4 s per vent
                if (ventDebt[i] > 0f) continue;
                ventDebt[i] = Random.Range(2f, 4f) / Mathf.Max(0.25f, lod);
                int burst = Random.Range(2, 5);
                for (int b = 0; b < burst; b++)
                {
                    float rise = Random.Range(0.6f, 1.1f) * T, life = Random.Range(3f, 5f);
                    bubbles.Emit(new ParticleSystem.EmitParams
                    {
                        position = new Vector3(v.x + Random.Range(-4f, 4f), v.y + Random.Range(-2f, 3f), 0f),
                        velocity = new Vector3(Random.Range(-0.6f, 0.6f), rise, 0f),
                        startSize = Random.Range(1.2f, 3.0f),                          // 3-12 px design read as dust in game: ~8-18 px
                        startColor = new Color(BubbleTint.r, BubbleTint.g, BubbleTint.b, Random.Range(0.4f, 0.75f)),
                        startLifetime = life,
                        applyShapeToPosition = false,
                    }, 1);
                }
            }
        }

        void TickPlankton(Vector2 c, float halfW, float halfH, float lod)
        {
            if (plankton == null) return;
            planktonDebt += 20f / 11f * lod * Time.deltaTime;                          // ~20 alive in view (review 1: 15-25), life 8-14 s
            while (planktonDebt >= 1f)
            {
                planktonDebt -= 1f;
                Vector2 p = new Vector2(c.x + Random.Range(-1f, 1f) * halfW * 1.1f, c.y + Random.Range(-1f, 1f) * halfH * 1.1f);
                if (InQuiet(p) && Random.value > 0.27f) continue;                       // boss court: 27 %
                Vector2 drift = new Vector2(Random.Range(0.4f, 1.0f), Random.Range(-0.4f, 0.6f)).normalized * Random.Range(0.03f, 0.12f) * T;
                plankton.Emit(new ParticleSystem.EmitParams
                {
                    position = new Vector3(p.x, p.y, 0f), velocity = new Vector3(drift.x, drift.y, 0f),
                    startSize = Random.Range(0.25f, 0.6f),
                    startColor = new Color(PlanktonTint.r, PlanktonTint.g, PlanktonTint.b, Random.Range(0.1f, 0.2f)),
                    startLifetime = Random.Range(8f, 14f), applyShapeToPosition = false,
                }, 1);
            }
        }
    }
}
