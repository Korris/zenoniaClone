using UnityEngine;

namespace ZenoniaProto
{
    public abstract partial class TileMapBase
    {
        const float HeadOnSlide = 0.05f; // |tangent . input| below this = pushing straight into the shape: stop instead of sliding sideways

        /// <summary>
        /// Moves a feet-anchored box (width w centred on feet, height h above feet) by (dx,dy), sweeping each axis in 1-unit steps like the web tilemap.moveBox,
        /// so it slides along terrain walls. A step stopped by a prop SHAPE or a rounded terrain corner (not a straight wall) goes along that surface instead
        /// (SlideStep), so the box rounds a trunk, a barrel, a box corner or the outer corner of a cliff without snagging. blockedX / blockedY = that axis stopped. Returns the new feet position.
        /// </summary>
        public Vector2 Move(Vector2 feet, float dx, float dy, float w, float h, out bool blockedX, out bool blockedY)
        {
            float x = feet.x, y = feet.y, hw = w * 0.5f;
            blockedX = blockedY = false;
            float remaining = Mathf.Abs(dx), sign = Mathf.Sign(dx);
            while (remaining > 1e-4f)
            {
                float step = Mathf.Min(1f, remaining), next = x + step * sign;
                if (!RectBlocked(next - hw, y, w, h)) x = next;
                else if (!SlideStep(ref x, ref y, step * sign, 0f, w, h)) { blockedX = true; break; }
                remaining -= step;
            }
            remaining = Mathf.Abs(dy); sign = Mathf.Sign(dy);
            while (remaining > 1e-4f)
            {
                float step = Mathf.Min(1f, remaining), next = y + step * sign;
                if (!RectBlocked(x - hw, next, w, h)) y = next;
                else if (!SlideStep(ref x, ref y, 0f, step * sign, w, h)) { blockedY = true; break; }
                remaining -= step;
            }
            return new Vector2(x, y);
        }

        /// <summary>
        /// The step (sx, sy) from feet (x, y) runs into something. When that is only prop shapes / rounded terrain corners, take the same-length step along their surface tangent, on the side
        /// that still moves the way the input points; false (no move) when a straight terrain edge blocks, the push is head-on, or the tangent step is blocked too.
        /// </summary>
        bool SlideStep(ref float x, ref float y, float sx, float sy, float w, float h)
        {
            float hw = w * 0.5f, tx = x + sx, ty = y + sy;
            bool hard; float nx, ny, tnx, tny;
            TerrainContact(tx - hw, ty, w, h, true, out hard, out tnx, out tny);
            if (hard) return false; // a straight wall edge: that axis stops, the other axis of the sweep slides along it as before
            shapes.PushNormal(tx - hw, ty, w, h, out nx, out ny);
            nx += tnx; ny += tny;   // rounded terrain corners slide like round props
            float len = (float)System.Math.Sqrt(nx * nx + ny * ny);
            if (len < 1e-6f) return false;
            nx /= len; ny /= len;
            float step = (float)System.Math.Sqrt(sx * sx + sy * sy), mx = sx / step, my = sy / step;
            float gx = -ny, gy = nx;                  // tangent
            float along = gx * mx + gy * my;
            if (Mathf.Abs(along) < HeadOnSlide) return false;
            if (along < 0f) { gx = -gx; gy = -gy; }
            float px = x + gx * step, py = y + gy * step;
            if (!RectBlocked(px - hw, py, w, h)) { x = px; y = py; return true; }
            // tangent still clips (a box corner, a tight curve): step sideways only, off the shape, and try forward again next step
            if (sx != 0f) { px = x; py = y + (ny >= 0f ? step : -step); }
            else { px = x + (nx >= 0f ? step : -step); py = y; }
            if (RectBlocked(px - hw, py, w, h)) return false;
            x = px; y = py;
            return true;
        }
    }
}
