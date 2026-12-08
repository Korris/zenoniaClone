namespace ZenoniaProto
{
    public abstract partial class TileMapBase
    {
        // Half tiles (07/12/2026, user: "nếu có đường chéo đi qua ô thì tui muốn hero chỉ đi được trong đường chéo đó"): a hand edit (CollisionEdits.HalfSW .. HalfSE) makes one
        // right triangle of a tile solid, cut along the tile diagonal (HalfSW = the west + south edges, the diagonal from the NW to the SE corner). The tile itself stays OPEN
        // terrain (solid[] false), so:
        // - navigation (IsSolidTile: TileNav, click-to-move, monster paths, flood fills) treats it as walkable: the tile centre lies on the diagonal, so a corridor of half tiles
        //   would otherwise be unreachable; the move itself keeps the box out of the triangle and slides it along the diagonal;
        // - movement (TerrainContact): a box touching the triangle from the open side of the diagonal is a SOFT contact with the diagonal's outward normal (SlideStep slides
        //   along it like a rounded corner, no stair-step snag); touching it through one of its two straight edges (from the west / south of a HalfSW) is HARD, like a wall;
        // - rounded corners: a half tile never gets corner cuts (it is not solid) and counts as solid for its neighbours' corner test, so no gap opens next to it.

        byte[] halves; // per tile (row-major, top-down rows): 0 = none, else the CollisionEdits.Half* state; null = the map has no half tiles

        /// <summary>Half-tile state of a tile (CollisionEdits.HalfSW .. HalfSE), 0 for none / outside the map.</summary>
        public int HalfTileAt(int tx, int ty)
        {
            if (tx < 0 || ty < 0 || tx >= w || ty >= h) return 0;
            EnsureCollisionEdits();
            return halves == null ? 0 : halves[ty * w + tx];
        }

        /// <summary>Tile-local point (u right, v up, 0..1) inside the solid triangle of `state`.</summary>
        public static bool InHalf(int state, float u, float v)
        {
            switch (state)
            {
                case CollisionEdits.HalfSW: return u + v < 1f;
                case CollisionEdits.HalfNE: return u + v > 1f;
                case CollisionEdits.HalfNW: return v > u;
                case CollisionEdits.HalfSE: return u > v;
                default: return false;
            }
        }

        /// <summary>
        /// Rect (y up, bottom-left x, y) against the half tile (tx, tyUp counted from the bottom). True on overlap (touching does not count). hard = it enters through a straight
        /// edge (the box centre is on the solid side of the diagonal line); otherwise (nx, ny) is the diagonal's unit outward normal.
        /// </summary>
        static bool HalfContact(int state, int tx, int tyUp, float x, float y, float rw, float rh, out bool hard, out float nx, out float ny)
        {
            hard = false; nx = ny = 0f;
            const float Eps = 1e-4f, R = 0.70710678f;
            float x0 = tx * Tile, y0 = tyUp * Tile;
            float ua = System.Math.Max(0f, (x - x0) / Tile), ub = System.Math.Min(1f, (x + rw - x0) / Tile);
            float va = System.Math.Max(0f, (y - y0) / Tile), vb = System.Math.Min(1f, (y + rh - y0) / Tile);
            if (ub <= ua || vb <= va) return false;
            float cu = (x + rw * 0.5f - x0) / Tile, cv = (y + rh * 0.5f - y0) / Tile; // box centre, tile-local
            switch (state)
            {
                case CollisionEdits.HalfSW: if (ua + va >= 1f - Eps) return false; hard = cu + cv < 1f; nx = R; ny = R; break;
                case CollisionEdits.HalfNE: if (ub + vb <= 1f + Eps) return false; hard = cu + cv > 1f; nx = -R; ny = -R; break;
                case CollisionEdits.HalfNW: if (vb - ua <= Eps) return false; hard = cv > cu; nx = R; ny = -R; break;
                case CollisionEdits.HalfSE: if (ub - va <= Eps) return false; hard = cu > cv; nx = -R; ny = R; break;
                default: return false;
            }
            return true;
        }

        /// <summary>A tile that rounds no neighbour corner toward it: solid terrain or a half tile.</summary>
        bool CornerBlocker(int tx, int ty) { return IsTerrainSolid(tx, ty) || HalfTileAt(tx, ty) != 0; }
    }
}
