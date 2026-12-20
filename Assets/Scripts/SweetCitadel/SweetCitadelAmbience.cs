using System.Collections.Generic;
using UnityEngine;

namespace ZenoniaProto
{
    /// <summary>
    /// Sweet Citadel map 1 "living world" (14/12/2026, ChatGPT plan docs/reference/art-direction/sweet-citadel-map/sweet-citadel-living-world-plan-chatgpt.txt,
    /// first-playable checklist): picture only, client only, no server, no collision.
    ///  1. chocolate river: flowing surface shader over the painted bed (SweetChocolateRiver, ChocolateRiver.shader);
    ///  2. floating candies: pooled sprites drifting down three lanes, hidden under the wafer bridges (SweetFloatingCandies);
    ///  3. wind sway: cotton-candy trees, bushes, flowers, lollipops, candy canes bend with the Beach 1 sway shader and the shared gust (SweetCitadelDecor);
    ///  4. tea steam from the giant teapot and two cups (SweetTeaSteam); the tea set sorts as one group with the table (SweetCitadelDecor).
    ///  5. sugar sparkles + garden petals (SweetAmbientLife); tall props thin out while the hero is behind them (SweetPropFade).
    /// Contact / cast shadows of the blocking props come from the shared StaticPropShadows (names: trees, rocks...). Built by WorldBuilder, 2D only.
    /// Crowd LOD like SunshoreAmbience (candies / steam x1 / x0.5 / x0.25 at 8 / 20 heroes); the river and the sway never stop.
    /// </summary>
    public sealed class SweetCitadelAmbience : MonoBehaviour
    {
        internal const float T = 16f;                                // world units per tile
        internal const float HeroH = 35.65f;                         // Astral Kin hero height (world units), "H" of the plan
        internal const string Art = "Sprites/fx/sweet-citadel/";

        TileMapBase tiles;
        SweetFloatingCandies candies;
        SweetTeaSteam steam;
        SweetAmbientLife life;
        SweetPropFade fade;
        SweetCitadel2Atmosphere atmo;   // map 2 only (16/12/2026)
        readonly List<Renderer> all = new List<Renderer>();
        bool visible = true;
        float nextLog = 3f;

        /// <summary>Map 2 (V5.0 96 x 96): petals over the flower meadows between the plaza and the south fields (tiles: x, y from the top, w, h).</summary>
        static readonly Rect Map2Gardens = new Rect(6f, 34f, 84f, 30f);

        public static bool AppliesTo(IGameMap map) { return SweetCitadelMaps.Is(map); }

        /// <summary>Adds the living layer under the map root (WorldBuilder.Rebuild, after MapScenery built the props). 2D only.</summary>
        public static void Build(Transform mapRoot, IGameMap map)
        {
            if (!AppliesTo(map) || View25D.Active || Map3D.Active || !NetMode.RendersFx) return;
            var go = new GameObject("SweetCitadelAmbience");
            go.transform.SetParent(mapRoot, false);
            var a = go.AddComponent<SweetCitadelAmbience>();
            a.tiles = map as TileMapBase;
            var sc = map as ISweetCitadelMap;
            SweetCitadelPropData data = sc != null ? sc.Data : new SweetCitadelPropData();
            SweetCitadelDecor.Build(go.transform, mapRoot, data, a.all);
            SweetChocolateRiver.Lanes lanes = SweetChocolateRiver.Build(go.transform, a.tiles, a.all);
            if (lanes != null) a.candies = new SweetFloatingCandies(go.transform, lanes, a.all);
            a.steam = new SweetTeaSteam(go.transform, data.Emitters, a.all);
            a.life = new SweetAmbientLife(go.transform, a.all, SweetCitadel2Map.Is(map) ? Map2Gardens : SweetAmbientLife.Map1Garden);
            a.fade = new SweetPropFade(mapRoot);
            if (SweetCitadel2Map.Is(map))
            {
                a.atmo = new SweetCitadel2Atmosphere(go.transform, map, a.all);
                a.life.SparkleCap = 4;
                a.life.AirOrder = GameConfig.GroundOrder + 11;
            }
        }

        /// <summary>World point of a tile coordinate (x from the west, y from the top, both in tiles, sub-tile allowed).</summary>
        internal static Vector2 World(float tx, float ty) { return new Vector2(tx * T, GameConfig.MapH - ty * T); }

        /// <summary>Loads Sprites/fx/sweet-citadel/&lt;name&gt; as a centred sprite (null when missing).</summary>
        internal static Sprite Load(string name, Vector2 pivot)
        {
            Texture2D tex = SpriteSheet.TryLoad(Art + name);
            if (tex == null) return null;
            Sprite s = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), pivot, 100f, 0, SpriteMeshType.FullRect);
            s.name = name;
            return s;
        }

        /// <summary>The loaded sprites name0, name1 ... until the first missing one.</summary>
        internal static Sprite[] LoadSet(string name, int max)
        {
            var list = new List<Sprite>();
            for (int i = 0; i < max; i++)
            {
                Sprite s = Load(name + i, new Vector2(0.5f, 0.5f));
                if (s == null) break;
                list.Add(s);
            }
            return list.ToArray();
        }

        /// <summary>Leaving the map: units (the hero survives the map change) get their neutral colour back.</summary>
        void OnDestroy() { if (atmo != null && atmo.unitLight != null) atmo.unitLight.ResetAll(); }

        void Update()
        {
            SharedWindGust.Tick(Time.deltaTime);
            bool on = FeelConfig.FxOn;
            if (on != visible) { visible = on; foreach (Renderer r in all) if (r != null) r.enabled = on; }
            if (!on) return;
            Camera cam = Camera.main;
            if (cam == null) return;
            Zone z = Zone.Main;
            int heroes = z != null ? z.Heroes.All.Count : 1;
            float lod = heroes <= 8 ? 1f : heroes <= 20 ? 0.5f : 0.25f;
            Vector2 c = cam.transform.position;
            float halfH = cam.orthographic ? cam.orthographicSize : 80f, halfW = halfH * cam.aspect;
            float t = Time.time, dt = Time.deltaTime;
            if (candies != null) candies.Tick(t, dt, c, halfW, halfH, lod);
            if (steam != null) steam.Tick(t, dt, c, halfW, halfH, lod);
            if (life != null) life.Tick(t, dt, c, halfW, halfH, lod);
            if (fade != null) fade.Tick(dt, c, halfW, halfH);
            if (atmo != null) atmo.Tick(t, dt, c, halfW, halfH, lod);
            if (t >= nextLog)   // test-build diagnostics (14/12, first in-game run showed no candies / steam): one line every 5 s
            {
                nextLog = t + 5f;
                Debug.Log("[ZenoniaProto] SweetCitadel ambience: candies " + (candies != null ? candies.Describe() : "none") + ", steam " + (steam != null ? steam.Describe() : "none")
                          + ", cam " + c + " half " + halfW.ToString("F0") + "x" + halfH.ToString("F0"));
            }
        }
    }
}
