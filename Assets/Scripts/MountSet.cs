using System.Collections.Generic;
using UnityEngine;
using ZenoniaProto.Rpg;

namespace ZenoniaProto
{
    /// <summary>
    /// One mount's art (Tools/build-mount-sheets.py): Sprites/mounts/&lt;folder&gt;/run (4 x 4 cells, rows down, up, left, right) + Data/mounts/&lt;folder&gt;.json.
    /// Every cell is cut at its `cut` row (+ the frame's bob) into two sprites sharing one pivot (the feet): Back = the part above, drawn behind the
    /// rider; Front = the part below, drawn over the rider (MountView). Seat = where the rider's crotch goes, in world units above / beside the feet.
    /// </summary>
    public sealed class MountSet
    {
        [System.Serializable] class RowFile { public float[] seatX, seatY; public int cut, clipBelow; public int[] bob; public int idle; }
        [System.Serializable] class MountFile { public string sheet; public int cell, feet; public float unitsPerPx; public RowFile[] rows; }

        static readonly Dictionary<string, MountSet> Cache = new Dictionary<string, MountSet>();

        public Sprite[][] Back, Front;         // [row][frame]
        Vector2[][] seat;                        // [row][frame], world units from the feet (before the hero's figure scale)
        int[] idle;
        float[] clipBelow;                       // [row] world units: the rider is clipped this far below the seat (under the front part, so its straight edge never shows)

        public int Frames(int row) { return Back != null && row >= 0 && row < Back.Length ? Back[row].Length : 0; }
        public int IdleFrame(int row) { return idle != null && row >= 0 && row < idle.Length ? idle[row] : 0; }
        public Vector2 Seat(int row, int frame) { return seat[row][Mathf.Clamp(frame, 0, seat[row].Length - 1)]; }
        public float ClipBelow(int row) { return clipBelow[row]; }
        /// <summary>Ground blob width (world units, before the figure scale): the body's length seen from the side, its width from the front / back.</summary>
        public float ShadowWidth(int row) { return cellUnits * (row >= 2 ? 0.62f : 0.36f); }
        float cellUnits;

        /// <summary>The set of `m`, loaded once; null (and a warning) when its art is missing.</summary>
        public static MountSet For(MountDef m)
        {
            if (m == null) return null;
            MountSet s;
            if (Cache.TryGetValue(m.Folder, out s)) return s;
            Cache[m.Folder] = s = Load(m.Folder);
            if (s == null) Debug.LogWarning("[ZenoniaProto] mount " + m.Id + ": no art at Data/mounts/" + m.Folder);
            return s;
        }

        static MountSet Load(string folder)
        {
            TextAsset ta = Resources.Load<TextAsset>("Data/mounts/" + folder);
            if (ta == null) return null;
            MountFile f = JsonUtility.FromJson<MountFile>(ta.text);
            Texture2D tex = f != null && f.rows != null && f.rows.Length == 4 && f.unitsPerPx > 0f ? SpriteSheet.TryLoad(f.sheet) : null;
            if (tex == null) return null;
            float ppu = 1f / f.unitsPerPx;
            float cellUnitsV = f.cell * f.unitsPerPx;
            int cols = tex.width / f.cell, c = f.cell;
            var s = new MountSet { Back = new Sprite[4][], Front = new Sprite[4][], seat = new Vector2[4][], idle = new int[4], clipBelow = new float[4], cellUnits = cellUnitsV };
            for (int r = 0; r < 4; r++)
            {
                RowFile row = f.rows[r];
                s.Back[r] = new Sprite[cols]; s.Front[r] = new Sprite[cols]; s.seat[r] = new Vector2[cols];
                s.idle[r] = Mathf.Clamp(row.idle, 0, cols - 1);
                s.clipBelow[r] = row.clipBelow * f.unitsPerPx;
                for (int k = 0; k < cols; k++)
                {
                    // cut 0 = no back part: the whole cell is drawn over the rider (down row: above the seat is only the head / mane, in front of the rider).
                    // cut -1 = no front part: the whole cell is drawn behind the rider (up row, user 06/12: the seated rider shows whole, never sliced).
                    int cut = row.cut == 0 ? 0 : row.cut < 0 ? c : Mathf.Clamp(row.cut + (row.bob != null && k < row.bob.Length ? row.bob[k] : 0), 1, c - 1); // cell rows, y down
                    float x0 = k * c, top = tex.height - r * c;                                                           // texture space, y up
                    // Back: cell rows [0, cut); its bottom edge lies (feet - cut) px above the feet, so the pivot sits below the rect.
                    s.Back[r][k] = cut == 0 ? null : Sprite.Create(tex, new Rect(x0, top - cut, c, cut), new Vector2(0.5f, -(f.feet - cut) / (float)cut), ppu, 0, SpriteMeshType.FullRect);
                    // Front: cell rows [cut, c); the feet are (c - feet) px above its bottom edge.
                    s.Front[r][k] = cut == c ? null : Sprite.Create(tex, new Rect(x0, top - c, c, c - cut), new Vector2(0.5f, (c - f.feet) / (float)(c - cut)), ppu, 0, SpriteMeshType.FullRect);
                    float sx = row.seatX != null && k < row.seatX.Length ? row.seatX[k] : c * 0.5f, sy = row.seatY != null && k < row.seatY.Length ? row.seatY[k] : f.feet;
                    s.seat[r][k] = new Vector2((sx - c * 0.5f) * f.unitsPerPx, (f.feet - sy) * f.unitsPerPx);
                }
            }
            return s;
        }
    }
}
