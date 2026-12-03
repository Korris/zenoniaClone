using System;
using System.Collections.Generic;

namespace ZenoniaProto
{
    /// <summary>One prop collision shape in world units (y up): an ellipse (radii Rx, Ry) or an axis-aligned box (half sizes Rx, Ry) centred on (Cx, Cy).</summary>
    public struct MapShape
    {
        public bool IsEllipse;
        public float Cx, Cy, Rx, Ry;
        public string Type; // prop type, for the debug overlay / logs
    }

    /// <summary>
    /// The sub-tile prop collision of one map (shared by the client, its prediction and the zone server: same code, same data, so online movement agrees):
    /// shapes in a spatial hash of map tiles, rect-vs-shape overlap and the surface normal used by TileMapBase.Move to slide round them.
    /// Pure System.Math so the dotnet tests compile it without Unity.
    /// </summary>
    public sealed class MapCollisionShapes
    {
        readonly List<MapShape> shapes = new List<MapShape>();
        readonly int w, h;
        readonly float tile;
        int[] cellStart, cellItems; // CSR spatial hash: shapes overlapping tile (tx, ty-from-bottom) are cellItems[cellStart[i] .. cellStart[i+1])

        public MapCollisionShapes(int widthTiles, int heightTiles, float tileUnits) { w = widthTiles; h = heightTiles; tile = tileUnits; }

        public int Count { get { return shapes.Count; } }
        public MapShape this[int i] { get { return shapes[i]; } }

        public void Add(MapShape s) { shapes.Add(s); cellStart = null; }

        void Build()
        {
            int n = w * h;
            var counts = new int[n + 1];
            ForEachCell((i, c) => counts[c + 1]++);
            for (int c = 0; c < n; c++) counts[c + 1] += counts[c];
            cellStart = counts;
            cellItems = new int[counts[n]];
            var fill = new int[n];
            ForEachCell((i, c) => cellItems[cellStart[c] + fill[c]++] = i);
        }

        void ForEachCell(Action<int, int> f)
        {
            for (int i = 0; i < shapes.Count; i++)
            {
                MapShape s = shapes[i];
                int x0 = Clamp((int)Math.Floor((s.Cx - s.Rx) / tile), 0, w - 1), x1 = Clamp((int)Math.Floor((s.Cx + s.Rx) / tile), 0, w - 1);
                int y0 = Clamp((int)Math.Floor((s.Cy - s.Ry) / tile), 0, h - 1), y1 = Clamp((int)Math.Floor((s.Cy + s.Ry) / tile), 0, h - 1);
                for (int y = y0; y <= y1; y++)
                    for (int x = x0; x <= x1; x++) f(i, y * w + x);
            }
        }

        static int Clamp(int v, int lo, int hi) { return v < lo ? lo : v > hi ? hi : v; }
        static float Clampf(float v, float lo, float hi) { return v < lo ? lo : v > hi ? hi : v; }

        /// <summary>True when the y-up rect (bottom-left x, y; size rw, rh) overlaps a shape (touching edges do not count).</summary>
        public bool RectHits(float x, float y, float rw, float rh)
        {
            if (shapes.Count == 0) return false;
            if (cellStart == null) Build();
            int tx0 = Clamp((int)Math.Floor(x / tile), 0, w - 1), tx1 = Clamp((int)Math.Floor((x + rw) / tile), 0, w - 1);
            int ty0 = Clamp((int)Math.Floor(y / tile), 0, h - 1), ty1 = Clamp((int)Math.Floor((y + rh) / tile), 0, h - 1);
            for (int ty = ty0; ty <= ty1; ty++)
                for (int tx = tx0; tx <= tx1; tx++)
                {
                    int c = ty * w + tx;
                    for (int k = cellStart[c]; k < cellStart[c + 1]; k++)
                        if (Overlaps(shapes[cellItems[k]], x, y, rw, rh)) return true;
                }
            return false;
        }

        /// <summary>
        /// Sum of the outward surface normals (unit) of the shapes the rect overlaps (a shape spanning two tiles counts twice: only the direction matters): the direction that pushes the rect off them. Zero when the rect is clear.
        /// </summary>
        public void PushNormal(float x, float y, float rw, float rh, out float nx, out float ny)
        {
            nx = ny = 0f;
            if (shapes.Count == 0) return;
            if (cellStart == null) Build();
            int tx0 = Clamp((int)Math.Floor(x / tile), 0, w - 1), tx1 = Clamp((int)Math.Floor((x + rw) / tile), 0, w - 1);
            int ty0 = Clamp((int)Math.Floor(y / tile), 0, h - 1), ty1 = Clamp((int)Math.Floor((y + rh) / tile), 0, h - 1);
            for (int ty = ty0; ty <= ty1; ty++)
                for (int tx = tx0; tx <= tx1; tx++)
                {
                    int c = ty * w + tx;
                    for (int k = cellStart[c]; k < cellStart[c + 1]; k++)
                    {
                        int i = cellItems[k];
                        if (!Overlaps(shapes[i], x, y, rw, rh)) continue;
                        float ax, ay;
                        Normal(shapes[i], x, y, rw, rh, out ax, out ay);
                        nx += ax; ny += ay;
                    }
                }
        }

        public static bool Overlaps(MapShape s, float x, float y, float rw, float rh)
        {
            if (!s.IsEllipse) return x < s.Cx + s.Rx && x + rw > s.Cx - s.Rx && y < s.Cy + s.Ry && y + rh > s.Cy - s.Ry;
            // ellipse: squash y by rx / ry so it becomes a circle of radius rx; the rect stays an axis-aligned rect
            float k = s.Rx / s.Ry;
            float qx = Clampf(s.Cx, x, x + rw) - s.Cx;
            float qy = (Clampf(s.Cy, y, y + rh) - s.Cy) * k;
            return qx * qx + qy * qy < s.Rx * s.Rx;
        }

        /// <summary>Unit outward normal of the shape where the rect touches it (rect centre fallback when the rect swallows the shape centre).</summary>
        public static void Normal(MapShape s, float x, float y, float rw, float rh, out float nx, out float ny)
        {
            float rcx = x + rw * 0.5f, rcy = y + rh * 0.5f;
            if (s.IsEllipse)
            {
                // from the ellipse centre toward the rect CENTRE (in the ellipse's own metric), not the closest point: the flat side of the feet box against a
                // round prop would always give a level normal (head-on) while the prop's centre is within the box height, and the hero would stick on every
                // trunk instead of sliding round it (seen in game 30/11). Treating the box as round for the slide direction only keeps the overlap test exact.
                nx = (rcx - s.Cx) / (s.Rx * s.Rx); ny = (rcy - s.Cy) / (s.Ry * s.Ry);
            }
            else
            {
                float px = Clampf(rcx, s.Cx - s.Rx, s.Cx + s.Rx), py = Clampf(rcy, s.Cy - s.Ry, s.Cy + s.Ry);
                nx = rcx - px; ny = rcy - py;
                if (nx == 0f && ny == 0f)
                {
                    // rect centre inside the box: push out along the axis of least overlap
                    float ox = s.Rx + rw * 0.5f - Math.Abs(rcx - s.Cx), oy = s.Ry + rh * 0.5f - Math.Abs(rcy - s.Cy);
                    if (ox < oy) nx = rcx >= s.Cx ? 1f : -1f; else ny = rcy >= s.Cy ? 1f : -1f;
                }
            }
            float len = (float)Math.Sqrt(nx * nx + ny * ny);
            if (len > 1e-6f) { nx /= len; ny /= len; } else { nx = 0f; ny = 0f; }
        }
    }
}
