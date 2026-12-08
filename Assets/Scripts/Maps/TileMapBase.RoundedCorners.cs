using System;

namespace ZenoniaProto
{
    public abstract partial class TileMapBase
    {
        // Rounded terrain corners (01/12/2026, user: "cac goc tuong cung nen fix vay chu"): every CONVEX outer corner of the solid terrain grid (cliff, water,
        // wall, villager tiles) is cut to a quarter circle of radius half a tile, centred on the tile centre. A corner is convex when its two edge neighbours and
        // its diagonal neighbour are all open, so a wall line, the shared edge of two solid tiles and the point where two solid tiles touch diagonally stay
        // exactly as solid as before (no new gap anywhere), and a lone tile becomes a disc, a wall end a round cap. Only area is removed, never added: the
        // navigation grid (IsSolidTile) does not change, roads / stairs / bridges stay free. Derived from solid[] on first use, so the zone server and the client
        // build the same shapes from the same rows.

        const float CornerR = Tile * 0.5f;
        byte[] cornerCuts; // per tile (row-major, top-down rows): bit (dy * 2 + dx) set = the corner at (dx, dy) of the tile (y up: dy 1 = north) is rounded

        void BuildCornerCuts()
        {
            EnsureCollisionEdits();
            var cuts = new byte[w * h];
            for (int ty = 0; ty < h; ty++)
                for (int tx = 0; tx < w; tx++)
                {
                    if (!solid[ty * w + tx]) continue;
                    byte m = 0;
                    for (int dy = 0; dy < 2; dy++)
                        for (int dx = 0; dx < 2; dx++)
                        {
                            int sx = dx == 1 ? 1 : -1, sy = dy == 1 ? -1 : 1; // sy in top-down rows: north = row - 1
                            if (!CornerBlocker(tx + sx, ty) && !CornerBlocker(tx, ty + sy) && !CornerBlocker(tx + sx, ty + sy)) m |= (byte)(1 << (dy * 2 + dx)); // a half tile counts as solid here (TileMapBase.HalfTiles.cs)
                        }
                    cuts[ty * w + tx] = m;
                }
            cornerCuts = cuts;
        }

        /// <summary>Rounded-corner bits of a terrain tile (bit dy*2+dx, dy 1 = north, dx 1 = east); 0 for open tiles, straight corners, outside the map.</summary>
        public int CornerCuts(int tx, int ty)
        {
            if (tx < 0 || ty < 0 || tx >= w || ty >= h) return 0;
            if (cornerCuts == null) BuildCornerCuts();
            return cornerCuts[ty * w + tx];
        }

        /// <summary>True when the world point (y up) lies in solid terrain, rounded corners included (the debug overlay draws with it).</summary>
        public bool TerrainPointSolid(float x, float y)
        {
            int tx = (int)Math.Floor(x / Tile), tyUp = (int)Math.Floor(y / Tile), ty = h - 1 - tyUp;
            if (!IsTerrainSolid(tx, ty))
            {
                int half = HalfTileAt(tx, ty);
                return half != 0 && InHalf(half, x / Tile - tx, y / Tile - tyUp);
            }
            int m = CornerCuts(tx, ty);
            if (m == 0) return true;
            float cx = (tx + 0.5f) * Tile, cy = (tyUp + 0.5f) * Tile;
            int bit = (y >= cy ? 2 : 0) + (x >= cx ? 1 : 0);
            if ((m & (1 << bit)) == 0) return true;
            float ux = x - cx, uy = y - cy;
            return ux * ux + uy * uy < CornerR * CornerR;
        }

        /// <summary>The terrain half of RectBlocked: a solid tile (minus its rounded corners) under the rect, or the rect leaves the map.</summary>
        public bool TerrainBlocked(float x, float y, float rw, float rh)
        {
            bool hard; float nx, ny;
            return TerrainContact(x, y, rw, rh, false, out hard, out nx, out ny);
        }

        /// <summary>
        /// Rect (y up, bottom-left x, y) against the terrain. Returns true on any overlap. hard = some overlap is not on a rounded corner (a straight edge, a
        /// square corner, the map edge): Move then stops that axis as it always did. Otherwise only rounded corners are touched and (wantNormal) nx, ny is the sum
        /// of their unit outward normals, from each tile centre toward the rect centre, for the tangent slide in SlideStep.
        /// </summary>
        bool TerrainContact(float x, float y, float rw, float rh, bool wantNormal, out bool hard, out float nx, out float ny)
        {
            nx = ny = 0f; hard = false;
            if (x < 0f || y < 0f || x + rw > w * Tile || y + rh > h * Tile) { hard = true; return true; }
            if (cornerCuts == null) BuildCornerCuts();
            int tx0 = (int)Math.Floor(x / Tile), tx1 = (int)Math.Floor((x + rw - 0.001f) / Tile);
            int ty0 = (int)Math.Floor(y / Tile), ty1 = (int)Math.Floor((y + rh - 0.001f) / Tile);
            bool hit = false;
            for (int tyUp = ty0; tyUp <= ty1; tyUp++)
                for (int tx = tx0; tx <= tx1; tx++)
                {
                    int ty = h - 1 - tyUp;
                    if (!IsTerrainSolid(tx, ty))
                    {
                        // half tile (TileMapBase.HalfTiles.cs): its straight edges block like a wall, its diagonal slides like a rounded corner
                        int half = halves != null && tx >= 0 && ty >= 0 && tx < w && ty < h ? halves[ty * w + tx] : 0;
                        bool hh; float hx, hy;
                        if (half == 0 || !HalfContact(half, tx, tyUp, x, y, rw, rh, out hh, out hx, out hy)) continue;
                        if (hh) { hard = true; return true; }
                        hit = true;
                        if (!wantNormal) return true;
                        nx += hx; ny += hy;
                        continue;
                    }
                    int m = cornerCuts[ty * w + tx];
                    if (m == 0) { hard = true; return true; }
                    float cx = (tx + 0.5f) * Tile, cy = (tyUp + 0.5f) * Tile;
                    bool arc = false;
                    // the rect's part in each quadrant of the tile: a straight quadrant blocks it outright, a rounded one only inside the circle
                    for (int q = 0; q < 4; q++)
                    {
                        int dx = q & 1, dy = q >> 1;
                        float qx0 = dx == 1 ? cx : cx - CornerR, qy0 = dy == 1 ? cy : cy - CornerR;
                        float ax = Math.Max(x, qx0), bx = Math.Min(x + rw, qx0 + CornerR), ay = Math.Max(y, qy0), by = Math.Min(y + rh, qy0 + CornerR);
                        if (bx <= ax || by <= ay) continue; // the rect misses this quadrant
                        if ((m & (1 << q)) == 0) { hard = true; return true; }
                        float px = Clampf(cx, ax, bx) - cx, py = Clampf(cy, ay, by) - cy; // the piece's point nearest the tile centre
                        if (px * px + py * py < CornerR * CornerR) arc = true;
                    }
                    if (!arc) continue;
                    hit = true;
                    if (!wantNormal) return true;
                    float gx = x + rw * 0.5f - cx, gy = y + rh * 0.5f - cy, len = (float)Math.Sqrt(gx * gx + gy * gy);
                    if (len > 1e-6f) { nx += gx / len; ny += gy / len; }
                }
            return hit;
        }

        static float Clampf(float v, float lo, float hi) { return v < lo ? lo : v > hi ? hi : v; }
    }
}
