"""Cut the ChatGPT art of the Create Character camp screen into game files.

Spec (ChatGPT, account 이은창, chat https://chatgpt.com/c/6b27988a-a0e0-83ee-99a0-c1869cefa132):
docs/reference/character-camp/create-character-asset-spec-chatgpt.txt (17 assets, grids, key colours, pivots, FPS).

Raw downloads live in Assets/ArtLibrary/character-camp/<asset>-raw-v<N>.png (the newest version is used).
Outputs:
  Assets/Resources/Sprites/character-camp/      beach, hero-<class>, hearth, flame, crab   (scene layers)
  Assets/Resources/Sprites/ui/character-camp/   arrow, journal, class-art-<class>, title, btn-back, btn-dice, name-field, btn-create
  plans/reports/character-camp/check-<asset>.png   every frame on a dark and a light background (look at it before using the art)

How a key is removed: alpha from how far a pixel leans to the key colour (green: g - max(r, b); magenta: min(r, b) - g), then the key
tint is pulled out of half-covered edge pixels (despill), then specks not touching the main shape are dropped.
Sheets: each cell is keyed, its ground point measured (bottom row of the shape, x = middle of the lowest 12 % of the shape) and every frame
is moved so the ground points coincide (ChatGPT frames drift a few px); the output cells are equal, ground at 10 % from the bottom (pivot 0.5, 0.1).

Usage:  python Tools/build-character-camp-art.py [asset ...]     (no argument = every asset that has a raw file)
"""
import json
import re
import sys
from pathlib import Path

import numpy as np
from PIL import Image

ROOT = Path(__file__).resolve().parents[1]
RAW = ROOT / "Assets/ArtLibrary/character-camp"
SCENE = ROOT / "Assets/Resources/Sprites/character-camp"
UI = ROOT / "Assets/Resources/Sprites/ui/character-camp"
CHECK = ROOT / "plans/reports/character-camp"

GREEN, MAGENTA = "green", "magenta"

# asset -> (kind, key, cols, rows, frames, output dir, output name). kind: opaque | sheet | single | cells |
# cellsfull (cells kept at their full cell size: the six class emblems share one scale on the journal) | full (keyed, NOT trimmed: the journal keeps ChatGPT's 768 x 1024 frame so its UI zone coordinates stay valid)
ASSETS = {
    "cc01-beach": ("opaque", None, 1, 1, 1, SCENE, "beach"),
    "cc02-cleric": ("sheet", MAGENTA, 4, 3, 12, SCENE, "hero-cleric"),
    "cc03-warrior": ("sheet", GREEN, 4, 2, 8, SCENE, "hero-warrior"),
    "cc04-battlemage": ("sheet", GREEN, 4, 3, 12, SCENE, "hero-battlemage"),
    "cc05-mechanic": ("sheet", GREEN, 4, 2, 8, SCENE, "hero-mechanic"),
    "cc06-assassin": ("sheet", GREEN, 4, 2, 8, SCENE, "hero-assassin"),
    "cc07-archer": ("sheet", MAGENTA, 4, 3, 12, SCENE, "hero-archer"),
    "cc08-arrow": ("single", MAGENTA, 1, 1, 1, UI, "arrow"),
    "cc09-hearth": ("sheet", GREEN, 1, 1, 1, SCENE, "hearth"),
    "cc10-flame": ("sheet", GREEN, 4, 3, 12, SCENE, "flame"),
    "cc11-crab": ("sheet", GREEN, 4, 2, 8, SCENE, "crab"),
    "cc12-journal": ("full", MAGENTA, 1, 1, 1, UI, "journal"),
    "cc13-class-art": ("cellsfull", MAGENTA, 3, 2, 6, UI, "class-art"),
    "cc13b-class-art-battlemage": ("cellsfull", GREEN, 1, 1, 1, UI, "class-art-battlemage"),  # redrawn on green: the magenta key ate its purple
    "cc14-title": ("full", MAGENTA, 1, 1, 1, UI, "title"),
    "cc15-buttons": ("cells", MAGENTA, 2, 1, 2, UI, "btn"),
    "cc16-name-field": ("full", MAGENTA, 1, 1, 1, UI, "name-field"),
    "cc17-create-button": ("full", MAGENTA, 1, 1, 1, UI, "btn-create"),
    "cc18-flower-strip": ("single", MAGENTA, 1, 1, 1, UI, "flower-strip"),  # extra: ChatGPT split these two out of the journal
    "cc19-name-frame": ("full", MAGENTA, 1, 1, 1, UI, "name-frame"),
    # Select Character screen (spec docs/reference/character-camp/select-character-asset-spec-chatgpt.txt, ChatGPT's SC_* list; prefix select-)
    "sc01-beach": ("opaque", None, 1, 1, 1, SCENE, "select-beach"),
    "sc02-beach-props": ("cellsfull", MAGENTA, 3, 1, 3, SCENE, "select-props"),
    "sc03-hero-warrior": ("cellsfull", GREEN, 1, 1, 1, SCENE, "select-hero-warrior"),  # one 960 x 1280 cell per class, kept whole: feet at (480, 1216),
    "sc03-hero-battlemage": ("cellsfull", GREEN, 1, 1, 1, SCENE, "select-hero-battlemage"),  # portrait crop (160, 48, 640, 640) from its top-left
    "sc03-hero-assassin": ("cellsfull", GREEN, 1, 1, 1, SCENE, "select-hero-assassin"),
    "sc04-hero-archer": ("cellsfull", MAGENTA, 1, 1, 1, SCENE, "select-hero-archer"),
    "sc04-hero-cleric": ("cellsfull", MAGENTA, 1, 1, 1, SCENE, "select-hero-cleric"),
    "sc04-hero-mechanic": ("cellsfull", MAGENTA, 1, 1, 1, SCENE, "select-hero-mechanic"),
    "sc05-nameplate": ("full", MAGENTA, 1, 1, 1, UI, "select-nameplate"),
    "sc06-cards": ("cellsfull", MAGENTA, 3, 1, 3, UI, "select-card"),
    "sc07-ui-icons": ("cellsfull", MAGENTA, 4, 2, 8, UI, "select-icon"),
    "sc08-hero-ring": ("full", MAGENTA, 1, 1, 1, UI, "select-ring"),
}

# Names of the cells of the "cells" assets, in ChatGPT's order (left to right, top row first). Set after looking at the raw art.
CELL_NAMES = {
    "cc13-class-art": ["class-art-warrior", "class-art-battlemage", "class-art-archer", "class-art-assassin", "class-art-cleric", "class-art-mechanic"],
    "cc13b-class-art-battlemage": ["class-art-battlemage"],
    "cc15-buttons": ["btn-back", "btn-dice"],
    "sc02-beach-props": ["select-sunshade", "select-foliage-left", "select-foliage-right"],
    "sc03-hero-warrior": ["select-hero-warrior"], "sc03-hero-battlemage": ["select-hero-battlemage"], "sc03-hero-assassin": ["select-hero-assassin"],
    "sc04-hero-archer": ["select-hero-archer"], "sc04-hero-cleric": ["select-hero-cleric"], "sc04-hero-mechanic": ["select-hero-mechanic"],
    "sc06-cards": ["select-card-normal", "select-card-selected", "select-card-empty"],
    "sc07-ui-icons": ["select-gear", "select-tick", "select-plus", "select-delete", "select-divider-cell", "select-count-badge-cell", "select-sparkle", "select-delete-progress"],
}

# Extra rectangles cut out of a keyed cell (x, y, w, h from the cell's top-left; ChatGPT's "vung cat dac biet"), saved trimmed: the divider and
# the n/6 badge are wide pieces drawn in square 256 cells.
CROPS = {
    "select-divider-cell": ("select-divider", (8, 112, 240, 32)),
    "select-count-badge-cell": ("select-count-badge", (8, 80, 240, 96)),
}

EDGE = 5  # px around the key where edge pixels are un-mixed
PAD = 6  # transparent margin around every cut piece (no bleeding when scaled)


def newest_raw(asset):
    best, best_v = None, -1
    for p in RAW.glob(asset + "-raw-v*.png"):
        m = re.search(r"-raw-v(\d+)\.png$", p.name)
        if m and int(m.group(1)) > best_v:
            best, best_v = p, int(m.group(1))
    return best


def key(rgb, colour):
    """RGBA from RGB on a flat key. Pixels clearly the key go transparent; pixels within EDGE px of them are un-mixed:
    key share f from how far they lean to the key, alpha = 1 - f, colour = (pixel - f * key) / (1 - f), so hair / fur edges lose the
    key tint instead of keeping a coloured rim. Pixels further inside keep alpha 1 (lavender, pink ears are not eaten)."""
    from scipy import ndimage
    a = rgb.astype(np.float32)
    r, g, b = a[..., 0], a[..., 1], a[..., 2]
    if colour == GREEN:
        lean, kc = g - np.maximum(r, b), np.array([0.0, 255.0, 0.0], np.float32)
    else:
        lean, kc = np.minimum(r, b) - g, np.array([255.0, 0.0, 255.0], np.float32)
    core = lean > 120
    near = ndimage.binary_dilation(core, iterations=EDGE) & ~core
    f = np.zeros(lean.shape, np.float32)
    f[core] = 1.0
    f[near] = np.clip((lean[near] - 8.0) / 230.0, 0.0, 1.0)
    alpha = 1.0 - f
    keep = np.maximum(alpha, 1e-3)[..., None]
    col = np.clip((a - f[..., None] * kc) / keep, 0, 255)
    out = np.dstack([col, alpha * 255.0])
    out[alpha < 0.08] = 0.0
    return np.clip(out, 0, 255).astype(np.uint8)


def drop_specks(rgba, keep_ratio=0.02):
    """Clears connected bits smaller than keep_ratio of the biggest shape (key noise, stray dots)."""
    from scipy import ndimage  # local import: only needed here
    solid = rgba[..., 3] > 24
    lab, n = ndimage.label(solid, structure=np.ones((3, 3)))
    if n <= 1:
        return rgba
    sizes = ndimage.sum(solid, lab, range(1, n + 1))
    keep = np.zeros(n + 1, bool)
    keep[1:] = sizes >= sizes.max() * keep_ratio
    near = ndimage.binary_dilation(keep[lab], iterations=3)  # soft edge pixels around kept shapes stay
    out = rgba.copy()
    out[~near] = 0
    return out


def bbox(alpha, thr=24):
    ys, xs = np.nonzero(alpha > thr)
    if len(ys) == 0:
        return None
    return xs.min(), ys.min(), xs.max() + 1, ys.max() + 1


def ground_point(alpha):
    x0, y0, x1, y1 = bbox(alpha)
    band = alpha[max(y0, y1 - max(4, int((y1 - y0) * 0.12))):y1, x0:x1] > 24
    xs = np.nonzero(band)[1]
    return x0 + (xs.min() + xs.max()) * 0.5, float(y1)  # middle of the lowest band (not its centroid: a swaying middle must not move fixed feet / posts)


def check_sheet(frames, name):
    """Every frame on dark and light, side by side, with a red ground line: CHECK/check-<name>.png."""
    CHECK.mkdir(parents=True, exist_ok=True)
    w, h = frames[0].size
    s = min(1.0, 260.0 / h)
    tw, th = max(1, int(w * s)), max(1, int(h * s))
    sheet = Image.new("RGB", (tw * len(frames), th * 2), (0, 0, 0))
    for i, f in enumerate(frames):
        small = f.resize((tw, th), Image.LANCZOS)
        for row, bg in enumerate([(38, 32, 44), (236, 226, 200)]):
            tile = Image.new("RGB", (tw, th), bg)
            tile.paste(small, (0, 0), small)
            gy = int(th * 0.9)
            for x in range(0, tw, 2):
                tile.putpixel((x, min(th - 1, gy)), (230, 40, 40))
            sheet.paste(tile, (i * tw, row * th))
    sheet.save(CHECK / ("check-" + name + ".png"))


def cells_of(img, cols, rows):
    w, h = img.size
    cw, ch = w // cols, h // rows
    return [img.crop((c * cw, r * ch, (c + 1) * cw, (r + 1) * ch)) for r in range(rows) for c in range(cols)]


def build_sheet(asset, raw, colour, cols, rows, count, out_dir, out_name):
    cells = [drop_specks(key(np.asarray(c.convert("RGB")), colour)) for c in cells_of(Image.open(raw), cols, rows)[:count]]
    grounds = [ground_point(c[..., 3]) for c in cells]
    gx = float(np.median([g[0] for g in grounds]))
    gy = float(np.median([g[1] for g in grounds]))
    shifts = []
    for (x, y) in grounds:
        dx, dy = gx - x, gy - y
        dx = 0.0 if abs(dx) <= 3 else dx  # ChatGPT's normalised sheets are already exact: a raised claw / arm moving the band by a few px is not drift
        dy = 0.0 if abs(dy) <= 3 else dy
        shifts.append((int(round(np.clip(dx, -24, 24))), int(round(np.clip(dy, -24, 24)))))
    print(f"  ground points {[(round(x), round(y)) for x, y in grounds]} -> ({gx:.0f}, {gy:.0f}); shifts {shifts}")
    # union of the shifted shapes, measured from the ground point
    left = right = up = down = 0
    for c, (dx, dy) in zip(cells, shifts):
        x0, y0, x1, y1 = bbox(c[..., 3])
        left = max(left, gx - (x0 + dx)); right = max(right, (x1 + dx) - gx)
        up = max(up, gy - (y0 + dy)); down = max(down, (y1 + dy) - gy)
    half = int(np.ceil(max(left, right))) + PAD
    height = int(np.ceil(max(up / 0.9, down / 0.1))) + PAD * 2
    ground_y = int(round(height * 0.9))
    W, H = half * 2, height
    frames = []
    for c, (dx, dy) in zip(cells, shifts):
        f = Image.new("RGBA", (W, H), (0, 0, 0, 0))
        f.paste(Image.fromarray(c, "RGBA"), (int(round(half - gx)) + dx, int(round(ground_y - gy)) + dy))
        frames.append(f)
    out = Image.new("RGBA", (W * cols, H * rows), (0, 0, 0, 0))
    for i, f in enumerate(frames):
        out.paste(f, ((i % cols) * W, (i // cols) * H))
    out_dir.mkdir(parents=True, exist_ok=True)
    out.save(out_dir / (out_name + ".png"))
    check_sheet(frames, out_name)
    figure_h = int(np.ceil(up))  # shape height above the ground point, art px
    print(f"  {out_name}: cell {W}x{H}, ground at y {ground_y}, figure height {figure_h}px")
    return {"cell": [W, H], "figure": figure_h}


def trim(rgba):
    x0, y0, x1, y1 = bbox(rgba[..., 3])
    x0, y0 = max(0, x0 - PAD), max(0, y0 - PAD)
    x1, y1 = min(rgba.shape[1], x1 + PAD), min(rgba.shape[0], y1 + PAD)
    return Image.fromarray(rgba[y0:y1, x0:x1], "RGBA")


def build(asset):
    kind, colour, cols, rows, count, out_dir, out_name = ASSETS[asset]
    raw = newest_raw(asset)
    if raw is None:
        return None
    print(f"{asset}: {raw.name}")
    out_dir.mkdir(parents=True, exist_ok=True)
    if kind == "opaque":
        Image.open(raw).convert("RGB").save(out_dir / (out_name + ".png"))
        return {"size": list(Image.open(raw).size)}
    if kind == "full":
        cut = Image.fromarray(drop_specks(key(np.asarray(Image.open(raw).convert("RGB")), colour), 0.01), "RGBA")
        cut.save(out_dir / (out_name + ".png"))
        check_sheet([cut], out_name)
        print(f"  {out_name}: {cut.size[0]}x{cut.size[1]} (untrimmed)")
        return {"size": list(cut.size)}
    if kind == "sheet":
        return build_sheet(asset, raw, colour, cols, rows, count, out_dir, out_name)
    img = Image.open(raw).convert("RGB")
    pieces = cells_of(img, cols, rows)[:count] if kind in ("cells", "cellsfull") else [img]
    names = CELL_NAMES.get(asset, [out_name])
    info = {}
    done = []
    for piece, name in zip(pieces, names):
        keyed = drop_specks(key(np.asarray(piece), colour), 0.01)
        cut = Image.fromarray(keyed, "RGBA") if kind == "cellsfull" else trim(keyed)
        cut.save(out_dir / (name + ".png"))
        if name in CROPS:
            crop_name, (cx, cy, cw, ch) = CROPS[name]
            piece_cut = Image.fromarray(keyed, "RGBA").crop((cx, cy, cx + cw, cy + ch))
            a = np.asarray(piece_cut)
            (trim(a) if bbox(a[..., 3]) else piece_cut).save(out_dir / (crop_name + ".png"))
            print(f"  {crop_name}: cut {cw}x{ch} from {name}")
        done.append(cut)
        info[name] = list(cut.size)
        print(f"  {name}: {cut.size[0]}x{cut.size[1]}")
    check_sheet([d.resize(done[0].size) if len(done) > 1 else d for d in done], asset)
    return info


def main():
    wanted = sys.argv[1:] or list(ASSETS)
    summary = {}
    for a in wanted:
        r = build(a)
        if r is not None:
            summary[a] = r
    CHECK.mkdir(parents=True, exist_ok=True)
    path = CHECK / "cut-summary.json"
    old = json.loads(path.read_text()) if path.exists() else {}
    old.update(summary)
    path.write_text(json.dumps(old, indent=1))


if __name__ == "__main__":
    main()
