namespace ZenoniaProto
{
    /// <summary>
    /// Sub-tile collision shape of a prop type, in tiles relative to the prop anchor: x from the centre of the footprint (east +), y up from the bottom of the
    /// footprint row. Ellipse (round things: trunk, rock, barrel, well...; Rx / Ry = radii) or axis-aligned Box (Rx / Ry = half sizes).
    /// Table: PropCollisionShapeOverrides (hand-tuned) over PropCollisionShapesGenerated (Tools/suggest-prop-collision-shapes.py); a solid prop in neither
    /// keeps its full footprint box (the old tile blocking).
    /// </summary>
    public struct PropShapeDef
    {
        public bool IsEllipse;
        public float Cx, Cy, Rx, Ry;

        public static PropShapeDef Ellipse(float cx, float cy, float rx, float ry) { return new PropShapeDef { IsEllipse = true, Cx = cx, Cy = cy, Rx = rx, Ry = ry }; }
        public static PropShapeDef Box(float cx, float cy, float hw, float hh) { return new PropShapeDef { IsEllipse = false, Cx = cx, Cy = cy, Rx = hw, Ry = hh }; }

        /// <summary>The shape of a prop type; walk-through props (FootH 0) have none.</summary>
        public static bool TryGet(string type, PropDef d, out PropShapeDef s)
        {
            s = default(PropShapeDef);
            if (d.FootH <= 0 || d.FootW <= 0) return false;
            if (PropCollisionShapeOverrides.Defs.TryGetValue(type, out s)) return true;
            if (PropCollisionShapesGenerated.Defs.TryGetValue(type, out s)) return true;
            s = Box(0f, d.FootH * 0.5f, d.FootW * 0.5f, d.FootH * 0.5f);
            return true;
        }
    }
}
