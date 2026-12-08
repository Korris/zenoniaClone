"""Occluder pieces of Embermaw Caldera (07/12/2026, docs/map-design-rules.md rules 11-13), from the hand OBJECTS of Tools/embermaw_caldera_rows.py.

    python Tools/embermaw_caldera_occluders.py             # atlas pages + JSON + preview images
    python Tools/embermaw_caldera_occluders.py --preview   # previews only

Copy of Tools/solara_oasis_occluders.py with the Embermaw paths and its own ground model: the grey-brown cobbles (hue 8-26, mid saturation, bright) are
"probably ground" inside a gcfull outline; saturated crystals / magma glow, dark basalt and the pale gold stone (hue > 26) seed the object.
Original Solara notes follow.

Same cutting as Gilded Dunes (Tools/gilded_dunes_occluders.py: hand polygon refined by GrabCut, forced parts, holes = ground seen through the object,
1 px soft edge), only the map paths differ. Output: Sprites/village/tiles/solara-oasis-occluders-N.png + Data/maps/solara-oasis-occluders.json, drawn by
the shared runtime PaintedMapOccluders.cs (SolaraOasisMap.OccluderData): a piece is drawn over every unit whose feet are north of its base row + 0.65.
Re-check the polygons after any change of the installed ground (python Tools/build-solara-oasis-v2-painted.py game).
"""
import json
import os
import sys

import numpy as np

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import gilded_dunes_occluders as cut  # noqa: E402
import embermaw_caldera_rows as rows  # noqa: E402
from painted_map_footprints import load_chunks  # noqa: E402
from painted_map_occluders import pack, PAGE  # noqa: E402
from PIL import Image  # noqa: E402

cut.rows = rows   # the shared cutter reads OBJECTS / floor / GRID from its `rows` module
_shared_piece_mask = cut.piece_mask


def paving(img):
    """Pink-beige paving / deck stone and its grout (low saturation, warm, not dark): GrabCut's 'probably background' inside a gcfull outline.
    Without it the darker grout read as object and whole paving squares stayed in the palm pieces."""
    import cv2
    a = cv2.GaussianBlur(img.astype(np.float32), (0, 0), 1.5)
    hsv = cv2.cvtColor(a / 255.0, cv2.COLOR_RGB2HSV)
    h, sat, v = hsv[..., 0], hsv[..., 1], hsv[..., 2]
    return (h > 8) & (h < 26) & (sat > 0.2) & (sat < 0.6) & (v > 0.5)


def strong_object(img):
    """Pixels that are surely not paving: saturated (leaves, gold, teal, red cloth), dark (outlines, trunk shadows), green / teal hues."""
    import cv2
    a = cv2.GaussianBlur(img.astype(np.float32), (0, 0), 1.0)
    hsv = cv2.cvtColor(a / 255.0, cv2.COLOR_RGB2HSV)
    h, sat, v = hsv[..., 0], hsv[..., 1], hsv[..., 2]
    return (sat > 0.65) | (v < 0.42) | ((h > 26) & (h < 70) & (sat > 0.25)) | ((h > 50) & (h < 260) & (sat > 0.22))


_PAVE = {}


def piece_mask(img, objmask, o):
    """gcfull with the paving inside the outline as 'probably background' (Solara's paving shares the warm band with the gold / cream objects)."""
    if o.get("mask") != "gcfull": return _shared_piece_mask(img, objmask, o)
    import cv2
    from scipy import ndimage as ndi
    if "p" not in _PAVE: _PAVE["p"], _PAVE["o"] = paving(img), strong_object(img)
    T = cut.T
    poly = np.array([(x * T, y * T) for x, y in o["poly"]], np.float32)
    M = 40
    x0, y0 = max(0, int(poly[:, 0].min()) - M), max(0, int(poly[:, 1].min()) - M)
    x1, y1 = min(img.shape[1], int(poly[:, 0].max()) + M + 1), min(img.shape[0], int(poly[:, 1].max()) + M + 1)
    P = np.zeros((y1 - y0, x1 - x0), np.uint8)
    cv2.fillPoly(P, [np.round(poly - (x0, y0)).astype(np.int32)], 1)
    P = P.astype(bool)
    pave, strong = _PAVE["p"][y0:y1, x0:x1], _PAVE["o"][y0:y1, x0:x1]
    gm = np.full(P.shape, cv2.GC_BGD, np.uint8)
    gm[P] = cv2.GC_PR_FGD
    gm[P & pave] = cv2.GC_PR_BGD
    gm[cv2.erode(P.astype(np.uint8), np.ones((5, 5), np.uint8)).astype(bool) & strong & ~pave] = cv2.GC_FGD
    gm[cut.holes_mask(o, P.shape, x0, y0)] = cv2.GC_BGD
    force = cut.poly_mask(o.get("force", ()), P.shape, x0, y0)
    gm[force] = cv2.GC_FGD
    bg, fg = np.zeros((1, 65), np.float64), np.zeros((1, 65), np.float64)
    cv2.grabCut(np.ascontiguousarray(img[y0:y1, x0:x1, ::-1]), gm, None, bg, fg, 6, cv2.GC_INIT_WITH_MASK)
    m = ((gm == cv2.GC_FGD) | (gm == cv2.GC_PR_FGD)) & P
    m = ndi.binary_opening(m, structure=np.ones((3, 3))) | force
    m = ndi.binary_closing(m, structure=np.ones((5, 5))) & P
    m |= force
    m = cut.fill_small_holes(m, o.get("fill", 600))
    m &= ~cut.holes_mask(o, P.shape, x0, y0)
    lab, n = ndi.label(m)
    if n:
        sizes = np.bincount(lab.ravel()); sizes[0] = 0
        m &= sizes[lab] >= 40
    return x0, y0, m


cut.piece_mask = piece_mask
ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
TILES = os.path.join(ROOT, "Assets", "Resources", "Sprites", "village", "tiles")
GROUND = os.path.join(TILES, "embermaw-caldera-ground-r%dc%d.png")
PAGES = os.path.join(TILES, "embermaw-caldera-occluders-%d.png")
JSON_OUT = os.path.join(ROOT, "Assets", "Resources", "Data", "maps", "embermaw-caldera-occluders.json")
TEXTURE = "Sprites/village/tiles/embermaw-caldera-occluders-"
REF = os.path.join(ROOT, "docs", "reference", "world-design", "aries-embermaw-caldera", "footprint")


def main():
    img = load_chunks(GROUND, 2, 3)
    pieces = cut.build_pieces(img)
    print("objects %d, pieces %d, occluder px %d" % (len(rows.OBJECTS), len(pieces), sum(int(p["mask"].sum()) for p in pieces)))
    os.makedirs(REF, exist_ok=True)
    o = os.path.join(REF, "embermaw-footprint-solids.jpg"); cut.solids_image(img, rows.GRID).save(o, quality=86); print(o)
    o = os.path.join(REF, "embermaw-footprint-occluders-preview.jpg"); cut.preview_image(img, pieces).save(o, quality=86); print(o)
    if "--preview" in sys.argv: return
    n = pack(pieces)
    pages = [np.zeros((PAGE, PAGE, 4), np.uint8) for _ in range(n)]
    for p in pieces:
        h, w = p["mask"].shape
        src = img[p["my"]:p["my"] + h, p["mx"]:p["mx"] + w]
        dst = pages[p["p"]][p["ay"]:p["ay"] + h, p["ax"]:p["ax"] + w]
        dst[..., :3] = src
        dst[..., 3] = cut.alpha_of(p["mask"])
    for f in os.listdir(TILES):   # drop stale pages of an earlier build
        if f.startswith("embermaw-caldera-occluders-") and f.endswith(".png") and int(f[len("embermaw-caldera-occluders-"):-4]) >= n:
            os.remove(os.path.join(TILES, f)); m = os.path.join(TILES, f + ".meta")
            if os.path.exists(m): os.remove(m)
    for i, pg in enumerate(pages):
        Image.fromarray(pg, "RGBA").save(PAGES % i, optimize=True); print(PAGES % i)
    data = dict(texture=TEXTURE, pages=n, tile=cut.T, pieces=[dict(p=p["p"], ax=p["ax"], ay=p["ay"], w=int(p["mask"].shape[1]), h=int(p["mask"].shape[0]),
                mx=p["mx"], my=p["my"], tx=p["x"], ty=p["top"], by=p["base"]) for p in sorted(pieces, key=lambda q: (q["base"], q["x"]))])
    json.dump(data, open(JSON_OUT, "w", encoding="utf-8"), separators=(",", ":")); print(JSON_OUT, len(data["pieces"]), "pieces,", n, "pages")


if __name__ == "__main__":
    main()
