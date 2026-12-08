using System.Collections.Generic;
using System.Text;

namespace ZenoniaProto
{
    /// <summary>
    /// Hand collision edits (07/12/2026, user: "tui F9 lên thấy các vùng khoanh đỏ xong tui tự tô/xóa collision"): per map id, a DIFF of terrain tiles forced solid, walkable,
    /// or HALF solid (a right triangle cut along the tile diagonal, user: "đường chéo ... chỉ đi được trong đường chéo đó"), applied by TileMapBase AFTER the map's constructor
    /// (RoundIsolatedSolids, villagers), so a hand edit is never re-rounded. The committed edits are the generated <see cref="Baked"/> lines (CollisionEditsBaked.cs, written by
    /// the in-game editor's Ctrl+S in the Unity Editor or by Tools/apply-collision-edits.py from exe JSON); the in-game CollisionEditor changes the table live.
    /// Pure C#: the dotnet tests and the zone server get the same collision.
    /// Line format (one map row per line, rows top-down like the map's row strings): "&lt;mapId&gt; &lt;row&gt; &lt;tx&gt;&lt;state&gt; ..." with state + solid, - walkable,
    /// sw / nw / ne / se = that triangle of the tile solid (sw = the west and south edges). Older readers skip the triangle tokens.
    /// </summary>
    public static partial class CollisionEdits
    {
        /// <summary>Tile states. Half* = the named corner's triangle is solid, the diagonal through the two other corners is its edge.</summary>
        public const int Open = 0, Solid = 1, HalfSW = 2, HalfNW = 3, HalfNE = 4, HalfSE = 5, None = -1;
        static readonly string[] Suffix = { "-", "+", "sw", "nw", "ne", "se" };

        static Dictionary<string, Dictionary<int, int>> table;
        static readonly object gate = new object(); // the zone server / tests query maps from several threads

        /// <summary>Tile key: row * 65536 + column (maps are far below 65536 tiles wide).</summary>
        public static int Key(int tx, int ty) { return ty * 65536 + tx; }

        public static bool IsHalf(int state) { return state >= HalfSW && state <= HalfSE; }

        static Dictionary<string, Dictionary<int, int>> Table
        {
            get
            {
                if (table == null) { table = new Dictionary<string, Dictionary<int, int>>(); foreach (string line in Baked) ParseLine(line); }
                return table;
            }
        }

        /// <summary>Drops every live change: back to the committed edits (tests; static state survives Play sessions without Domain Reload).</summary>
        public static void ResetToBaked() { lock (gate) table = null; }

        /// <summary>Edit state of one tile (Open .. HalfSE), None when the tile has no edit.</summary>
        public static int GetState(string mapId, int tx, int ty)
        {
            Dictionary<int, int> m; int v;
            lock (gate) if (Table.TryGetValue(mapId, out m) && m.TryGetValue(Key(tx, ty), out v)) return v;
            return None;
        }

        /// <summary>Sets one tile's edit state (None removes it). The map applies it on its next TileMapBase.ReapplyCollisionEdits.</summary>
        public static void SetState(string mapId, int tx, int ty, int state)
        {
            if (tx < 0 || ty < 0 || tx >= 65536 || state < None || state > HalfSE) return;
            lock (gate)
            {
                Dictionary<int, int> m;
                if (!Table.TryGetValue(mapId, out m)) { if (state == None) return; m = new Dictionary<int, int>(); Table[mapId] = m; }
                if (state == None) m.Remove(Key(tx, ty)); else m[Key(tx, ty)] = state;
            }
        }

        /// <summary>Full-tile view: true solid, false walkable, null no edit or a half tile.</summary>
        public static bool? Get(string mapId, int tx, int ty)
        {
            int s = GetState(mapId, tx, ty);
            return s == Solid ? true : s == Open ? (bool?)false : null;
        }

        /// <summary>Full-tile edit (null removes).</summary>
        public static void Set(string mapId, int tx, int ty, bool? solid) { SetState(mapId, tx, ty, solid == null ? None : solid.Value ? Solid : Open); }

        /// <summary>The edits of one map (key = Key(tx, ty), value = state); empty when it has none.</summary>
        public static List<KeyValuePair<int, int>> For(string mapId)
        {
            Dictionary<int, int> m;
            lock (gate) return Table.TryGetValue(mapId, out m) ? new List<KeyValuePair<int, int>>(m) : new List<KeyValuePair<int, int>>();
        }

        public static int Count(string mapId) { Dictionary<int, int> m; lock (gate) return Table.TryGetValue(mapId, out m) ? m.Count : 0; }

        /// <summary>Merges one line ("mapId row tx+ tx- txsw ..."); a later line wins over an earlier one for the same tile. Malformed / unknown tokens are skipped.</summary>
        public static void ParseLine(string line)
        {
            if (string.IsNullOrEmpty(line)) return;
            string[] p = line.Split(new[] { ' ' }, System.StringSplitOptions.RemoveEmptyEntries);
            int ty;
            if (p.Length < 3 || !int.TryParse(p[1], out ty)) return;
            for (int i = 2; i < p.Length; i++)
            {
                string t = p[i];
                int d = 0;
                while (d < t.Length && t[d] >= '0' && t[d] <= '9') d++;
                int tx, state = System.Array.IndexOf(Suffix, t.Substring(d));
                if (d == 0 || state < 0 || !int.TryParse(t.Substring(0, d), out tx)) continue;
                SetState(p[0], tx, ty, state);
            }
        }

        /// <summary>The edits of one map as lines, sorted by row then column (deterministic: same edits, same text).</summary>
        public static List<string> Lines(string mapId)
        {
            var byRow = new SortedDictionary<int, SortedDictionary<int, int>>();
            foreach (KeyValuePair<int, int> e in For(mapId))
            {
                int ty = e.Key / 65536, tx = e.Key % 65536;
                SortedDictionary<int, int> r;
                if (!byRow.TryGetValue(ty, out r)) { r = new SortedDictionary<int, int>(); byRow[ty] = r; }
                r[tx] = e.Value;
            }
            var lines = new List<string>();
            foreach (KeyValuePair<int, SortedDictionary<int, int>> row in byRow)
            {
                var sb = new StringBuilder(mapId).Append(' ').Append(row.Key);
                foreach (KeyValuePair<int, int> c in row.Value) sb.Append(' ').Append(c.Key).Append(Suffix[c.Value]);
                lines.Add(sb.ToString());
            }
            return lines;
        }

        /// <summary>
        /// The whole CollisionEditsBaked.cs for the current table (every map, ids sorted). Tools/apply-collision-edits.py writes the identical text, so either can regenerate it.
        /// </summary>
        public static string GenerateBakedSource()
        {
            List<string> ids;
            lock (gate) ids = new List<string>(Table.Keys);
            ids.Sort(System.StringComparer.Ordinal);
            var sb = new StringBuilder();
            sb.Append("// GENERATED by the in-game collision editor (F9, Ctrl+F9, Ctrl+S) or Tools/apply-collision-edits.py. Do not edit by hand.\n");
            sb.Append("namespace ZenoniaProto\n{\n    public static partial class CollisionEdits\n    {\n");
            sb.Append("        /// <summary>Committed hand collision edits, one map row per line: \"mapId row tx+ tx- txsw ...\" (+ solid, - walkable, sw/nw/ne/se half tile).</summary>\n");
            sb.Append("        static readonly string[] Baked =\n        {\n");
            foreach (string id in ids)
                foreach (string line in Lines(id)) sb.Append("            \"").Append(line).Append("\",\n");
            sb.Append("        };\n    }\n}\n");
            return sb.ToString();
        }
    }
}
