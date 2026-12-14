using System.Collections.Generic;
using UnityEngine;

namespace ZenoniaProto
{
    /// <summary>
    /// Sunshore Beach "living map" (12/12/2026, ChatGPT spec docs/reference/art-direction/beach-tone/sunshore-beach/living/sunshore-living-map-spec-chatgpt.txt:
    /// warm, dreamy, slow soft motion, many low-alpha layers; priorities water + light + bird shadows + tree sway). Picture only: no server, no collision.
    ///  1. tree sway: every ssb* prop of SunshoreBeachProps is redrawn as a bending strip mesh (SunshoreSway shader, foot fixed, per-plant phase,
    ///     palms swing more and slower than bushes) with one shared gust every 7-12 s;
    ///  2. shore wash: ChatGPT foam strips laid along every water edge next to sand, sliding in and out 2.4-3.2 s, low alpha;
    ///  3. water sparkles + golden motes: a small pool of additive glints re-spawned on water tiles / in the air around the camera;
    ///  4. waterfalls: the 8-frame ChatGPT flipbook over the painted fall (10 fps, half alpha so the painting shows through) + mist puffs;
    ///  5. bird shadows: a group of 3-5 gulls every 5-9 s, a flock every 12-20 s (13/12/2026: lone gulls read as stray), gliding across the view (alpha 0.08-0.16, 3 wing poses);
    ///  6. god rays: soft diagonal light layers fixed on a world grid (they no longer follow the camera, 13/12/2026) (additive, alpha 0.05-0.12, sun highlight #FFF1D2).
    /// Textures: Sprites/fx/sunshore/*.png (Tools/cut-sunshore-living-textures.py). Crowd LOD like UnderwaterAmbience (x1 / x0.5 / x0.25 at 8 / 20 heroes).
    /// Built by WorldBuilder; 2D only (like the other ambiences). Also drives SunshoreHarmony's hero-layer material pass.
    /// </summary>
    public sealed partial class SunshoreAmbience : MonoBehaviour
    {
        const float T = 16f;                       // world units per tile
        const string Art = "Sprites/fx/sunshore/";
        static readonly Color SunHighlight = new Color(1f, 0xF1 / 255f, 0xD2 / 255f, 1f);
        static readonly Color BirdShade = new Color(0.20f, 0.17f, 0.14f, 1f);   // warm dark brown on sand, reads as shade, never black

        /// <summary>The painted waterfalls (tiles: x0, x1, top row, bottom row incl. the foam), read on the solids review crops. Vivid repaint (12/12 night):
        /// ONE waterfall, the river's source in the north cliffs; v2 (13/12, 144x96) read on the joined picture's tile grid. It is on Beach 1 since the 13/12 split.</summary>
        static readonly Vector4[] Beach1Falls = { new Vector4(65.2f, 68.0f, 2.8f, 10.4f) };
        static readonly Vector4[] NoFalls = { };
        Vector4[] Falls { get { return map != null && map.Id == SunshoreBeach1Map.MapId ? Beach1Falls : NoFalls; } }

        IGameMap map;
        TileMapBase tiles;
        float gust, gustTimer = 8f, gustAge = -1f;
        static readonly int GustId = Shader.PropertyToID("_SunshoreGust");

        public static bool AppliesTo(string mapId) { return SunshoreBeachMap.Is(mapId); }   // both halves since the 13/12 split

        /// <summary>Adds the ambience under the map root on Sunshore Beach (WorldBuilder.Rebuild, after MapScenery built the props). 2D only.</summary>
        public static void Build(Transform mapRoot, IGameMap map)
        {
            if (map == null || !AppliesTo(map.Id) || View25D.Active || Map3D.Active || !NetMode.RendersFx) return;
            var go = new GameObject("SunshoreAmbience");
            go.transform.SetParent(mapRoot, false);
            var a = go.AddComponent<SunshoreAmbience>();
            a.map = map;
            a.tiles = map as TileMapBase;
            SunshoreGroundCover.Build(mapRoot);   // free-placed ground cover + grass-edge pieces (13/12 depth pass), static meshes
            a.BuildSway(mapRoot);
            a.GradeDecor(mapRoot);
            a.BuildFoam();
            a.BuildFalls();
            a.BuildRays();
            a.BuildPools();
        }

        static Vector2 World(float tx, float ty) { return new Vector2(tx * T, GameConfig.MapH - ty * T); }

        static Sprite Load(string name, Vector2 pivot)
        {
            Texture2D tex = SpriteSheet.Load(Art + name);
            if (tex == null) return null;
            Sprite s = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), pivot, 100f, 0, SpriteMeshType.FullRect);
            s.name = name; // SpawnMote tells bokeh from dots by name
            return s;
        }

        char Cell(int tx, int ty) { return tiles != null ? tiles.CharAt(tx, ty) : 'R'; }

        void Update()
        {
            if (SunshoreHarmony.ActiveFor(map)) SunshoreHarmony.TickMaterials();
            bool on = FeelConfig.FxOn;
            SetVisible(on);
            if (!on) return;
            Camera cam = Camera.main;
            if (cam == null) return;
            Zone z = Zone.Main;
            int heroes = z != null ? z.Heroes.All.Count : 1;
            float lod = heroes <= 8 ? 1f : heroes <= 20 ? 0.5f : 0.25f;
            Vector2 c = cam.transform.position;
            float halfH = cam.orthographic ? cam.orthographicSize : 80f, halfW = halfH * cam.aspect;
            float t = Time.time, dt = Time.deltaTime;
            TickGust(dt);
            TickFoam(t, c, halfW, halfH);
            TickFalls(t, dt);
            TickRays(t, c, halfW, halfH);
            TickPools(t, dt, c, halfW, halfH, lod);
            TickBirds(t, dt, c, halfW, halfH);
        }

        /// <summary>One gust every 7-12 s: 1 s up, 1.5 s hold, 2 s down (spec layer 15). Shared by every plant through a global shader value.</summary>
        void TickGust(float dt)
        {
            if (gustAge < 0f)
            {
                gustTimer -= dt;
                if (gustTimer <= 0f) { gustAge = 0f; gustTimer = Random.Range(7f, 12f); }
            }
            else
            {
                gustAge += dt;
                gust = gustAge < 1f ? Mathf.SmoothStep(0f, 1f, gustAge) : gustAge < 2.5f ? 1f : Mathf.SmoothStep(1f, 0f, (gustAge - 2.5f) / 2f);
                if (gustAge > 4.5f) { gustAge = -1f; gust = 0f; }
            }
            Shader.SetGlobalFloat(GustId, gust);
        }

        readonly List<Renderer> all = new List<Renderer>();
        bool visible = true;

        void SetVisible(bool v)
        {
            if (v == visible) return;
            visible = v;
            foreach (Renderer r in all) if (r != null) r.enabled = v;
        }
    }
}
