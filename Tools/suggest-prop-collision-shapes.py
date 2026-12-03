"""Suggests a sub-tile collision shape for every SOLID prop type (PropDef FootH > 0) from its sprite's ground footprint, and writes
Assets/Scripts/Maps/PropCollisionShapesGenerated.cs (hand tuning goes in PropCollisionShapeOverrides.cs, which wins over this table).

Usage: python Tools/suggest-prop-collision-shapes.py [--preview out.png] [--only fh]

How a shape is read from the PNG (Sprites/village/props/<type>.png, 64 px per tile, pivot bottom-centre = centre of the footprint, bottom of its lowest row):
- Round / organic things (trees, rocks, crystals, rune stones, posts, lanterns, barrels, wells, campfires, towers...: ROUND_WORDS) get an ellipse at the base:
  the opaque pixels (alpha > 0.7, so the soft contact shadow does not count) in a band at the bottom of the art (BAND_TILES above the lowest opaque row)
  give the centre and the width; the ellipse is as deep as 0.55 x its width (the 3/4 view squashes a round base), its lowest point on the lowest opaque row.
  Trees use only the trunk (narrowest row of the band) so the hero walks right up to the bark and behind the canopy.
- Everything else (fences, walls, tents, houses, stalls, cliffs, stairs, crates...) keeps its full footprint box: those are built to be walls.
Every shape is clamped inside the old tile footprint, so a prop never blocks MORE than before: roads, stairs and bridges stay free (map rule 1).
Units: tiles, x from the footprint centre (east +), y up from the bottom of the footprint row.
"""
import os, re, sys
import numpy as np
from PIL import Image, ImageDraw

HERE = os.path.dirname(os.path.abspath(__file__))
ROOT = os.path.normpath(os.path.join(HERE, ".."))
MAPS = os.path.join(ROOT, "Assets/Scripts/Maps")
PROPS = os.path.join(ROOT, "Assets/Resources/Sprites/village/props")
OUT = os.path.join(MAPS, "PropCollisionShapesGenerated.cs")
PX = 64.0           # source px per tile
BAND_TILES = 0.4    # height of the base band read for the footprint
ALPHA = 0.7 * 255

ROUND_WORDS = ["tree", "oak", "pine", "palm", "acacia", "birch", "willow", "mushroom", "rock", "boulder", "crystal", "rune", "pillar", "post",
               "lantern", "lamp", "barrel", "jar", "well", "fountain", "statue", "monument", "campfire", "stump", "cactus", "tower", "scarecrow",
               "signpost", "obelisk", "orb", "stalagmite", "bones", "haystack", "nest", "mangrove", "planter", "totem", "brazier", "column", "bush",
               "slab", "stone", "urn", "pot", "torch"]
BOX_WORDS = ["fence", "wall", "tent", "house", "cottage", "lodge", "workshop", "stall", "wagon", "shed", "barricade", "arch", "shrine", "cliff",
             "cave", "stairs", "crate", "woodpile", "board", "gate", "inn", "shop", "forge", "residence", "bridge", "palisade", "hall", "guild",
             "market", "bench", "table", "terrace", "boat", "dock", "mill", "roots"]
TREE_WORDS = ["tree", "oak", "pine", "palm", "acacia", "birch", "willow"]

DEF_RE = re.compile(r'\{\s*"(\w+)",\s*new PropDef\(\s*([\d.]+)f?,\s*([\d.]+)f?,\s*(\d+),\s*(\d+)\s*\)\s*\}')


def prop_defs():
    """Every PropDef, first table wins like VillagePropDefs.TryGet (Village, FrostHollow, Bramblewood, Sunbreak, Scorpion, Tau)."""
    defs = {}
    order = ["VillagePropDefs.cs", "FrostHollowPropDefs.cs", "BramblewoodForestPropDefs.cs", "SunbreakFoothillsPropDefs.cs", "ScorpionGorgePropDefs.cs", "TauPropDefs.cs"]
    rest = sorted(f for f in os.listdir(MAPS) if f.endswith("PropDefs.cs") and f not in order)
    for f in order + rest:
        if not os.path.exists(os.path.join(MAPS, f)): continue
        for m in DEF_RE.finditer(open(os.path.join(MAPS, f), encoding="utf-8").read()):
            defs.setdefault(m.group(1), (float(m.group(2)), float(m.group(3)), int(m.group(4)), int(m.group(5))))
    return defs


def kind(name):
    n = name.lower()
    # box words first: "fhCliffPillar" / "stoneWall" are walls, "rbStonePillar" is round
    if any(w in n for w in BOX_WORDS) and not n.endswith("pillar"): return "box"
    if any(w in n for w in ROUND_WORDS): return "ellipse"
    return "box"


def suggest(name, d):
    w, h, fw, fh = d
    hw, top = fw * 0.5, float(fh)
    if kind(name) == "box": return ("box", 0.0, fh * 0.5, hw, fh * 0.5), None
    path = os.path.join(PROPS, name + ".png")
    if not os.path.exists(path): return ("box", 0.0, fh * 0.5, hw, fh * 0.5), None
    a = np.asarray(Image.open(path).convert("RGBA"))[..., 3]
    H, W = a.shape
    rows = np.where((a > ALPHA).sum(axis=1) > 0)[0]
    if len(rows) == 0: return ("box", 0.0, fh * 0.5, hw, fh * 0.5), None
    bottom = rows.max()                                      # lowest opaque row (image y down)
    band = a[max(0, int(bottom - BAND_TILES * PX)):bottom + 1] > ALPHA
    spans = []
    for r in band:
        xs = np.where(r)[0]
        if len(xs) >= 3: spans.append((xs.min(), xs.max()))
    if not spans: return ("box", 0.0, fh * 0.5, hw, fh * 0.5), None
    widths = np.array([s[1] - s[0] + 1 for s in spans])
    if any(t in name.lower() for t in TREE_WORDS):
        # the trunk: narrowest rows of the band (roots / snow skirts flare out at the very bottom)
        i = int(np.argsort(widths)[len(widths) // 4])
    else:
        i = int(np.argsort(widths)[int(len(widths) * 0.75)])  # the body: one of the widest rows, not a stray flare
    x0, x1 = spans[i]
    cx = ((x0 + x1 + 1) * 0.5 - W * 0.5) / PX
    rx = (x1 - x0 + 1) * 0.5 / PX * 0.92                     # a hair inside the outline: brushing the art never snags
    base = (H - 1 - bottom) / PX                             # lowest opaque row above the footprint bottom
    ry = rx * 0.55
    cy = base + ry
    # clamp inside the old footprint box (never block more than before)
    rx, ry = max(rx, 0.12), max(ry, 0.1)
    rx = min(rx, hw); cx = max(-hw + rx, min(hw - rx, cx))
    ry = min(ry, top * 0.5); cy = max(ry, min(top - ry, cy))
    return ("ellipse", round(cx, 3), round(cy, 3), round(rx, 3), round(ry, 3)), (x0, x1, bottom)


def main():
    args = sys.argv[1:]
    only = args[args.index("--only") + 1] if "--only" in args else None
    preview = args[args.index("--preview") + 1] if "--preview" in args else None
    defs = prop_defs()
    out, shown = [], []
    for name in sorted(defs):
        d = defs[name]
        if d[3] == 0: continue                               # walk-through: no collision at all
        s, _ = suggest(name, d)
        out.append((name, s))
        if (only is None or name.startswith(only)) and s[0] == 'ellipse' or (only is not None and name.startswith(only) and '--boxes' in args): shown.append((name, d, s))
    lines = []
    for name, s in out:
        if s[0] == "ellipse":
            lines.append('            { "%s", PropShapeDef.Ellipse(%sf, %sf, %sf, %sf) },' % ((name,) + tuple(fmt(v) for v in s[1:])))
        else:
            lines.append('            { "%s", PropShapeDef.Box(%sf, %sf, %sf, %sf) },' % ((name,) + tuple(fmt(v) for v in s[1:])))
    src = GEN_HEAD + "\n".join(lines) + GEN_TAIL
    open(OUT, "w", encoding="utf-8", newline="\n").write(src)
    print("wrote", OUT, len(out), "shapes,", sum(1 for _, s in out if s[0] == "ellipse"), "ellipses")
    if preview: write_preview(preview, shown)


def fmt(v):
    s = ("%.3f" % v).rstrip("0").rstrip(".")
    return s if s not in ("-0", "") else "0"


def write_preview(path, shown):
    """Each prop on a grey card: old footprint (red), the shape (cyan); cards at most 320 px."""
    cells, pad = [], 8
    for name, d, s in shown:
        p = os.path.join(PROPS, name + ".png")
        if not os.path.exists(p): continue
        im = Image.open(p).convert("RGBA")
        W, H = im.size
        fw, fh = d[2], d[3]
        cw, ch = max(W, int(fw * PX)) + 2 * pad, H + 2 * pad + 14
        card = Image.new("RGBA", (cw, ch), (96, 104, 112, 255))
        card.alpha_composite(im, ((cw - W) // 2, pad))
        dr = ImageDraw.Draw(card)
        ox, oy = cw / 2.0, pad + H                           # pivot: bottom-centre of the art
        dr.rectangle([ox - fw * PX / 2, oy - fh * PX, ox + fw * PX / 2, oy], outline=(255, 60, 60, 255))
        if s[0] == "ellipse":
            _, cx, cy, rx, ry = s
            dr.ellipse([ox + (cx - rx) * PX, oy - (cy + ry) * PX, ox + (cx + rx) * PX, oy - (cy - ry) * PX], outline=(60, 255, 255, 255), width=2)
        else:
            _, cx, cy, bw, bh = s
            dr.rectangle([ox + (cx - bw) * PX, oy - (cy + bh) * PX, ox + (cx + bw) * PX, oy - (cy - bh) * PX], outline=(60, 255, 255, 255), width=2)
        dr.text((3, ch - 13), name, fill=(255, 255, 255, 255))
        k = min(2.0, 320.0 / max(cw, ch))                    # small props 2x, big buildings shrunk to a 320 px card
        cells.append(card.resize((max(1, int(cw * k)), max(1, int(ch * k))), Image.NEAREST))
    if not cells: return
    cols = 10
    cw = max(c.size[0] for c in cells); ch = max(c.size[1] for c in cells)
    sheet = Image.new("RGBA", (cols * cw, ((len(cells) + cols - 1) // cols) * ch), (40, 40, 48, 255))
    for i, c in enumerate(cells): sheet.alpha_composite(c, ((i % cols) * cw, (i // cols) * ch))
    sheet.save(path)
    print("preview", path)


GEN_HEAD = '''using System.Collections.Generic;

namespace ZenoniaProto
{
    /// <summary>
    /// GENERATED by Tools/suggest-prop-collision-shapes.py from each solid prop's sprite (do not edit: hand tuning goes in PropCollisionShapeOverrides.cs).
    /// Round things: an ellipse on the ground footprint of the art (trees: the trunk); walls / buildings / fences: their full footprint box.
    /// Tiles, x from the footprint centre, y up from the bottom of the footprint row; every shape lies inside the old footprint.
    /// </summary>
    public static class PropCollisionShapesGenerated
    {
        public static readonly Dictionary<string, PropShapeDef> Defs = new Dictionary<string, PropShapeDef>
        {
'''
GEN_TAIL = '''
        };
    }
}
'''

if __name__ == "__main__":
    main()
