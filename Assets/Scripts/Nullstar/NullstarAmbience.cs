using System.Collections.Generic;
using UnityEngine;

namespace ZenoniaProto
{
    /// <summary>
    /// Moving dread of Nullstar Wastes (06/12/2026, user: "cái map cuối cùng sao tui thấy nó ko có vẻ gì gọi là nguy hiểm vậy, phải làm cảnh vật cho nó rùng rợn lên chứ").
    /// ChatGPT's environment spec (docs/reference/world-design/xiii-forgotten-realm/nullstar-wastes/creepy-v2/nullstar-creepy-redesign-chatgpt.txt), all UNDER every unit,
    /// warning and combat FX, picture only (no server, no collision), never a full-screen filter:
    ///  1. Void Ash: sparse grey ash drifting up-right over the whole map (25-35 in view, boss court -50 %);
    ///  2. Abyssal Breath: dark soft puffs rising from void tiles >= 2 tiles from any walkable tile, so they fade before reaching a road;
    ///  3. Dead Star Pulse: two counter-rotating wine-red spiral layers + a breathing black core inside the crater;
    ///  4. Corrupted Veins: faint breathing wine glows on the cliff cracks / void-spike feet painted in the picture.
    /// While the field boss telegraphs a skill everything fades in 200 ms (veins off, crater -80 %) and comes back over 600 ms, so the warnings own the light.
    /// Crowd LOD like UnderwaterAmbience (x1 / x0.5 / x0.25 at 8 / 20 heroes). Built by WorldBuilder.
    /// </summary>
    public sealed partial class NullstarAmbience : MonoBehaviour
    {
        const float T = 16f;                                                     // world units per tile
        static readonly RectInt BossCourt = new RectInt(17, 20, 40, 14);         // Worldbreaker's Rest (boss post 36,27)
        static readonly Vector2 CraterCentre = new Vector2(35.3f, 15.4f);        // tiles, read on master-5 (dark pit x 25-46, y 10-20)
        static readonly Vector2 CraterHalf = new Vector2(9.5f, 4.6f);
        static readonly Vector2[] Veins =                                        // cliff cracks / void-spike feet with painted red light (master-5, solid tiles)
        {
            new Vector2(5, 41), new Vector2(66, 39), new Vector2(64, 36), new Vector2(70, 22), new Vector2(2, 5), new Vector2(69, 34), new Vector2(69, 4),
            new Vector2(66, 19), new Vector2(5, 30), new Vector2(2, 12), new Vector2(14, 1), new Vector2(19, 4), new Vector2(52, 3), new Vector2(18, 20),
            new Vector2(10, 44), new Vector2(58, 45), new Vector2(30, 45),
        };
        static readonly Color AshA = Hex(0xCFC5D6), AshB = Hex(0x2E2533), BreathA = Hex(0x5C4A66), BreathB = Hex(0x7A6585);   // in-game: spec #928899 / #62596D ash and #38273F / #514052 breath were invisible on the dark V3 floor / void; light + dark flakes, dusty violet mist
        static readonly Color Ember = Hex(0xF6A14B);   // Infernal Dynasty (06/12, user: "cho quái giống kiểu địa ngục"): ~30 % of the ash are rising embers, crater rim + cliff veins ember red
        static readonly Color SwirlA = Hex(0xB5452A), SwirlB = Hex(0x48162F), Core = Hex(0x151019), VeinTint = Hex(0xC34C24);

        IGameMap map;
        float ashDebt, breathDebt, quiet = 1f;                                   // quiet: 1 normal .. 0 while the boss telegraphs
        readonly List<Vector2Int> breathTiles = new List<Vector2Int>();
        SpriteRenderer swirlA, swirlB, core;
        Transform swirlPivotA, swirlPivotB;
        SpriteRenderer[] veins;

        public static bool AppliesTo(string mapId) { return mapId == NullstarWastesMap.MapId; }

        /// <summary>Adds the ambience under the map root on Nullstar Wastes (WorldBuilder.Rebuild). 2D only, like UnderwaterAmbience.</summary>
        public static void Build(Transform mapRoot, IGameMap map)
        {
            if (map == null || !AppliesTo(map.Id) || View25D.Active || Map3D.Active || !NetMode.RendersFx) return;
            var go = new GameObject("NullstarAmbience");
            go.transform.SetParent(mapRoot, false);
            var a = go.AddComponent<NullstarAmbience>();
            a.map = map;
            a.BuildStatic();
        }

        static Color Hex(int rgb) { return new Color(((rgb >> 16) & 255) / 255f, ((rgb >> 8) & 255) / 255f, (rgb & 255) / 255f, 1f); }

        static Vector2 World(float tx, float ty) { return new Vector2((tx + 0.5f) * T, GameConfig.MapH - (ty + 0.5f) * T); }

        static bool InCourt(Vector2 world)
        {
            float tx = world.x / T, ty = (GameConfig.MapH - world.y) / T;
            return tx >= BossCourt.xMin && tx <= BossCourt.xMax && ty >= BossCourt.yMin && ty <= BossCourt.yMax;
        }

        void Update()
        {
            if (!FeelConfig.FxOn) { SetVisible(false); return; }
            SetVisible(true);
            Camera cam = Camera.main;
            if (cam == null) return;
            bool cast = BossTelegraphing();
            quiet = Mathf.MoveTowards(quiet, cast ? 0f : 1f, Time.deltaTime / (cast ? 0.2f : 0.6f));
            Zone z = Zone.Main;
            int heroes = z != null ? z.Heroes.All.Count : 1;
            float lod = heroes <= 8 ? 1f : heroes <= 20 ? 0.5f : 0.25f;
            Vector2 c = cam.transform.position;
            float halfH = cam.orthographic ? cam.orthographicSize : 70f, halfW = halfH * cam.aspect;
            float t = Time.time;
            TickCrater(t);
            TickVeins(t);
            TickAsh(c, halfW, halfH, lod);
            TickBreath(c, halfW, halfH, lod, t);
        }

        static bool BossTelegraphing()
        {
            IReadOnlyList<Monster> all = Monster.All;
            for (int i = 0; i < all.Count; i++) if (all[i] != null && all[i].UsesSkills && all[i].IsWantedTelegraphing) return true;
            return false;
        }

        bool visible = true;
        void SetVisible(bool on)
        {
            if (visible == on) return;
            visible = on;
            foreach (Renderer r in GetComponentsInChildren<Renderer>(true)) r.enabled = on;
        }
    }
}
