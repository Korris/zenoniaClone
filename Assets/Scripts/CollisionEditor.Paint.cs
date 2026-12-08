using System.Collections.Generic;
using UnityEngine;

namespace ZenoniaProto
{
    /// <summary>
    /// CollisionEditor strokes and undo. Normal brush: LMB = solid, RMB = walkable over the brush square. Diagonal brush (Tab, half tiles, TileMapBase.HalfTiles.cs; always 1x1):
    /// an LMB press cycles the pressed tile open -> SW -> NW -> NE -> SE -> open, and dragging on copies that state to every tile the drag passes, so a drag along a diagonal
    /// line lays a run of matching triangles; RMB = walkable. One stroke = one undo step.
    /// </summary>
    public sealed partial class CollisionEditor
    {
        int strokeState; // the state this stroke paints (CollisionEdits.Open .. HalfSE)

        int BrushSize { get { return diagonal ? 1 : Brushes[brushIndex]; } }

        /// <summary>Next state of the diagonal cycle: anything not a half tile -> SW -> NW -> NE -> SE -> open.</summary>
        public static int NextHalf(int state)
        {
            switch (state)
            {
                case CollisionEdits.HalfSW: return CollisionEdits.HalfNW;
                case CollisionEdits.HalfNW: return CollisionEdits.HalfNE;
                case CollisionEdits.HalfNE: return CollisionEdits.HalfSE;
                case CollisionEdits.HalfSE: return CollisionEdits.Open;
                default: return CollisionEdits.HalfSW;
            }
        }

        static string StateName(int s)
        {
            switch (s)
            {
                case CollisionEdits.HalfSW: return "half SW";
                case CollisionEdits.HalfNW: return "half NW";
                case CollisionEdits.HalfNE: return "half NE";
                case CollisionEdits.HalfSE: return "half SE";
                case CollisionEdits.Solid: return "solid";
                default: return "open";
            }
        }

        void BeginStroke(TileMapBase map, int button)
        {
            strokeButton = button;
            stroke = new List<Change>();
            if (button == 1) strokeState = CollisionEdits.Open;
            else if (!diagonal) strokeState = CollisionEdits.Solid;
            else
            {
                int cur = CollisionEdits.GetState(map.Id, hoverTx, hoverTy);
                if (cur == CollisionEdits.None) cur = map.HalfTileAt(hoverTx, hoverTy); // 0 (= Open) when the tile has no half
                strokeState = NextHalf(cur);
                Toast(hoverTx + "," + hoverTy + " -> " + StateName(strokeState));
            }
        }

        void PaintLine(TileMapBase map, int tx, int ty)
        {
            if (lastTx < 0) { lastTx = tx; lastTy = ty; }
            int steps = Mathf.Max(Mathf.Abs(tx - lastTx), Mathf.Abs(ty - lastTy));
            for (int i = 1; i <= steps; i++) Paint(map, lastTx + Mathf.RoundToInt((tx - lastTx) * i / (float)steps), lastTy + Mathf.RoundToInt((ty - lastTy) * i / (float)steps));
            if (steps == 0) Paint(map, tx, ty);
            lastTx = tx; lastTy = ty;
        }

        /// <summary>Sets the brush square around (cx, cy) to the stroke's state; each tile's previous edit goes into the stroke once (undo).</summary>
        void Paint(TileMapBase map, int cx, int cy)
        {
            int r = BrushSize / 2;
            bool changed = false;
            for (int ty = cy - r; ty <= cy + r; ty++)
                for (int tx = cx - r; tx <= cx + r; tx++)
                {
                    if (tx < 0 || ty < 0 || tx >= map.Width || ty >= map.Height) continue;
                    int before = CollisionEdits.GetState(map.Id, tx, ty);
                    if (before == strokeState) continue;
                    if (!stroke.Exists(c => c.Tx == tx && c.Ty == ty)) stroke.Add(new Change { Map = map.Id, Tx = tx, Ty = ty, Before = before });
                    CollisionEdits.SetState(map.Id, tx, ty, strokeState);
                    changed = true;
                }
            if (!changed) return;
            map.ReapplyCollisionEdits();
            overlayDirty = true;
        }

        void EndStroke()
        {
            if (stroke != null && stroke.Count > 0) { undo.Add(stroke); if (undo.Count > 200) undo.RemoveAt(0); }
            stroke = null; strokeButton = -1; lastTx = lastTy = -1;
        }

        void Undo()
        {
            if (undo.Count == 0) { Toast("nothing to undo"); return; }
            List<Change> last = undo[undo.Count - 1];
            undo.RemoveAt(undo.Count - 1);
            for (int i = last.Count - 1; i >= 0; i--) CollisionEdits.SetState(last[i].Map, last[i].Tx, last[i].Ty, last[i].Before);
            var map = MapRegistry.Get(last[0].Map) as TileMapBase;
            if (map != null) map.ReapplyCollisionEdits();
            overlayDirty = true;
            Toast("undo: " + last.Count + " tiles");
        }
    }
}
