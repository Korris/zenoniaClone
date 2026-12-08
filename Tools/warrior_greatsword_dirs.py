"""Warrior greatsword, phase 2 (08/12/2026): ChatGPT inputs + cell readers for every direction (Dir8 0..7).

One ChatGPT picture per (direction, part), sources in Assets/ArtLibrary/classes/warrior/greatsword/src/d<d>/:
  idle.png   1 figure  = idle body cell CROP x4 (headless, weaponless, both fists on the hilt, blue #0000FF blade line)
  walk.png   4 x 2     = walk F1-F4 / F5-F8 (CROP x2, padded to 3:2), same legs as the approved walk, fists on the hilt + blue line
  atk12.png  4 x 2     = row 1 hit 1 keys, row 2 hit 2 keys (ATK_CROP x1, padded to 3:2), blue line = blade direction
  atk34.png  4 x 2     = row 1 hit 3, row 2 hit 4
The headless bodies are edits of the approved V6.2 trickster-baked bodies, so the shared heads (neck anchors) + collar keep working.

usage:
  python Tools/warrior_greatsword_dirs.py prep RES D OUTDIR    write the ChatGPT inputs (+ V6.2 guide template) of direction D
  python Tools/warrior_greatsword_dirs.py measure RES D        per figure: collar / sole offset vs the approved body (px, game cell)
"""
import os, sys
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import numpy as np
from PIL import Image, ImageDraw
import warrior_greatsword_build as B

CW, CH = B.CW, B.CH
SRC = B.SRC
V62_ROWS = [113, 228, 257, 279, 329, 382, 430, 437, 497]  # hair top, eye, chin, shoulder, waist, crotch, knee, shoe top, sole
DIR_NAMES = ["down", "down-right", "right", "up-right", "up", "up-left", "left", "down-left"]

# layout: (crop, cols, rows, scale); grids padded at the bottom to a 3:2 picture (ChatGPT 1536 x 1024)
LAYOUT = {
    "idle": ((53, 210, 353, 510), 1, 1, 4),  # square: ChatGPT answers 1:1
    "walk": (B.CROP, 4, 2, 2),
    "atk": (B.ATK_CROP, 4, 2, 1),
}


def src_path(d, part):
    return os.path.join(SRC, "d%d" % d, part + ".png")


def grid_size(kind):
    crop, cols, rows, k = LAYOUT[kind]
    w, h = (crop[2] - crop[0]) * k, (crop[3] - crop[1]) * k
    W, H = w * cols, h * rows
    if kind != "idle":
        H = max(H, int(round(W / 1.5)))
    return w, h, W, H


def make_grid(cells, kind, lines=False):
    """cells -> ChatGPT input on #00FF00 (or, lines=True, the V6.2 guide template of the same layout: white, boxes + body lines)."""
    crop, cols, rows, k = LAYOUT[kind]
    w, h, W, H = grid_size(kind)
    g = Image.new("RGB", (W, H), (255, 255, 255) if lines else (0, 255, 0))
    dr = ImageDraw.Draw(g)
    for i in range(cols * rows):
        x0, y0 = (i % cols) * w, (i // cols) * h
        if lines:
            dr.rectangle((x0 + 1, y0 + 1, x0 + w - 2, y0 + h - 2), outline=(160, 160, 160))
            for r, col in zip(V62_ROWS, B_COLORS):
                y = y0 + (r - crop[1]) * k
                if y0 <= y < y0 + h:
                    dr.line((x0, y, x0 + w, y), fill=col, width=2)
            continue
        c = cells[i] if i < len(cells) else None
        if c is None:
            continue
        im = Image.fromarray(c[crop[1]:crop[3], crop[0]:crop[2]]).resize((w, h), Image.NEAREST)
        g.paste(im, (x0, y0), im)
    return g


B_COLORS = [(255, 0, 0), (255, 140, 0), (200, 0, 200), (0, 120, 255), (0, 170, 0), (0, 160, 160), (120, 80, 0), (150, 75, 0), (0, 0, 0)]


def read_grid(path, kind):
    """ChatGPT picture (any size, same framing as make_grid) -> list of RGBA game cells (row-major)."""
    crop, cols, rows, k = LAYOUT[kind]
    w, h, W, H = grid_size(kind)
    im = Image.open(path).convert("RGB").resize((W, H), Image.LANCZOS)
    cw, ch = crop[2] - crop[0], crop[3] - crop[1]
    if kind in ("atk", "walk"):
        if k != 1:
            im = im.resize((W // k, H // k), Image.LANCZOS)
        return read_atk(np.array(im), crop, cols, rows, w // k)
    out = []
    for i in range(cols * rows):
        x0, y0 = (i % cols) * w, (i // cols) * h
        q = np.array(im.crop((x0, y0, x0 + w, y0 + h)).resize((cw, ch), Image.LANCZOS))
        cell = np.zeros((CH, CW, 4), np.uint8)
        cell[crop[1]:crop[3], crop[0]:crop[2]] = B.key_green(q)
        out.append(cell)
    return out


def read_atk(a, crop, cols, rows, w):
    """Attack + walk grids (at game scale): ChatGPT spreads the 2 rows over the whole 3:2 canvas (ignores the bottom padding), so split the rows at the widest
    empty band near the middle and put each figure's sole on the cell sole row (attack keys are re-soled on the idle sole anyway)."""
    rgba = B.key_green(a)
    body = (rgba[..., 3] > 128) & ~B.blue_line(rgba)
    H = a.shape[0]
    filled = body.any(1)
    # filled row segments (gaps < 10 rows merged); the two tallest are the two figure rows, split in the gap between them
    segs, y = [], 0
    while y < H:
        if filled[y]:
            y0 = y
            while y < H and (filled[y] or filled[y:y + 10].any()):
                y += 1
            segs.append((y0, y))
        y += 1
    top2 = sorted(sorted(segs, key=lambda s_: s_[1] - s_[0])[-2:])
    split = (top2[0][1] + top2[1][0]) // 2 if len(top2) == 2 else H // 2
    out = []
    for r, (y0, y1) in enumerate(((0, split), (split, H))):
        for c in range(cols):
            x0 = c * w
            sub = rgba[y0:y1, x0:x0 + w]
            rows_ = np.nonzero(body[y0:y1, x0:x0 + w].any(1))[0]
            cell = np.zeros((CH, CW, 4), np.uint8)
            if not len(rows_):
                out.append(cell)
                continue
            dy = 497 - int(rows_.max())  # sub row s -> cell row s + dy
            for s in range(sub.shape[0]):
                t = s + dy
                if 0 <= t < CH:
                    cell[t, crop[0]:crop[0] + min(w, CW - crop[0])] = sub[s, :min(w, CW - crop[0])]
            out.append(cell)
    return out


def base_cells(res, d):
    _, bs = B.base_paths(res)
    idle = B.png(os.path.join(bs, "idle.png"))[d * CH:(d + 1) * CH]
    walk = B.png(os.path.join(bs, "walk.png"))[d * CH:(d + 1) * CH]
    return idle, [walk[:, f * CW:(f + 1) * CW] for f in range(8)]


def prep(res, d, out):
    os.makedirs(out, exist_ok=True)
    idle, walk = base_cells(res, d)
    make_grid([idle], "idle").save(os.path.join(out, "d%d-idle-in.png" % d))
    make_grid(walk, "walk").save(os.path.join(out, "d%d-walk-in.png" % d))
    make_grid([idle] * 8, "atk").save(os.path.join(out, "d%d-atk-in.png" % d))
    for kind in LAYOUT:
        make_grid([], kind, lines=True).save(os.path.join(out, "guide-%s.png" % kind))
    print(out)


def sole_row(cell):
    m = B.blue_line(cell)
    rows = np.nonzero(((cell[..., 3] > 128) & ~m).any(1))[0]
    return int(rows.max()) if len(rows) else -1


def measure(res, d):
    """Raw deviation of each new figure before fitting: collar band shift + sole row vs the approved body (rule 11: > 4 px -> redraw)."""
    idle, walk = base_cells(res, d)
    rep = []
    for part, kind, refs in (("idle", "idle", [idle]), ("walk", "walk", walk), ("atk12", "atk", [idle] * 8), ("atk34", "atk", [idle] * 8)):
        p = src_path(d, part)
        if not os.path.exists(p):
            continue
        for i, c in enumerate(read_grid(p, kind)):
            ref = refs[i]
            if part == "walk":
                c = B.norm_height(c, ref)
                c, (cdx, cdy) = B.coarse_align(c, ref)
            dxa, dya, iou = B.best_shift(c, ref, (262, 300), rng=10)
            sole = sole_row(c) - sole_row(ref)
            bad = (part in ("idle", "walk") and (abs(dya) > 4 or abs(sole) > 4)) or (part.startswith("atk") and abs(sole) > 4)
            rep.append((part, i, dxa, dya, round(iou, 2), sole, "REDRAW" if bad else "ok"))
    for r in rep:
        print(r)
    return rep


if __name__ == "__main__":
    cmd = sys.argv[1]
    if cmd == "prep":
        prep(sys.argv[2], int(sys.argv[3]), sys.argv[4])
    elif cmd == "measure":
        measure(sys.argv[2], int(sys.argv[3]))
