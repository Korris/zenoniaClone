using System.Collections.Generic;
using UnityEngine;
using ZenoniaProto.Rpg;

namespace ZenoniaProto
{
    /// <summary>
    /// One mount's art (Tools/build-mount-sheets.py): Sprites/mounts/&lt;folder&gt;/run (4 x 4 cells, rows down, up, left, right) + Data/mounts/&lt;folder&gt;.json.
    /// Every cell is cut at its `cut` row (+ the frame's bob) into two sprites sharing one pivot (the feet): Back = the part above, drawn behind the
    /// rider; Front = the part below, drawn over the rider (MountView). Seat = where the rider's crotch goes, in world units above / beside the feet.
    /// Optional (Aurora Unicorn, 24/12/2026): `walkStart` = first walk column (earlier columns are the standing pose, the run loop skips them) and
    /// `cuteSheet` = a second 4 x 4 sheet of one-shot idle actions: its columns are appended after the run columns (frames runCols .. runCols + n - 1,
    /// seat / bob arrays continue), `cuteMs` = how long each of them shows. Mounts without these fields behave exactly as before.
    /// </summary>
    public sealed class MountSet
    {
        [System.Serializable] class RowFile { public float[] seatX, seatY; public int cut, clipBelow; public int[] bob; public int idle; }
        [System.Serializable] class MountFile { public string sheet, cuteSheet, frontSheet, frontCuteSheet; public int cell, feet, walkStart; public int[] cuteMs; public float unitsPerPx; public RowFile[] rows; }

        static readonly Dictionary<string, MountSet> Cache = new Dictionary<string, MountSet>();

        public Sprite[][] Back, Front;         // [row][frame]
        /// <summary>"Sandwich" mount (24/12/2026, user: cách 2): `frontSheet` (+ `frontCuteSheet`) = a painted overlay on the same grid holding only what
        /// covers the rider (saddle handle over the fingers, near saddle flap, the head + mane in the down view). Back = the whole main cell, Front = the
        /// whole overlay cell, drawn over the rider in EVERY direction (HeroRenderer.ShowMount); `cut` is ignored.</summary>
        public bool FrontOverlay { get; private set; }
        Vector2[][] seat;                        // [row][frame], world units from the feet (before the hero's figure scale)
        int[] idle;
        float[] clipBelow;                       // [row] world units: the rider is clipped this far below the seat (under the front part, so its straight edge never shows)
        int runCols, cuteCols;
        int[] cuteMs;

        /// <summary>All frames of a row (run columns + idle-action columns).</summary>
        public int Frames(int row) { return Back != null && row >= 0 && row < Back.Length ? Back[row].Length : 0; }
        /// <summary>First frame of the run loop and how many frames it has (the standing columns before it are skipped).</summary>
        public int WalkStart { get; private set; }
        public int WalkFrames { get { return Mathf.Max(1, runCols - WalkStart); } }
        /// <summary>Number of one-shot idle-action frames (0 = this mount has none) and their length in ms.</summary>
        public int CuteFrames { get { return cuteCols; } }
        public int CuteFrame(int i) { return runCols + i; }
        public int CuteMs(int i) { return cuteMs != null && i >= 0 && i < cuteMs.Length ? cuteMs[i] : 200; }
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
            Texture2D cuteTex = string.IsNullOrEmpty(f.cuteSheet) ? null : SpriteSheet.TryLoad(f.cuteSheet);
            Texture2D frontTex = string.IsNullOrEmpty(f.frontSheet) ? null : SpriteSheet.TryLoad(f.frontSheet);
            Texture2D frontCuteTex = string.IsNullOrEmpty(f.frontCuteSheet) ? null : SpriteSheet.TryLoad(f.frontCuteSheet);
            float ppu = 1f / f.unitsPerPx;
            float cellUnitsV = f.cell * f.unitsPerPx;
            int c = f.cell, runN = tex.width / c, cuteN = cuteTex != null ? cuteTex.width / c : 0, cols = runN + cuteN;
            var s = new MountSet
            {
                Back = new Sprite[4][], Front = new Sprite[4][], seat = new Vector2[4][], idle = new int[4], clipBelow = new float[4], cellUnits = cellUnitsV,
                runCols = runN, cuteCols = cuteN, cuteMs = f.cuteMs, WalkStart = Mathf.Clamp(f.walkStart, 0, runN - 1), FrontOverlay = frontTex != null
            };
            for (int r = 0; r < 4; r++)
            {
                RowFile row = f.rows[r];
                s.Back[r] = new Sprite[cols]; s.Front[r] = new Sprite[cols]; s.seat[r] = new Vector2[cols];
                s.idle[r] = Mathf.Clamp(row.idle, 0, runN - 1);
                s.clipBelow[r] = row.clipBelow * f.unitsPerPx;
                for (int k = 0; k < cols; k++)
                {
                    Texture2D t = k < runN ? tex : cuteTex;      // appended idle-action columns come from the second sheet
                    // cut 0 = no back part: the whole cell is drawn over the rider (down row: above the seat is only the head / mane, in front of the rider).
                    // cut -1 = no front part: the whole cell is drawn behind the rider (up row, user 06/12: the seated rider shows whole, never sliced).
                    int cut = row.cut == 0 ? 0 : row.cut < 0 ? c : Mathf.Clamp(row.cut + (row.bob != null && k < row.bob.Length ? row.bob[k] : 0), 1, c - 1); // cell rows, y down
                    float x0 = (k < runN ? k : k - runN) * c, top = t.height - r * c;                                      // texture space, y up
                    // Back: cell rows [0, cut); its bottom edge lies (feet - cut) px above the feet, so the pivot sits below the rect.
                    s.Back[r][k] = cut == 0 ? null : Sprite.Create(t, new Rect(x0, top - cut, c, cut), new Vector2(0.5f, -(f.feet - cut) / (float)cut), ppu, 0, SpriteMeshType.FullRect);
                    // Front: cell rows [cut, c); the feet are (c - feet) px above its bottom edge.
                    s.Front[r][k] = cut == c ? null : Sprite.Create(t, new Rect(x0, top - c, c, c - cut), new Vector2(0.5f, (c - f.feet) / (float)(c - cut)), ppu, 0, SpriteMeshType.FullRect);
                    if (frontTex != null)
                    {
                        Texture2D ft = k < runN ? frontTex : frontCuteTex;
                        var whole = new Vector2(0.5f, (c - f.feet) / (float)c);              // pivot at the feet, cell rows y down
                        s.Back[r][k] = Sprite.Create(t, new Rect(x0, top - c, c, c), whole, ppu, 0, SpriteMeshType.FullRect);
                        s.Front[r][k] = ft == null ? null : Sprite.Create(ft, new Rect(x0, top - c, c, c), whole, ppu, 0, SpriteMeshType.FullRect);
                    }
                    float sx = row.seatX != null && k < row.seatX.Length ? row.seatX[k] : c * 0.5f, sy = row.seatY != null && k < row.seatY.Length ? row.seatY[k] : f.feet;
                    s.seat[r][k] = new Vector2((sx - c * 0.5f) * f.unitsPerPx, (f.feet - sy) * f.unitsPerPx);
                }
            }
            return s;
        }
    }
}
