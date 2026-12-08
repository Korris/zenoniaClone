"""Occluder overlays for maps painted as ONE picture (04/12/2026, docs/map-design-rules.md rule 11).

    python Tools/painted_map_occluders.py aurelith            # build atlas pages + JSON + preview images
    python Tools/painted_map_occluders.py aurelith --preview  # previews only

Rows module (e.g. Tools/aurelith_capital_rows.py) gives the rows BEFORE footprint collision (grid()) and the opened runs (RUNS: x, top, base, opened)
from Tools/painted_map_footprints.py. For every opened run the object's pixels are cut out of the installed ground (same pixels, transparent
elsewhere) and packed into atlas pages; the game draws each piece over the ground y-sorted at the run's BASE (PaintedMapOccluders.cs), so a hero
north of the base walks under it and a hero south of it is drawn over it. The ground stays unchanged under the pieces, so nothing doubles.

Object mask: a colour histogram learned from the map itself (pixels of open tiles far from any solid tile = ground, of solid tiles = objects),
closed so grout lines stay ground, opened to drop specks. A piece = the object components inside its column window (the run column +-half a
tile, up to 3 tiles above the run top for lamps / trees, 1 for big blocks, never into another object's solid tile) that touch the run tiles.
"""
import json
import os
import sys

import numpy as np
from PIL import Image, ImageDraw
from scipy import ndimage as ndi

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from painted_map_footprints import load_chunks, object_mask, post_base  # noqa: E402

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
T = 64                                            # px per tile in the ground pieces
PAGE = 2048
PAD = 2

MAPS = {
    "aurelith": dict(
        rows_module="aurelith_capital_rows", chunks=(4, 4),
        ground=os.path.join(ROOT, "Assets", "Resources", "Sprites", "village", "tiles", "aurelith-capital-ground-r%dc%d.png"),
        pages=os.path.join(ROOT, "Assets", "Resources", "Sprites", "village", "tiles", "aurelith-capital-occluders-%d.png"),
        json=os.path.join(ROOT, "Assets", "Resources", "Data", "maps", "aurelith-capital-occluders.json"),
        texture="Sprites/village/tiles/aurelith-capital-occluders-",
        ref=os.path.join(ROOT, "docs", "reference", "world-design", "aurelith-capital"),
        prefix="aurelith-footprint"),
    # Clockwork Outskirts (05/12/2026): trees and the plaza pillars (Tools/clockwork_outskirts_rows.py footprint_grid)
    "clockwork": dict(
        rows_module="clockwork_outskirts_rows", chunks=(2, 3),
        ground=os.path.join(ROOT, "Assets", "Resources", "Sprites", "village", "tiles", "clockwork-outskirts-ground-r%dc%d.png"),
        pages=os.path.join(ROOT, "Assets", "Resources", "Sprites", "village", "tiles", "clockwork-outskirts-occluders-%d.png"),
        json=os.path.join(ROOT, "Assets", "Resources", "Data", "maps", "clockwork-outskirts-occluders.json"),
        texture="Sprites/village/tiles/clockwork-outskirts-occluders-",
        ref=os.path.join(ROOT, "docs", "reference", "world-design", "clockwork-outskirts"),
        prefix="clockwork-footprint"),
    # Galecrest Frontier (05/12/2026): trees and the west gate posts (Tools/galecrest_frontier_rows.py footprint_grid)
    "galecrest": dict(
        rows_module="galecrest_frontier_rows", chunks=(2, 3),
        ground=os.path.join(ROOT, "Assets", "Resources", "Sprites", "village", "tiles", "galecrest-frontier-ground-r%dc%d.png"),
        pages=os.path.join(ROOT, "Assets", "Resources", "Sprites", "village", "tiles", "galecrest-frontier-occluders-%d.png"),
        json=os.path.join(ROOT, "Assets", "Resources", "Data", "maps", "galecrest-frontier-occluders.json"),
        texture="Sprites/village/tiles/galecrest-frontier-occluders-",
        ref=os.path.join(ROOT, "docs", "reference", "world-design", "galecrest-frontier"),
        prefix="galecrest-footprint"),
    # Solara Oasis: since V2 (07/12/2026) hand objects + GrabCut in Tools/solara_oasis_occluders.py (the V1 entry: Assets/ArtLibrary/maps/leo/solara-oasis/v1-backup/)
}


def hand_pieces(shape, hand):
    """Optional rows-module HAND_PIECES [(name, by, polygon in ground px)]: pieces drawn by hand (bridge near railings, map rule 12), returned as
    piece dicts like pieces_for() plus their union mask (they win over run pieces: the pixels are taken out of those)."""
    union = np.zeros(shape, bool); out = []
    for name, by, poly in hand:
        xs = [q[0] for q in poly]; ys = [q[1] for q in poly]
        x0, y0, x1, y1 = max(0, min(xs)), max(0, min(ys)), min(shape[1], max(xs) + 1), min(shape[0], max(ys) + 1)
        m = Image.new("L", (x1 - x0, y1 - y0), 0)
        ImageDraw.Draw(m).polygon([(qx - x0, qy - y0) for qx, qy in poly], fill=255)
        m = np.asarray(m) > 127
        union[y0:y1, x0:x1] |= m
        out.append(dict(run=-1, x=x0 // T, top=y0 // T, base=int(by), mx=int(x0), my=int(y0), mask=m))
    return out, union


def load_ground(cfg):
    rows, cols = cfg["chunks"]
    return load_chunks(cfg["ground"], rows, cols)


def fill_small_holes(m, max_px=900):
    """Fills the specks of pale wall / white stone inside an object (read as ground colour), not real openings it encloses (the ring of the Libra
    statue: the paving seen through it is ground behind the statue, the hero must show there)."""
    holes = ndi.binary_fill_holes(m) & ~m
    lab, n = ndi.label(holes)
    if n == 0: return m
    sizes = np.bincount(lab.ravel()); sizes[0] = max_px + 1
    return m | (sizes[lab] <= max_px)


def pieces_for(cfg, img, old, runs, obj, posts=()):
    H, W = len(old), len(old[0])
    owner = np.full(obj.shape, -1, np.int32); owner_pri = np.full(obj.shape, -1, np.int32)
    out = []
    for i, (x, y0, y1, k) in enumerate(runs):
        L = y1 - y0 + 1
        ext = 0
        while ext < (3 if L <= 3 else 1) and y0 - ext - 1 >= 0 and old[y0 - ext - 1][x] == "p": ext += 1
        small = L <= 3
        side = T // 2 if small else T
        wx0, wx1 = max(0, x * T - side), min(W * T, (x + 1) * T + side)
        wy0, wy1 = (y0 - ext) * T, (y1 + 1) * T
        win = obj[wy0:wy1, wx0:wx1].copy()
        # allowed area: the own column whole; neighbour columns: lamps / trees anywhere in the window (head / canopy overhang),
        # big blocks only inside solid tiles of the run's rows (never another object standing in the street above)
        allowed = np.zeros_like(win)
        for ty in range(y0 - ext, y1 + 1):
            for tx in range((wx0 // T), (wx1 - 1) // T + 1):
                if tx == x or small or (ty >= y0 and old[ty][tx] != "p"):
                    allowed[(ty - y0 + ext) * T:(ty - y0 + ext + 1) * T, max(0, tx * T - wx0):min(wx1, (tx + 1) * T) - wx0] = True
        if small:   # lamp light pools / pale curbs on the open paving round a lamp head or canopy are ground, not object
            pale = np.zeros_like(win)
            for ty in range(y0 - ext, y1 + 1):
                for tx in range((wx0 // T), (wx1 - 1) // T + 1):
                    if old[ty][tx] == "p": pale[(ty - y0 + ext) * T:(ty - y0 + ext + 1) * T, max(0, tx * T - wx0):min(wx1, (tx + 1) * T) - wx0] = True
            rgb = img[wy0:wy1, wx0:wx1].astype(np.float32)
            mx = rgb.max(-1); sat = (mx - rgb.min(-1)) / np.maximum(mx, 1)
            win &= ~(pale & (sat < 0.22) & (mx > 175))
        win &= allowed
        lab, n = ndi.label(win, structure=np.ones((3, 3)))
        core = np.zeros_like(win); core[ext * T:, x * T - wx0:(x + 1) * T - wx0] = True
        hit = np.bincount(lab[core & win], minlength=n + 1); hit[0] = 0
        keep = win & (hit[lab] >= 30)
        # pale walls / white stone inside an object read as "ground" colour: close + fill the holes so the hero never shows through a wall
        keep = fill_small_holes(ndi.binary_closing(keep, structure=np.ones((7, 7)))) & allowed
        ys, xs = np.nonzero(keep)
        if len(ys) == 0: continue
        gy, gx = ys + wy0, xs + wx0
        pri = np.where(gx // T == x, 1000000 + y1, y1)   # own column wins, then the southern base (drawn in front)
        better = pri > owner_pri[gy, gx]
        owner[gy[better], gx[better]] = i; owner_pri[gy[better], gx[better]] = pri[better]
    # lamp posts (template boxes): the lamp's own pixels, over any run that claimed them, sorted at the lamp base
    runs = list(runs)
    for box in posts:
        _, px, py, pw, ph = box
        bx, by = post_base(box)
        x0, y0, x1, y1 = max(0, px - 6), max(0, py - 6), min(obj.shape[1], px + pw + 6), min(obj.shape[0], py + ph + 2)
        win = obj[y0:y1, x0:x1].copy()
        rgb = img[y0:y1, x0:x1].astype(np.float32)
        mx = rgb.max(-1); sat = (mx - rgb.min(-1)) / np.maximum(mx, 1)
        win &= ~((sat < 0.22) & (mx > 175))                    # light pool / pale paving round the lantern
        lab, n = ndi.label(win, structure=np.ones((3, 3)))
        if n == 0: continue
        sizes = np.bincount(lab.ravel()); sizes[0] = 0
        keep = sizes[lab] >= max(40, int(sizes.max() * 0.08))
        keep = fill_small_holes(ndi.binary_closing(keep, structure=np.ones((5, 5))))
        ys, xs = np.nonzero(keep)
        if len(ys) == 0: continue
        i = len(runs); runs.append((bx, by - 3, by, 0))
        gy, gx = ys + y0, xs + x0
        owner[gy, gx] = i; owner_pri[gy, gx] = 9000000
    # collect per run (bounding box of owned pixels)
    idx = np.nonzero(owner >= 0)
    order = np.argsort(owner[idx], kind="stable")
    oy, ox, ov = idx[0][order], idx[1][order], owner[idx][order]
    bounds = np.flatnonzero(np.diff(ov)) + 1
    for seg_y, seg_x in zip(np.split(oy, bounds), np.split(ox, bounds)):
        i = int(owner[seg_y[0], seg_x[0]])
        x, y0, y1, k = runs[i]
        my0, my1, mx0, mx1 = seg_y.min(), seg_y.max() + 1, seg_x.min(), seg_x.max() + 1
        m = np.zeros((my1 - my0, mx1 - mx0), bool); m[seg_y - my0, seg_x - mx0] = True
        out.append(dict(run=i, x=x, top=y0, base=y1, mx=int(mx0), my=int(my0), mask=m))
    return out


def pack(pieces):
    """Shelf packing into PAGE x PAGE pages (tallest first), PAD px apart."""
    pieces.sort(key=lambda p: -p["mask"].shape[0])
    page, cx, cy, shelf = 0, PAD, PAD, 0
    for p in pieces:
        h, w = p["mask"].shape
        if cx + w + PAD > PAGE: cx, cy, shelf = PAD, cy + shelf + PAD, 0
        if cy + h + PAD > PAGE: page, cx, cy, shelf = page + 1, PAD, PAD, 0
        p["p"], p["ax"], p["ay"] = page, cx, cy
        cx += w + PAD; shelf = max(shelf, h)
    return page + 1


def solids_image(img, g, opened, scale=2):
    im = Image.fromarray(img).convert("RGBA"); ov = Image.new("RGBA", im.size, (0, 0, 0, 0)); d = ImageDraw.Draw(ov)
    for y, r in enumerate(g):
        for x, ch in enumerate(r):
            c = {"T": (255, 0, 0, 95), "H": (255, 0, 0, 95), "w": (0, 60, 255, 95)}.get(ch)
            if (x, y) in opened: c = (0, 255, 90, 110)
            if c: d.rectangle((x * T, y * T, x * T + T - 1, y * T + T - 1), fill=c)
    out = Image.alpha_composite(im, ov).convert("RGB")
    return out.resize((out.width // scale, out.height // scale), Image.LANCZOS)


def main():
    key = sys.argv[1] if len(sys.argv) > 1 else "aurelith"
    cfg = MAPS[key]
    import importlib
    rm = importlib.import_module(cfg["rows_module"])
    old, new, runs = rm.grid(), rm.GRID, rm.RUNS
    img = load_ground(cfg)
    opened = {(x, y) for y, r in enumerate(new) for x, ch in enumerate(r) if ch == "p" and old[y][x] != "p"}
    os.makedirs(cfg["ref"], exist_ok=True)
    o = os.path.join(cfg["ref"], cfg["prefix"] + "-solids-before.jpg"); solids_image(img, old, set()).save(o, quality=86); print(o)
    o = os.path.join(cfg["ref"], cfg["prefix"] + "-solids-after.jpg"); solids_image(img, new, opened).save(o, quality=86); print(o)
    obj = object_mask(img, old)
    pieces = pieces_for(cfg, img, old, runs, obj, getattr(rm, "POSTS", ()))
    hand = getattr(rm, "HAND_PIECES", ())   # maps without it: unchanged behaviour
    if hand:
        hp, union = hand_pieces(obj.shape, hand)
        kept = []
        for p in pieces:
            h, w = p["mask"].shape
            p["mask"] = p["mask"] & ~union[p["my"]:p["my"] + h, p["mx"]:p["mx"] + w]
            if p["mask"].sum() >= 30: kept.append(p)
        pieces = kept + hp
    print("runs %d, pieces %d, occluder px %d" % (len(runs), len(pieces), sum(int(p["mask"].sum()) for p in pieces)))
    # preview: ground dimmed, occluders at full colour with an outline tint per base row
    prev = (img * 0.45).astype(np.uint8)
    for p in pieces:
        h, w = p["mask"].shape; sl = (slice(p["my"], p["my"] + h), slice(p["mx"], p["mx"] + w))
        prev[sl][p["mask"]] = img[sl][p["mask"]]
    pv = Image.fromarray(prev); d = ImageDraw.Draw(pv)
    for x, y0, y1, k in runs: d.line((x * T + 4, (y1 + 1) * T - 3, x * T + T - 4, (y1 + 1) * T - 3), fill=(0, 255, 255), width=5)
    o = os.path.join(cfg["ref"], cfg["prefix"] + "-occluders-preview.jpg"); pv.resize((pv.width // 2, pv.height // 2), Image.LANCZOS).save(o, quality=86); print(o)
    if "--preview" in sys.argv: return
    n = pack(pieces)
    pages = [np.zeros((PAGE, PAGE, 4), np.uint8) for _ in range(n)]
    for p in pieces:
        h, w = p["mask"].shape
        src = img[p["my"]:p["my"] + h, p["mx"]:p["mx"] + w]
        dst = pages[p["p"]][p["ay"]:p["ay"] + h, p["ax"]:p["ax"] + w]
        dst[..., :3][p["mask"]] = src[p["mask"]]; dst[..., 3][p["mask"]] = 255
        # colour bleed for bilinear filtering: transparent pixels of the piece rect take the ground colour (alpha stays 0)
        dst[..., :3][~p["mask"]] = src[~p["mask"]]
    for i, pg in enumerate(pages):
        Image.fromarray(pg, "RGBA").save(cfg["pages"] % i, optimize=True); print(cfg["pages"] % i)
    data = dict(texture=cfg["texture"], pages=n, tile=T, pieces=[dict(p=p["p"], ax=p["ax"], ay=p["ay"], w=int(p["mask"].shape[1]), h=int(p["mask"].shape[0]),
                mx=p["mx"], my=p["my"], tx=p["x"], ty=p["top"], by=p["base"]) for p in sorted(pieces, key=lambda q: (q["base"], q["x"]))])
    os.makedirs(os.path.dirname(cfg["json"]), exist_ok=True)
    json.dump(data, open(cfg["json"], "w", encoding="utf-8"), separators=(",", ":")); print(cfg["json"], len(data["pieces"]), "pieces,", n, "pages")


if __name__ == "__main__":
    main()
