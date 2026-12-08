using System;
using System.IO;
using UnityEngine;

namespace ZenoniaProto
{
    /// <summary>
    /// CollisionEditor save / load and its on-screen help. Ctrl+S: in the Unity Editor writes Assets/Scripts/Maps/CollisionEditsBaked.cs (every map's edits, committed C#, so the
    /// dotnet tests and the zone server collide the same) plus a JSON copy in Tools/collision-edits/; in a built exe writes &lt;exe folder&gt;/collision-edits/&lt;mapId&gt;.json,
    /// which the exe loads again on its next start and Tools/apply-collision-edits.py merges into CollisionEditsBaked.cs.
    /// </summary>
    public sealed partial class CollisionEditor
    {
        [Serializable]
        class EditFile { public string map; public int width, height; public string[] lines; }

        /// <summary>Folder of the exe's own edits: next to Zenonia.exe (Application.dataPath is Zenonia_Data).</summary>
        static string ExeEditDir { get { return Path.Combine(Path.GetDirectoryName(Application.dataPath), "collision-edits"); } }

        /// <summary>Exe start-up: merge &lt;exe folder&gt;/collision-edits/*.json (saved by an earlier run, not baked yet) before any map is queried.</summary>
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void LoadExeEdits()
        {
            if (Application.isEditor || ReleaseBuild.IsRelease) return; // the Editor reads the baked C# only
            try
            {
                if (!Directory.Exists(ExeEditDir)) return;
                foreach (string f in Directory.GetFiles(ExeEditDir, "*.json"))
                {
                    EditFile e = JsonUtility.FromJson<EditFile>(File.ReadAllText(f));
                    if (e == null || e.lines == null) continue;
                    foreach (string line in e.lines) CollisionEdits.ParseLine(line);
                    var map = MapRegistry.Get(e.map) as TileMapBase;
                    if (map != null) map.ReapplyCollisionEdits();
                    Debug.Log("[ZenoniaProto] collision edits loaded: " + f + " (" + e.lines.Length + " rows)");
                }
            }
            catch (Exception ex) { Debug.LogWarning("[ZenoniaProto] collision edits not loaded: " + ex.Message); }
        }

        static void Save(TileMapBase map)
        {
            try
            {
                var file = new EditFile { map = map.Id, width = map.Width, height = map.Height, lines = CollisionEdits.Lines(map.Id).ToArray() };
                string json = JsonUtility.ToJson(file, true);
                if (Application.isEditor)
                {
                    string project = Path.GetDirectoryName(Application.dataPath);
                    string cs = Path.Combine(Application.dataPath, "Scripts/Maps/CollisionEditsBaked.cs");
                    File.WriteAllText(cs, CollisionEdits.GenerateBakedSource());
                    string dir = Path.Combine(project, "Tools/collision-edits");
                    Directory.CreateDirectory(dir);
                    File.WriteAllText(Path.Combine(dir, map.Id + ".json"), json);
                    Toast("saved " + file.lines.Length + " rows -> " + cs + " (Unity recompiles after Play)");
                }
                else
                {
                    Directory.CreateDirectory(ExeEditDir);
                    string path = Path.Combine(ExeEditDir, map.Id + ".json");
                    File.WriteAllText(path, json);
                    Toast("saved -> " + path + "  (merge: python Tools/apply-collision-edits.py <json>)");
                }
            }
            catch (Exception ex) { Toast("SAVE FAILED: " + ex.Message); }
        }

        void OnGUI()
        {
            bool showToast = toast != null && Time.unscaledTime < toastUntil;
            if (!Active && !showToast) return;
            float s = Mathf.Max(1f, Screen.height / 720f);
            var style = new GUIStyle(GUI.skin.label) { fontSize = Mathf.RoundToInt(13 * s), richText = true };
            var box = new Rect(10f * s, Screen.height * 0.5f - 60f * s, 720f * s, 64f * s);
            if (Active)
            {
                GUI.color = new Color(0f, 0f, 0f, 0.7f);
                GUI.DrawTexture(box, Texture2D.whiteTexture);
                GUI.color = Color.white;
                var map = MapRegistry.Current as TileMapBase;
                int b = BrushSize, half = map != null && hoverTx >= 0 ? map.HalfTileAt(hoverTx, hoverTy) : 0;
                string hover = hoverTx >= 0 ? "tile " + hoverTx + "," + hoverTy + (half != 0 ? " <color=#FFD040>" + StateName(half) + "</color>"
                    : map != null && map.IsTerrainSolid(hoverTx, hoverTy) ? " <color=#FF6060>solid</color>" : " open") : "tile -";
                string keys = diagonal ? "<b>COLLISION EDIT</b> – <color=#60E0FF>DIAGONAL</color> LMB cycle SW/NW/NE/SE/open, drag = copy along line / RMB clear / Tab normal brush"
                    : "<b>COLLISION EDIT</b> – LMB block / RMB clear / [ ] brush " + b + "x" + b + " / Tab diagonal";
                GUI.Label(new Rect(box.x + 8f * s, box.y + 4f * s, box.width, 20f * s), keys + " / Ctrl+Z undo / Ctrl+S save / Esc exit", style);
                GUI.Label(new Rect(box.x + 8f * s, box.y + 24f * s, box.width, 20f * s), (map != null ? map.Id : "?") + "   " + hover + "   edits " + (map != null ? CollisionEdits.Count(map.Id) : 0) + "   undo " + undo.Count, style);
                if (showToast) GUI.Label(new Rect(box.x + 8f * s, box.y + 44f * s, Screen.width - box.x - 16f * s, 20f * s), "<color=#FFE070>" + toast + "</color>", style);
            }
            else GUI.Label(new Rect(box.x, box.y + 44f * s, Screen.width - box.x - 16f * s, 20f * s), "<color=#FFE070>" + toast + "</color>", style);
        }
    }
}
