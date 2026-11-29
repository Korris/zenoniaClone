"""Clover Meadows V5 "painted ground" (27/11/2026, user: the pasted stair / terrace sprites "look unrelated" -> do it the Frost Hollow 2D way:
the whole ground is ONE ChatGPT painting with cliffs, stairs, terraces, bridge and stream painted in, same light everywhere).

    python Tools/clover-painted-ground.py base      # layout base = generated ground (tiers, faces, stream) + the flat transition / bridge pieces,
                                                    # saved as the "before" ground of Tools/install-map-ro-redraw-windows.py (map key clover-meadows)
    python Tools/install-map-ro-redraw-windows.py layout  clover-meadows   # 3 x 3 windows (36 x 24 tiles, 1536 x 1024) -> send each to ChatGPT
    python Tools/install-map-ro-redraw-windows.py check   clover-meadows   # 50 % blend of each aligned painting over its layout
    python Tools/install-map-ro-redraw-windows.py install clover-meadows   # ECC + optical-flow aligned onto the layout, cross-faded, into the chunks
    python Tools/install-map-ro-redraw-windows.py solids  clover-meadows   # blocked tiles over the painting: check every staircase by eye
    python Tools/place-tau-25d-props.py meadows --minimap                  # painted pieces are no longer props (PAINTED in tau_clover_v3_props_layout)

Rows stay the layout's (Tools/tau_clover_v3_layout.py): the painting is warped onto the layout, not the other way round. Do NOT re-run
Tools/build-tau-25d-ground.py meadows after installing: it would overwrite the painting with the generated ground.
"""
import os, re, sys
import numpy as np
from PIL import Image

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
T = 64
FLAT = re.compile(r"Inlay|LongBridge|Waterfall")


def base():
    sys.path.insert(0, os.path.join(ROOT, "Tools"))
    g = Image.new("RGB", (96 * T, 64 * T))
    tiles = os.path.join(ROOT, "Assets", "Resources", "Sprites", "village", "tiles")
    for r in range(4):
        for c in range(4):
            im = Image.open(os.path.join(tiles, "tau-clover-meadows-ground-r%dc%d.png" % (r, c))).convert("RGB")
            g.paste(im, (c * im.width, r * im.height))
    g = g.convert("RGBA")
    defs = {m[0]: (float(m[1]), float(m[2]), int(m[3])) for m in re.findall(r'\{ "(\w+)", new PropDef\(([\d.]+)f, ([\d.]+)f, (\d+), \d+\) \}',
            open(os.path.join(ROOT, "Assets", "Scripts", "Maps", "TauPropDefs.cs"), encoding="utf-8").read())}
    import tau_clover_v3_props_layout as CP   # V5: the WHOLE prop plan (trees, rocks, ruins, gates, decor) goes into the layout ChatGPT repaints
    props = CP.plan()
    flat = [p for p in props if FLAT.search(p[0]) or (p[0] in defs and defs[p[0]][1] <= 3)]
    stand = sorted([p for p in props if p not in flat], key=lambda p: int(p[2])) if CP.TREES_PAINTED else []   # terrain-only layout otherwise
    n = 0
    for name, tx, ty in flat + stand:
        if name not in defs or not os.path.exists(os.path.join(ROOT, "Assets", "Resources", "Sprites", "village", "props", name + ".png")): continue
        w, h, fw = defs[name]
        im = Image.open(os.path.join(ROOT, "Assets", "Resources", "Sprites", "village", "props", name + ".png")).convert("RGBA")
        g.alpha_composite(im, (int((int(tx) + fw / 2.0) * T - im.width / 2), int((int(ty) + 1) * T - im.height))); n += 1
    d = os.path.join(ROOT, "Assets", "ArtLibrary", "maps", "clover-meadows", "ro-soft-redraw"); os.makedirs(d, exist_ok=True)
    if os.path.exists(os.path.join(d, "clover-meadows-before-ground.jpg")) and "--force" not in sys.argv: raise SystemExit("before ground exists (the tiles may already be the painting): --force to rebuild")
    p = os.path.join(d, "clover-meadows-before-ground.jpg"); g.convert("RGB").save(p, quality=93); print(p, n, "pieces baked (whole plan)")


if __name__ == "__main__":
    {"base": base}[sys.argv[1]]()
