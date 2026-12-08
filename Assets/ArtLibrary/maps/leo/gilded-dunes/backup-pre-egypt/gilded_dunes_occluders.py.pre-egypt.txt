"""Occluder pieces of Gilded Dunes (07/12/2026, docs/map-design-rules.md rule 11), from the hand OBJECTS of Tools/gilded_dunes_rows.py.

    python Tools/gilded_dunes_occluders.py             # atlas pages + JSON + preview images
    python Tools/gilded_dunes_occluders.py --preview   # previews only

User 07/12: "kiến trúc phải thực tế: đi vào chỗ có cột thì cột che hero, đi qua cột rồi thì hero hiện ra trước cột". Every object blocks only at its foot
(rows); its pixels are cut out of the installed ground into atlas pages Sprites/village/tiles/gilded-dunes-occluders-N.png + Data/maps/gilded-dunes-occluders.json
and drawn again over the ground, y-sorted at the object's base row by the shared runtime (PaintedMapOccluders.cs, GildedDunesMap.OccluderData): a hero
north of the base is drawn under the piece, south of it over it. The ground stays unchanged under the pieces, so nothing doubles.

Why not Tools/painted_map_occluders.py: its object mask is a colour histogram learned from the rows; on this desert the sand, the sandstone and the gold
ruins share one hue band, so it cut the obelisks / lion / sun wheel full of holes. Here each piece = the object's hand polygon refined by GrabCut
(mask "gc": only a +-14 px band round a tight polygon; "gcfull": inside a rough polygon seeded with the colour object pixels, ground between palm leaves /
ruin stones drops out, optional "holes" polygons minus "keep" polygons are forced to ground, "force" polygons to object), the polygon itself ("poly"), exact "force" parts + colour-cut "cloth" ("parts": banners) or the colour object mask of the rows ("obj"),
then closed, holes smaller than "fill" px filled (a lit rock face reads as sand), a 1 px soft edge. Re-check the polygons after any `install dunes`.
"""
import json
import os
import sys

import cv2
import numpy as np
from PIL import Image, ImageDraw
from scipy import ndimage as ndi

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from painted_map_footprints import load_chunks  # noqa: E402
from painted_map_occluders import pack, fill_small_holes, PAGE  # noqa: E402
import gilded_dunes_rows as rows  # noqa: E402

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
T = 64
TILES = os.path.join(ROOT, "Assets", "Resources", "Sprites", "village", "tiles")
GROUND = os.path.join(TILES, "gilded-dunes-ground-r%dc%d.png")
PAGES = os.path.join(TILES, "gilded-dunes-occluders-%d.png")
JSON_OUT = os.path.join(ROOT, "Assets", "Resources", "Data", "maps", "gilded-dunes-occluders.json")
TEXTURE = "Sprites/village/tiles/gilded-dunes-occluders-"
REF = os.path.join(ROOT, "docs", "reference", "world-design", "leo-solara-desert", "gilded-dunes", "footprint")
SORT_ABOVE_BASE = 0.35   # PaintedMapOccluders.KeyAboveBase: the sort line is 0.35 tile above the bottom of the base row


def colour_objects(img):
    """True = object pixel by colour (the inverse of the rows' sand / paving classifier, at full resolution)."""
    a = cv2.GaussianBlur(img.astype(np.float32), (0, 0), 1.2)
    hsv = cv2.cvtColor(a / 255.0, cv2.COLOR_RGB2HSV)
    return ~rows.floor(hsv[..., 0], hsv[..., 1], hsv[..., 2])


def poly_mask(polys, shape, x0, y0):
    M = np.zeros(shape, np.uint8)
    for poly in polys:
        cv2.fillPoly(M, [np.round(np.array([(x * T, y * T) for x, y in poly], np.float32) - (x0, y0)).astype(np.int32)], 1)
    return M.astype(bool)


def holes_mask(o, shape, x0, y0):
    """o["holes"] polygons minus o["keep"] polygons (the sun disk + its rays inside the ring's opening)."""
    return poly_mask(o.get("holes", ()), shape, x0, y0) & ~poly_mask(o.get("keep", ()), shape, x0, y0)


def piece_mask(img, objmask, o):
    """(x0, y0, mask) of one object in ground px."""
    poly = np.array([(x * T, y * T) for x, y in o["poly"]], np.float32)
    M = 40                     # window margin: enough sand / paving round the object for GrabCut's background model
    x0, y0 = max(0, int(poly[:, 0].min()) - M), max(0, int(poly[:, 1].min()) - M)
    x1, y1 = min(img.shape[1], int(poly[:, 0].max()) + M + 1), min(img.shape[0], int(poly[:, 1].max()) + M + 1)
    P = np.zeros((y1 - y0, x1 - x0), np.uint8)
    cv2.fillPoly(P, [np.round(poly - (x0, y0)).astype(np.int32)], 1)
    P = P.astype(bool)
    k = lambda n: np.ones((n, n), np.uint8)
    mode = o.get("mask", "gc")
    if mode == "poly":
        m = P
    elif mode == "parts":      # banners: poles / crossbar / pedestal as exact "force" polygons + the cloth by colour inside "cloth" (no sand in the tattered hem)
        m = objmask[y0:y1, x0:x1] & poly_mask(o.get("cloth", ()), P.shape, x0, y0)
        m = fill_small_holes(ndi.binary_closing(m, structure=np.ones((3, 3))), 4000) & poly_mask(o.get("cloth", ()), P.shape, x0, y0)
    elif mode == "obj":
        m = objmask[y0:y1, x0:x1] & P
        m = ndi.binary_closing(m, structure=np.ones((5, 5)))
    else:
        win = np.ascontiguousarray(img[y0:y1, x0:x1, ::-1])
        gm = np.full(P.shape, cv2.GC_BGD, np.uint8)
        grow = cv2.dilate(P.astype(np.uint8), k(29)).astype(bool)
        if mode == "gc":       # tight polygon: only a band of +-14 px round its edge is decided (absorbs a hand outline that sits a little off)
            sure = cv2.erode(P.astype(np.uint8), k(29)).astype(bool)
            gm[grow] = cv2.GC_PR_FGD; gm[sure] = cv2.GC_FGD
        else:                  # gcfull: rough polygon, everything inside is a candidate; colour-object pixels well inside it seed the foreground
            gm[P] = cv2.GC_PR_FGD
            gm[cv2.erode(P.astype(np.uint8), k(9)).astype(bool) & objmask[y0:y1, x0:x1]] = cv2.GC_FGD
            grow = P
        gm[holes_mask(o, P.shape, x0, y0)] = cv2.GC_BGD   # ground seen through the object (the paving inside the sun-wheel ring)
        bg, fg = np.zeros((1, 65), np.float64), np.zeros((1, 65), np.float64)
        cv2.grabCut(win, gm, None, bg, fg, 6, cv2.GC_INIT_WITH_MASK)
        m = ((gm == cv2.GC_FGD) | (gm == cv2.GC_PR_FGD)) & grow
        m = ndi.binary_closing(m, structure=np.ones((5, 5))) & grow
    m |= poly_mask(o.get("force", ()), P.shape, x0, y0)   # thin parts GrabCut drops (palm trunks: brown on the brown sand)
    m = fill_small_holes(m, o.get("fill", 600))
    m &= ~holes_mask(o, P.shape, x0, y0)
    lab, n = ndi.label(m)
    if n:
        sizes = np.bincount(lab.ravel()); sizes[0] = 0
        m &= sizes[lab] >= 40
    return x0, y0, m


def build_pieces(img):
    objmask = colour_objects(img)
    out = []
    for i, o in enumerate(rows.OBJECTS):
        x0, y0, m = piece_mask(img, objmask, o)
        ys, xs = np.nonzero(m)
        if len(ys) == 0:
            print("WARNING empty piece", o["name"]); continue
        my0, my1, mx0, mx1 = ys.min(), ys.max() + 1, xs.min(), xs.max() + 1
        tx = int(min(x for x, _ in o["poly"])); ty = int(min(y for _, y in o["poly"]))
        out.append(dict(name=o["name"], x=tx, top=ty, base=o["base"], mx=int(x0 + mx0), my=int(y0 + my0), mask=m[my0:my1, mx0:mx1]))
    return out


def alpha_of(mask):
    """255 inside, 150 on the outermost pixel ring (soft 1 px edge against the identical ground below)."""
    inner = ndi.binary_erosion(mask)
    a = np.zeros(mask.shape, np.uint8); a[mask] = 150; a[inner] = 255
    return a


def solids_image(img, g, scale=2):
    """Collision of the final rows over the painting: red = solid, magenta = an object's foot, green = an object's walkable height."""
    foot, high = set(), set()
    for o in rows.OBJECTS:
        for x0, y0, x1, y1 in o["foot"]: foot |= {(x, y) for y in range(y0, y1 + 1) for x in range(x0, x1 + 1)}
        for x0, y0, x1, y1 in o["open"]: high |= {(x, y) for y in range(y0, y1 + 1) for x in range(x0, x1 + 1)}
    im = Image.fromarray(img).convert("RGBA"); ov = Image.new("RGBA", im.size, (0, 0, 0, 0)); d = ImageDraw.Draw(ov)
    for y, r in enumerate(g):
        for x, ch in enumerate(r):
            c = None
            if ch == "T": c = (255, 0, 255, 120) if (x, y) in foot else (255, 0, 0, 80)
            elif (x, y) in high: c = (0, 255, 90, 100)
            if c: d.rectangle((x * T, y * T, x * T + T - 1, y * T + T - 1), fill=c)
    out = Image.alpha_composite(im, ov).convert("RGB")
    return out.resize((out.width // scale, out.height // scale), Image.LANCZOS)


def preview_image(img, pieces, scale=2):
    """Ground dimmed, the pieces at full colour, a cyan line on each piece's sort line."""
    prev = (img * 0.4).astype(np.uint8)
    for p in pieces:
        h, w = p["mask"].shape; sl = (slice(p["my"], p["my"] + h), slice(p["mx"], p["mx"] + w))
        prev[sl][p["mask"]] = img[sl][p["mask"]]
    pv = Image.fromarray(prev); d = ImageDraw.Draw(pv)
    for p in pieces:
        yy = int((p["base"] + 1 - SORT_ABOVE_BASE) * T)
        d.line((p["mx"], yy, p["mx"] + p["mask"].shape[1], yy), fill=(0, 255, 255), width=4)
    return pv.resize((pv.width // scale, pv.height // scale), Image.LANCZOS)


def main():
    img = load_chunks(GROUND, 2, 3)
    pieces = build_pieces(img)
    print("objects %d, pieces %d, occluder px %d" % (len(rows.OBJECTS), len(pieces), sum(int(p["mask"].sum()) for p in pieces)))
    os.makedirs(REF, exist_ok=True)
    o = os.path.join(REF, "gilded-dunes-footprint-solids.jpg"); solids_image(img, rows.GRID).save(o, quality=86); print(o)
    o = os.path.join(REF, "gilded-dunes-footprint-occluders-preview.jpg"); preview_image(img, pieces).save(o, quality=86); print(o)
    if "--preview" in sys.argv: return
    n = pack(pieces)
    pages = [np.zeros((PAGE, PAGE, 4), np.uint8) for _ in range(n)]
    for p in pieces:
        h, w = p["mask"].shape
        src = img[p["my"]:p["my"] + h, p["mx"]:p["mx"] + w]
        dst = pages[p["p"]][p["ay"]:p["ay"] + h, p["ax"]:p["ax"] + w]
        dst[..., :3] = src                      # colour bleed: transparent pixels keep the ground colour for bilinear filtering
        dst[..., 3] = alpha_of(p["mask"])
    for i, pg in enumerate(pages):
        Image.fromarray(pg, "RGBA").save(PAGES % i, optimize=True); print(PAGES % i)
    data = dict(texture=TEXTURE, pages=n, tile=T, pieces=[dict(p=p["p"], ax=p["ax"], ay=p["ay"], w=int(p["mask"].shape[1]), h=int(p["mask"].shape[0]),
                mx=p["mx"], my=p["my"], tx=p["x"], ty=p["top"], by=p["base"]) for p in sorted(pieces, key=lambda q: (q["base"], q["x"]))])
    json.dump(data, open(JSON_OUT, "w", encoding="utf-8"), separators=(",", ":")); print(JSON_OUT, len(data["pieces"]), "pieces,", n, "pages")


if __name__ == "__main__":
    main()
