using System.Collections.Generic;
using UnityEngine;

namespace ZenoniaProto
{
    /// <summary>
    /// The flowing surface of the Sweet Citadel chocolate river (living world plan 2.1, P0): one mesh over every 'w' tile of the map rows, vertices on the
    /// tile corners carrying the flow direction (tangent of the river centre line, so bends flow along the banks) and the distance to the bank (fade into
    /// the painted bank, bank ripples), drawn just above the painted ground with ChocolateRiver.shader. Bridge rows have no 'w' tiles, so the surface
    /// stops at each wafer bridge. Also returns the centre line + bridge spans the floating candies follow (SweetFloatingCandies).
    /// Textures (art agent): Sprites/fx/sweet-citadel/river-flow, river-highlight, river-noise (tileable, wrap Repeat). Collision is the rows' business.
    /// </summary>
    public static class SweetChocolateRiver
    {
        /// <summary>River centre per tile row (x in tiles, NaN outside the river's rows), half width per row, the bridge row spans.</summary>
        public sealed class Lanes
        {
            public float[] Centre, Half;
            public int FirstRow, LastRow;
            public readonly List<Vector2Int> Bridges = new List<Vector2Int>();   // (first row, last row) without water between water rows
        }

        public static Lanes Build(Transform owner, TileMapBase tiles, List<Renderer> all)
        {
            if (tiles == null) return null;
            int w = tiles.Width, h = tiles.Height;
            Lanes lanes = CentreLine(tiles);
            if (lanes == null) return null;
            // distance (tiles) of every water tile to the nearest non-water tile: 1 next to the bank
            var dist = new int[w * h];
            var q = new Queue<int>();
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    bool water = tiles.CharAt(x, y) == 'w';
                    dist[y * w + x] = water ? int.MaxValue : 0;
                    if (!water) q.Enqueue(y * w + x);
                }
            while (q.Count > 0)
            {
                int i = q.Dequeue(), x = i % w, y = i / w;
                for (int k = 0; k < 4; k++)
                {
                    int nx = x + (k == 0 ? 1 : k == 1 ? -1 : 0), ny = y + (k == 2 ? 1 : k == 3 ? -1 : 0);
                    if (nx < 0 || ny < 0 || nx >= w || ny >= h) continue;
                    int j = ny * w + nx;
                    if (dist[j] > dist[i] + 1) { dist[j] = dist[i] + 1; q.Enqueue(j); }
                }
            }
            var verts = new List<Vector3>(); var flow = new List<Vector2>(); var bank = new List<Vector2>(); var tris = new List<int>();
            var index = new Dictionary<int, int>();
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    if (tiles.CharAt(x, y) != 'w') continue;
                    int a = Corner(x, y, w, h, tiles, dist, lanes, index, verts, flow, bank), b = Corner(x + 1, y, w, h, tiles, dist, lanes, index, verts, flow, bank);
                    int c = Corner(x, y + 1, w, h, tiles, dist, lanes, index, verts, flow, bank), d = Corner(x + 1, y + 1, w, h, tiles, dist, lanes, index, verts, flow, bank);
                    tris.Add(a); tris.Add(b); tris.Add(c); tris.Add(b); tris.Add(d); tris.Add(c);
                }
            Shader sh = Resources.Load<Shader>("Shaders/ChocolateRiver");
            if (sh == null || !sh.isSupported || verts.Count == 0) return lanes;
            var mesh = new Mesh { name = "SC_River", hideFlags = HideFlags.DontSave, indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 };
            mesh.SetVertices(verts); mesh.SetUVs(1, flow); mesh.SetUVs(2, bank); mesh.SetTriangles(tris, 0);
            mesh.RecalculateBounds();
            var mat = new Material(sh) { name = "SC_River", hideFlags = HideFlags.DontSave };
            if (!Repeat(mat, "_FlowTex", "river-flow")) mat.SetColor("_Tint", new Color(0x89 / 255f, 0x51 / 255f, 0x3B / 255f, 1f)); // no art: plain chocolate body
            Repeat(mat, "_HighTex", "river-highlight");
            Repeat(mat, "_NoiseTex", "river-noise");
            var go = new GameObject("SC_River");
            go.transform.SetParent(owner, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = mat;
            mr.sortingOrder = GameConfig.GroundOrder + 2;   // over the painted bed, under the candies (+3), decor (+4) and every unit
            all.Add(mr);
            return lanes;
        }

        /// <summary>A tile-corner vertex (shared): world position, flow of its row, bank distance = 0 when any of its 4 tiles is not water.</summary>
        static int Corner(int cx, int cy, int w, int h, TileMapBase tiles, int[] dist, Lanes lanes, Dictionary<int, int> index,
                          List<Vector3> verts, List<Vector2> flow, List<Vector2> bank)
        {
            int key = cy * (w + 1) + cx, at;
            if (index.TryGetValue(key, out at)) return at;
            float d = float.MaxValue;
            for (int dy = -1; dy <= 0; dy++)
                for (int dx = -1; dx <= 0; dx++)
                {
                    int x = cx + dx, y = cy + dy;
                    bool water = x >= 0 && y >= 0 && x < w && y < h && tiles.CharAt(x, y) == 'w';
                    d = Mathf.Min(d, water ? dist[y * w + x] - 0.5f : 0f);
                }
            at = verts.Count;
            index[key] = at;
            verts.Add(new Vector3(cx * SweetCitadelAmbience.T, GameConfig.MapH - cy * SweetCitadelAmbience.T, 0f));
            flow.Add(Flow(lanes, cy));
            bank.Add(new Vector2(Mathf.Max(0f, d), 0f));
            return at;
        }

        /// <summary>World flow direction at a tile row: downstream (south) along the centre line.</summary>
        public static Vector2 Flow(Lanes l, float row)
        {
            float a = CentreAt(l, row - 1f), b = CentreAt(l, row + 1f);
            Vector2 v = new Vector2(b - a, -2f);
            return v.normalized;
        }

        /// <summary>Centre x (tiles) at a fractional row, clamped to the river's rows, linear between rows.</summary>
        public static float CentreAt(Lanes l, float row)
        {
            float r = Mathf.Clamp(row, l.FirstRow, l.LastRow);
            int r0 = Mathf.FloorToInt(r), r1 = Mathf.Min(l.LastRow, r0 + 1);
            return Mathf.Lerp(l.Centre[r0], l.Centre[r1], r - r0);
        }

        /// <summary>Per row: the middle of the water run nearest the previous row's centre; rows without water (bridges) take the line between their neighbours.</summary>
        static Lanes CentreLine(TileMapBase tiles)
        {
            int w = tiles.Width, h = tiles.Height;
            var l = new Lanes { Centre = new float[h], Half = new float[h], FirstRow = -1, LastRow = -1 };
            float prev = float.NaN;
            for (int y = 0; y < h; y++)
            {
                l.Centre[y] = float.NaN;
                float best = float.NaN, bestHalf = 0f, bestD = float.MaxValue;
                for (int x = 0; x < w; x++)
                {
                    if (tiles.CharAt(x, y) != 'w') continue;
                    int x1 = x;
                    while (x1 + 1 < w && tiles.CharAt(x1 + 1, y) == 'w') x1++;
                    float c = (x + x1 + 1) * 0.5f, dd = float.IsNaN(prev) ? -(x1 - x) : Mathf.Abs(c - prev);   // first row: the widest run
                    if (dd < bestD) { bestD = dd; best = c; bestHalf = (x1 - x + 1) * 0.5f; }
                    x = x1;
                }
                if (float.IsNaN(best)) continue;
                l.Centre[y] = best; l.Half[y] = bestHalf; prev = best;
                if (l.FirstRow < 0) l.FirstRow = y;
                l.LastRow = y;
            }
            if (l.FirstRow < 0) return null;
            for (int y = l.FirstRow; y <= l.LastRow; y++)
            {
                if (!float.IsNaN(l.Centre[y])) continue;
                int y1 = y;
                while (float.IsNaN(l.Centre[y1 + 1])) y1++;
                for (int k = y; k <= y1; k++)
                {
                    float f = (k - y + 1f) / (y1 - y + 2f);
                    l.Centre[k] = Mathf.Lerp(l.Centre[y - 1], l.Centre[y1 + 1], f);
                    l.Half[k] = Mathf.Lerp(l.Half[y - 1], l.Half[y1 + 1], f);
                }
                l.Bridges.Add(new Vector2Int(y, y1));
                y = y1;
            }
            return l;
        }

        static bool Repeat(Material m, string prop, string name)
        {
            Texture2D t = Resources.Load<Texture2D>(SweetCitadelAmbience.Art + name);
            if (t == null) return false;
            t.wrapMode = TextureWrapMode.Repeat;
            m.SetTexture(prop, t);
            return true;
        }
    }
}
