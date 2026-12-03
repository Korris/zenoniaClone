using System.Collections.Generic;

namespace ZenoniaProto
{
    public abstract partial class TileMapBase
    {
        /// <summary>
        /// Painted maps (villages drawn in one picture, no MapProps: lamp posts, trees, planters are blocked by small islands of solid row tiles):
        /// every island of solid tiles (all of them `chars`, e.g. "T") no bigger than maxW x maxH with open ground all round becomes an ellipse on its BASE row (what stands on the ground),
        /// and its tiles turn walkable, so the hero walks up to a lamp post and behind its head instead of around a whole-tile block. Call it in the map's
        /// constructor after the rows (before villagers). Same rows, same result on client and zone server.
        /// Base ellipse: 1-wide islands (posts) 0.3 x 0.22 tiles; wider ones 0.42 x width by up to 0.4 tiles deep, centred on the solid tiles of the base row.
        /// Override the result for one island with a hand shape via AddTileShape.
        /// </summary>
        protected void RoundIsolatedSolids(string chars, int maxW, int maxH)
        {
            var seen = new bool[w * h];
            var stack = new Stack<int>();
            var island = new List<int>();
            for (int i = 0; i < w * h; i++)
            {
                if (!solid[i] || seen[i]) continue;
                island.Clear();
                stack.Push(i); seen[i] = true;
                int x0 = w, x1 = -1, y0 = h, y1 = -1;
                bool edge = false;
                while (stack.Count > 0)
                {
                    int c = stack.Pop(), cx = c % w, cy = c / w;
                    island.Add(c);
                    if (cx < x0) x0 = cx; if (cx > x1) x1 = cx; if (cy < y0) y0 = cy; if (cy > y1) y1 = cy;
                    if (cx == 0 || cy == 0 || cx == w - 1 || cy == h - 1) edge = true;
                    Visit(cx + 1, cy, seen, stack); Visit(cx - 1, cy, seen, stack); Visit(cx, cy + 1, seen, stack); Visit(cx, cy - 1, seen, stack);
                }
                if (edge || x1 - x0 + 1 > maxW || y1 - y0 + 1 > maxH) continue;
                bool ok = true;
                foreach (int c in island) if (chars.IndexOf(rows[c / w][c % w]) < 0) { ok = false; break; } // only painted objects ('T'), never a pool of water
                if (!ok) continue;
                // base row: the solid tiles of the island's lowest row (row y1, top-down)
                int b0 = w, b1 = -1;
                foreach (int c in island) if (c / w == y1) { int cx = c % w; if (cx < b0) b0 = cx; if (cx > b1) b1 = cx; }
                foreach (int c in island) solid[c] = false;
                int bw = b1 - b0 + 1;
                float rx = bw == 1 ? 0.3f : 0.42f * bw, ry = bw == 1 ? 0.22f : System.Math.Min(0.4f, 0.21f * bw);
                AddTileShape(true, b0 + bw * 0.5f, 0.15f + ry, rx, ry, y1, "painted");
            }
            nav = null; cornerCuts = null;
        }

        void Visit(int x, int y, bool[] seen, Stack<int> stack)
        {
            if (x < 0 || y < 0 || x >= w || y >= h) return;
            int i = y * w + x;
            if (!solid[i] || seen[i]) return;
            seen[i] = true; stack.Push(i);
        }

        /// <summary>A collision shape in tile units: centre x in tiles from the west edge, centre y in tiles up from the bottom of row `row` (top-down), radii / half sizes in tiles.</summary>
        protected void AddTileShape(bool ellipse, float cxTiles, float cyAboveRowBottom, float rx, float ry, int row, string tag)
        {
            shapes.Add(new MapShape { IsEllipse = ellipse, Cx = cxTiles * Tile, Cy = (h - 1 - row + cyAboveRowBottom) * Tile, Rx = rx * Tile, Ry = ry * Tile, Type = tag });
            nav = null;
        }
    }
}
