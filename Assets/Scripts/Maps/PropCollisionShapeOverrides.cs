using System.Collections.Generic;

namespace ZenoniaProto
{
    /// <summary>
    /// Hand-tuned prop collision shapes (win over PropCollisionShapesGenerated). Same units as PropShapeDef: tiles, x from the footprint centre,
    /// y up from the bottom of the footprint row. Check a change with the F9 overlay (or `--solids`) in game. Keep shapes inside the footprint unless the
    /// road / stairs around the prop were checked: a shape outside it blocks tiles that used to be free.
    /// </summary>
    public static class PropCollisionShapeOverrides
    {
        public static readonly Dictionary<string, PropShapeDef> Defs = new Dictionary<string, PropShapeDef>
        {
            // Frost Hollow: the fence is a thin rail line, not a 2x1 block (hero walks up to the rails from both sides)
            { "fhFence", PropShapeDef.Box(0f, 0.4f, 0.94f, 0.22f) },
            // the tent: its cloth base, the guy ropes at the front corners stay walkable
            { "fhTent", PropShapeDef.Box(0f, 0.95f, 1.3f, 0.75f) },
            // campfire: the ring of stones
            { "fhCampfire", PropShapeDef.Ellipse(0f, 0.55f, 0.48f, 0.34f) },
            // Sunshore Beach palms (12/12/2026): only the trunk foot blocks, the crown is walked behind; the rock palms block their rock middle
            { "ssbPalmTallA", PropShapeDef.Ellipse(0f, 0.35f, 0.3f, 0.22f) }, { "ssbPalmTallB", PropShapeDef.Ellipse(0f, 0.35f, 0.3f, 0.22f) },
            { "ssbPalmTallC", PropShapeDef.Ellipse(0f, 0.35f, 0.3f, 0.22f) }, { "ssbPalmLowA", PropShapeDef.Ellipse(0f, 0.35f, 0.26f, 0.2f) },
            { "ssbPalmLowB", PropShapeDef.Ellipse(0f, 0.35f, 0.26f, 0.2f) }, { "ssbPalmLowC", PropShapeDef.Ellipse(0f, 0.35f, 0.26f, 0.2f) },
            { "ssbPalmRockA", PropShapeDef.Ellipse(0f, 0.45f, 0.48f, 0.4f) }, { "ssbPalmRockB", PropShapeDef.Ellipse(0f, 0.45f, 0.48f, 0.4f) },
            { "ssbPalmRockC", PropShapeDef.Ellipse(0f, 0.45f, 0.48f, 0.4f) },
        };
    }
}
