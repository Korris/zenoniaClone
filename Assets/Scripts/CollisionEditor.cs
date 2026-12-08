using System.Collections.Generic;
using UnityEngine;

namespace ZenoniaProto
{
    /// <summary>
    /// In-game collision editor (07/12/2026, user: "tui F9 lên thấy các vùng khoanh đỏ xong tui tự tô/xóa collision cho đúng"). Test builds and the Editor, offline only.
    /// Ctrl+F9 toggles EDIT MODE (turns the F9 tint on): LMB drag = terrain solid, RMB drag = walkable, [ / ] brush 1x1 / 3x3 / 5x5, Tab = diagonal half-tile brush, Ctrl+Z undo one stroke,
    /// Ctrl+S save (CollisionEditor.Save.cs), Esc / Ctrl+F9 leave. Edits go into CollisionEdits (a diff applied after the map's own post-processing) and the map
    /// re-applies them at once, so walking / click-to-move / monsters respect them and the tint redraws. While editing, the mouse never reaches click-to-move or
    /// the camera drag, and only the move keys reach the hero (InputAdapter.Gated). Mouse -> tile: the camera ray on the ground plane z = 0 (ClickMove's rule).
    /// </summary>
    public sealed partial class CollisionEditor : MonoBehaviour
    {
        struct Change { public string Map; public int Tx, Ty, Before; } // Before = CollisionEdits state, None = no edit

        public static bool Active { get; private set; }
        static CollisionEditor instance;
        static readonly int[] Brushes = { 1, 3, 5 };
        static int brushIndex;
        static bool diagonal; // Tab: half-tile brush (CollisionEditor.Paint.cs)
        static readonly List<List<Change>> undo = new List<List<Change>>();
        List<Change> stroke;
        int strokeButton = -1;
        bool overlayDirty;
        float lastOverlay;
        int hoverTx = -1, hoverTy = -1, lastTx = -1, lastTy = -1; // last painted tile of the stroke: a fast drag fills the tiles in between
        SpriteRenderer cursor; // the brush square under the mouse, on the ground plane
        static string toast;
        static float toastUntil;

        /// <summary>Test builds and the Editor (never a release build), offline only: online the zone server owns collision.</summary>
        public static bool Allowed { get { return !ReleaseBuild.IsRelease && NetMode.IsOffline; } }

        /// <summary>Ctrl+F9 (GameSession): enter / leave edit mode; entering shows the collision tint.</summary>
        public static void Toggle()
        {
            if (!Allowed) return;
            if (instance == null) { var go = new GameObject("CollisionEditor"); DontDestroyOnLoad(go); instance = go.AddComponent<CollisionEditor>(); }
            Active = !Active;
            instance.EndStroke();
            if (Active && !WorldBuilder.SolidOverlayOn) WorldBuilder.ToggleSolidOverlay();
            if (Active) Toast("Collision edit ON (" + MapRegistry.Current.Id + ")");
        }

        /// <summary>F9 hid the tint: editing blind makes no sense, leave edit mode.</summary>
        public static void OverlayHidden() { if (Active) Toggle(); }

        static bool Ctrl { get { return Input.GetKey(KeyCode.LeftControl) || Input.GetKey(KeyCode.RightControl); } }

        /// <summary>While editing, only the move keys (and F9) reach the game; with Ctrl held nothing does (Ctrl+S / Ctrl+Z are not S / Z).</summary>
        public static bool BlocksKey(GameKey k)
        {
            if (!Active) return false;
            if (Ctrl) return true;
            return !(k >= GameKey.Up && k <= GameKey.Right) && k != GameKey.SolidDebug;
        }

        static void Toast(string text) { toast = text; toastUntil = Time.unscaledTime + 5f; Debug.Log("[ZenoniaProto] collision editor: " + text); }

        void Update()
        {
            if (!Active && (cursor == null || !cursor.enabled)) return;
            var map = MapRegistry.Current as TileMapBase;
            if (map == null || GameSession.Hero == null || !NetMode.IsOffline) { Active = false; EndStroke(); }
            if (!Active) { if (cursor != null) cursor.enabled = false; return; }
            if (Input.GetKeyDown(KeyCode.Escape)) { Toggle(); return; }
            if (Input.GetKeyDown(KeyCode.LeftBracket)) brushIndex = Mathf.Max(0, brushIndex - 1);
            if (Input.GetKeyDown(KeyCode.RightBracket)) brushIndex = Mathf.Min(Brushes.Length - 1, brushIndex + 1);
            if (Input.GetKeyDown(KeyCode.Tab)) { EndStroke(); diagonal = !diagonal; Toast(diagonal ? "diagonal brush ON: LMB click cycles the half tile, drag copies it along the line" : "diagonal brush OFF"); }
            if (Ctrl && Input.GetKeyDown(KeyCode.Z)) { EndStroke(); Undo(); }
            if (Ctrl && Input.GetKeyDown(KeyCode.S)) { EndStroke(); Save(map); }
            ReadMouse(map);
            DrawCursor(map);
            if (overlayDirty && (strokeButton < 0 || Time.unscaledTime - lastOverlay > 0.12f)) { WorldBuilder.RefreshSolidOverlay(); overlayDirty = false; lastOverlay = Time.unscaledTime; }
        }

        void ReadMouse(TileMapBase map)
        {
            hoverTx = hoverTy = -1;
            Camera cam = Camera.main;
            Vector2 p;
            bool onWorld = cam != null && !CameraWheelZoom.WindowOwnsPointer() && Ground(cam, Input.mousePosition, out p) && SetHover(map, p);
            if (strokeButton >= 0 && !Input.GetMouseButton(strokeButton)) EndStroke();
            if (strokeButton < 0 && onWorld)
            {
                if (Input.GetMouseButtonDown(0)) BeginStroke(map, 0);
                else if (Input.GetMouseButtonDown(1)) BeginStroke(map, 1);
            }
            if (strokeButton >= 0 && onWorld) PaintLine(map, hoverTx, hoverTy);
        }

        void DrawCursor(TileMapBase map)
        {
            if (cursor == null)
            {
                cursor = ProceduralSprites.Child(transform, "BrushCursor", ProceduralSprites.White(false));
                cursor.color = new Color(1f, 0.9f, 0.2f, 0.35f);
                cursor.sortingOrder = FeelConfig.FxOrder - 99; // just over the F9 tint
            }
            cursor.enabled = hoverTx >= 0;
            if (!cursor.enabled) return;
            float size = BrushSize * TileMapBase.Tile;
            cursor.color = diagonal ? new Color(0.3f, 0.9f, 1f, 0.4f) : new Color(1f, 0.9f, 0.2f, 0.35f);
            cursor.transform.position = new Vector3((hoverTx + 0.5f) * TileMapBase.Tile, (map.Height - 1 - hoverTy + 0.5f) * TileMapBase.Tile, 0f);
            cursor.transform.localScale = new Vector3(size, size, 1f);
        }

        bool SetHover(TileMapBase map, Vector2 p)
        {
            int tx = Mathf.FloorToInt(p.x / TileMapBase.Tile), ty = map.Height - 1 - Mathf.FloorToInt(p.y / TileMapBase.Tile);
            if (tx < 0 || ty < 0 || tx >= map.Width || ty >= map.Height) return false;
            hoverTx = tx; hoverTy = ty;
            return true;
        }

        /// <summary>Where the camera ray through `screen` meets the walking plane z = 0 (ClickMove.GroundAt / GroundAimInput.ScreenToGround).</summary>
        static bool Ground(Camera cam, Vector2 screen, out Vector2 p)
        {
            p = Vector2.zero;
            Ray r = cam.ScreenPointToRay(new Vector3(screen.x, screen.y, 0f));
            if (Mathf.Abs(r.direction.z) < 1e-5f) return false;
            float t = -r.origin.z / r.direction.z;
            if (t < 0f) return false;
            Vector3 hit = r.origin + r.direction * t;
            p = new Vector2(hit.x, hit.y);
            return true;
        }
    }
}
