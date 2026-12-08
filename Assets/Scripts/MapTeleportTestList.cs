using System.Collections.Generic;
using UnityEngine;

namespace ZenoniaProto
{
    /// <summary>
    /// TEST builds only, offline (07/12/2026, user: "khi áº¥n M sáº½ ra danh sÃ¡ch map, áº¥n vÃ o Ä‘Ã¢u sáº½ biáº¿n tá»›i Ä‘Ã³"): while the M world map is open,
    /// a list of EVERY map (live, unlinked test maps, legacy) stands at the left edge; a click swaps to that map at once (MapTransfer.Instant)
    /// and drops the hero on its PlayerStart. Hidden in release builds and online (the zone server owns the map there).
    /// </summary>
    public class MapTeleportTestList : MonoBehaviour
    {
        static MapTeleportTestList instance;
        Vector2 scroll;
        GUIStyle button, title;

        public static void Attach(GameObject root)
        {
            if (ReleaseBuild.IsRelease || instance != null) return;
            instance = root.AddComponent<MapTeleportTestList>();
        }

        static bool Shown { get { return WorldMapWindow.IsOpen && NetMode.IsOffline && GameSession.Hero != null; } }

        void OnGUI()
        {
            if (!Shown) return;
            if (button == null)
            {
                button = new GUIStyle(GUI.skin.button) { alignment = TextAnchor.MiddleLeft, fontSize = 14, padding = new RectOffset(10, 8, 4, 4) };
                title = new GUIStyle(GUI.skin.label) { fontSize = 15, fontStyle = FontStyle.Bold, normal = { textColor = Color.white } };
            }
            List<IGameMap> maps = AllMaps();
            float w = 260f, rowH = 28f, h = Mathf.Min(Screen.height - 40f, 44f + maps.Count * (rowH + 2f));
            Rect box = new Rect(12f, 20f, w, h);
            GUI.Box(box, GUIContent.none);
            GUI.Box(box, GUIContent.none); // twice: a darker panel
            GUI.Label(new Rect(box.x + 10f, box.y + 6f, w - 20f, 24f), "TEST: dá»‹ch chuyá»ƒn map (" + maps.Count + ")", title);
            Rect view = new Rect(box.x + 6f, box.y + 34f, w - 12f, h - 40f);
            Rect content = new Rect(0f, 0f, view.width - 18f, maps.Count * (rowH + 2f));
            scroll = GUI.BeginScrollView(view, scroll, content);
            string current = MapRegistry.Current != null ? MapRegistry.Current.Id : "";
            for (int i = 0; i < maps.Count; i++)
            {
                IGameMap m = maps[i];
                string label = (m.Id == current ? "> " : "") + (IsLegacy(m) ? "[cÅ©] " : "") + m.Name + "  (" + m.Id + ")";
                if (GUI.Button(new Rect(0f, i * (rowH + 2f), content.width, rowH), label, button)) Go(m.Id);
            }
            GUI.EndScrollView();
        }

        /// <summary>Live maps, then the legacy (pre-Taurus) ones, no duplicates.</summary>
        static List<IGameMap> AllMaps()
        {
            var list = new List<IGameMap>();
            var seen = new HashSet<string>();
            foreach (IGameMap m in MapRegistry.Live) if (seen.Add(m.Id)) list.Add(m);
            foreach (IGameMap m in MapRegistry.Legacy) if (seen.Add(m.Id)) list.Add(m); // pre-Taurus maps (Rootburrow, Frost Hollow ...) always listed
            return list;
        }

        static bool IsLegacy(IGameMap m) { foreach (IGameMap l in MapRegistry.Legacy) if (l == m) return true; return false; }

        static void Go(string mapId)
        {
            // a legacy map is only found by MapRegistry.Get with the legacy flag on (`--legacy-maps`): switch it on for this test session
            foreach (IGameMap l in MapRegistry.Legacy) if (l.Id == mapId) ZenoniaProto.Rpg.WorldFlags.LegacyEnabled = true;
            WorldMapWindow.Close();
            MapTransfer.Instant(mapId);
            HeroController h = GameSession.Hero;
            if (h != null && MapRegistry.Current != null) h.Teleport(MapRegistry.Current.PlayerStart, 0);
            MapTransfer.SnapCamera();
            Debug.Log("[ZenoniaProto] test teleport -> " + mapId);
        }
    }
}
