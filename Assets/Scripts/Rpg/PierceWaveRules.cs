using System;

namespace ZenoniaProto.Rpg
{
    /// <summary>
    /// Hit test of a piercing combo shot (Battlemage hit 4 "Glacial Breakwave", 10/12/2026): the wave front is a box turned along the flight,
    /// `depth` units along the direction x `width` units across, centred on the shot point; a monster is caught when its axis-aligned hit box
    /// overlaps it (separating-axis test on the 4 axes). Engine-free (floats only) so the server, the client and dotnet tests share it.
    /// </summary>
    public static class PierceWaveRules
    {
        /// <summary>True when the wave box at (cx, cy), unit direction (dx, dy), overlaps the box [xMin, xMax] x [yMin, yMax].</summary>
        public static bool Overlaps(float cx, float cy, float dx, float dy, float depth, float width, float xMin, float yMin, float xMax, float yMax)
        {
            float len = (float)Math.Sqrt(dx * dx + dy * dy);
            if (len < 1e-5f) { dx = 1f; dy = 0f; } else { dx /= len; dy /= len; }
            float hd = depth * 0.5f, hw = width * 0.5f;
            float bx = (xMin + xMax) * 0.5f, by = (yMin + yMax) * 0.5f, ex = (xMax - xMin) * 0.5f, ey = (yMax - yMin) * 0.5f;
            float tx = bx - cx, ty = by - cy;
            // wave axes: along (dx, dy), across (-dy, dx); half extents of the monster box projected on each
            float ax = Math.Abs(dx), ay = Math.Abs(dy);
            if (Math.Abs(tx * dx + ty * dy) > hd + ex * ax + ey * ay) return false;
            if (Math.Abs(-tx * dy + ty * dx) > hw + ex * ay + ey * ax) return false;
            // world axes: the wave box projected on x / y
            if (Math.Abs(tx) > ex + hd * ax + hw * ay) return false;
            if (Math.Abs(ty) > ey + hd * ay + hw * ax) return false;
            return true;
        }
    }
}
