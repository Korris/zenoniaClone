"""Head-locked fit of the ChatGPT bald bodies of the other classes (Trickster modular idle, 29/11/2026;
Tools/build-class-trickster-modular-skin.py `fit`).

Every class shares the Warrior's LOCKED head master (docs/sprite-rules.md rule 9): the class body is drawn by ChatGPT over the Warrior's bald
blank-face body (trickster_class_idle_refs), then each Dir8 figure is placed so its HEAD lands on the Warrior head of the same row:
  scale k + offset searched to maximise the IoU of the head silhouette (skull top -> chin band) with the Warrior's head,
  then the legs below the waist are stretched / squeezed so the soles land on the shared feet line (head and torso untouched).
So the Warrior head anchors (body.json `head`) are reused unchanged and every Paper Doll V3 hair / face sheet fits with no new art.
Keying: Tools/trickster_paperdoll_key.key_layers (flood fill from the border + enclosed key regions + matte / despill; no global threshold).
"""
import json
import os

import numpy as np
from PIL import Image
from scipy import ndimage

import trickster_paperdoll_key as pkey

ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), ".."))
W_BODY = os.path.join(ROOT, "Assets/Resources/Sprites/classes/warrior/body/trickster-modular/idle.png")
W_JSON = os.path.join(ROOT, "Assets/Resources/Data/classes/warrior/test-skins/trickster-modular/body.json")
WAIST = 0.56  # fraction of the figure (skull top -> soles) where the leg stretch starts


def warrior_master():
    """(8 Warrior bald blank-face cells, body.json dict): the locked head master, read only."""
    with open(W_JSON, encoding="utf-8") as fh:
        b = json.load(fh)
    s = np.array(Image.open(W_BODY).convert("RGBA"))
    return [s[i * b["cellH"]:(i + 1) * b["cellH"]] for i in range(8)], b


def key_rgba(path):
    """RGBA of a ChatGPT image on flat #FF00FF or #00FF00 (flood-fill key, matte, despill), loose crumbs dropped."""
    rgb = np.array(Image.open(path).convert("RGB"))
    a, col, _, _ = pkey.key_layers(rgb)
    rgba = pkey.to_rgba(a, col)
    rgba, _ = pkey.drop_small(rgba, 40)
    return rgba


def drop_key_hue(cell, key):
    """Pixels still of the class's key hue after keying (enclosed specks smaller than the key's MIN_HOLE, e.g. 13 px of green on the
    Wizard's back) -> the mean colour of their solid neighbours (cleared only when none). Only the key the class was drawn on (no class design uses its own key hue)."""
    r, g, b = [cell[..., i].astype(int) for i in range(3)]
    if key == "green":
        bad = (g > r + 60) & (g > b + 60)
    else:
        bad = (r > g + 90) & (b > g + 90) & (abs(r - b) < 40) & (r > 190)
    bad &= cell[..., 3] > 0
    out = cell.copy()
    good = (~bad) & (cell[..., 3] > 200)
    for y, x in zip(*np.where(bad)):  # few px: take the mean colour of the solid non-key neighbours (no pinhole), else clear
        y0, y1, x0, x1 = max(0, y - 2), y + 3, max(0, x - 2), x + 3
        m = good[y0:y1, x0:x1]
        if m.any():
            out[y, x, :3] = cell[y0:y1, x0:x1, :3][m].mean(0)
        else:
            out[y, x, 3] = 0
    return out, int(bad.sum())


def figures(path, count):
    """The `count` largest figures of an image, left to right, each cropped to its bbox (small pieces near a figure join it)."""
    rgba = key_rgba(path)
    solid = rgba[..., 3] > 128
    lab, n = ndimage.label(ndimage.binary_dilation(solid, iterations=6))
    sizes = ndimage.sum(solid, lab, range(1, n + 1))
    keep = np.argsort(sizes)[::-1][:count] + 1
    if len(keep) < count:
        raise SystemExit("%s: found %d figures, want %d" % (path, len(keep), count))
    boxes = []
    for i in keep:
        ys, xs = np.where((lab == i) & (rgba[..., 3] > 8))
        boxes.append((xs.min(), ys.min(), xs.max() + 1, ys.max() + 1, i))
    out = []
    for x0, y0, x1, y1, i in sorted(boxes):
        f = rgba[y0:y1, x0:x1].copy()
        f[lab[y0:y1, x0:x1] != i] = 0
        out.append(f)
    return out


def resize(rgba, k):
    h, w = rgba.shape[:2]
    return np.array(Image.fromarray(rgba, "RGBA").resize((max(1, round(w * k)), max(1, round(h * k))), Image.LANCZOS))


def skull(rgba):
    """(cx, top, width) of the bald skull: widest opaque run in the top 30 % of the figure (ears included, as on the master), the run
    being the contiguous span through the crown's x (so a quiver / arrows / staff next to the head do not count)."""
    a = rgba[..., 3] > 128
    ys = np.where(a.any(1))[0]
    y0, h = ys.min(), ys.max() - ys.min() + 1
    top_xs = np.where(a[y0:y0 + 6].any(0))[0]
    cx0 = int(np.median(top_xs))
    best = (0, float(cx0))
    for y in range(y0, y0 + int(0.30 * h)):
        if not a[y, cx0]:
            continue
        l = cx0
        while l > 0 and a[y, l - 1]:
            l -= 1
        r = cx0
        while r < a.shape[1] - 1 and a[y, r + 1]:
            r += 1
        if r - l + 1 > best[0]:
            best = (r - l + 1, (l + r) / 2.0)
    return best[1], float(y0), float(best[0])


def head_band(cell, anchor):
    """Rows / columns of the master head: skull top to the chin (anchor y + 0.55 skull width), anchor x +- 0.75 skull width."""
    cx, top, w = skull(cell)
    ax, ay = anchor
    return int(top) - 4, int(ay + 0.55 * w), int(ax - 0.75 * w), int(ax + 0.75 * w)


def place(fig, x, y, H, W):
    cell = np.zeros((H, W, 4), np.uint8)
    h, w = fig.shape[:2]
    xs0, xs1, ys0, ys1 = max(0, x), min(W, x + w), max(0, y), min(H, y + h)
    if xs1 > xs0 and ys1 > ys0:
        cell[ys0:ys1, xs0:xs1] = fig[ys0 - y:ys1 - y, xs0 - x:xs1 - x]
    return cell


def head_iou(cell, master, band):
    y0, y1, x0, x1 = band
    a = cell[y0:y1, x0:x1, 3] > 128
    b = master[y0:y1, x0:x1, 3] > 128
    return (a & b).sum() / float(max(1, (a | b).sum()))


def fit_head(fig, master, anchor):
    """(scaled fig, x, y, k, iou): the figure placed so its head matches the master head of this row."""
    H, W = master.shape[:2]
    band = head_band(master, anchor)
    mcx, mtop, mw = skull(master)
    fcx, ftop, fw = skull(fig)
    k0 = mw / fw
    best = None
    for k in np.arange(k0 * 0.94, k0 * 1.0601, k0 * 0.01):
        f = resize(fig, k)
        cx, top, _ = skull(f)
        bx, by = int(round(mcx - cx)), int(round(mtop - top))
        for dy in range(-6, 7, 2):
            for dx in range(-6, 7, 2):
                sc = head_iou(place(f, bx + dx, by + dy, H, W), master, band)
                if best is None or sc > best[4]:
                    best = (f, bx + dx, by + dy, k, sc)
    f, x0, y0, k, _ = best
    for dy in (-1, 0, 1):
        for dx in (-1, 0, 1):
            sc = head_iou(place(f, x0 + dx, y0 + dy, H, W), master, band)
            if sc > best[4]:
                best = (f, x0 + dx, y0 + dy, k, sc)
    return best


def legs_to_feet(fig, y, feet_y):
    """Figure placed at row y: rows below WAIST stretched / squeezed so its soles land on feet_y (head and torso untouched)."""
    h = fig.shape[0]
    target = feet_y - y + 1
    if abs(target - h) < 1:
        return fig
    wy = int(h * WAIST)
    low = np.array(Image.fromarray(fig[wy:], "RGBA").resize((fig.shape[1], max(1, target - wy)), Image.LANCZOS))
    return np.concatenate([fig[:wy], low], axis=0)


def fit_class(figs):
    """figs = 8 Dir8 figures (None = not drawn: nearest drawn dir is NOT substituted, the caller decides).
    Returns (cells, anchors, log): cells in the Warrior cell size, anchors = the Warrior head anchors."""
    master, b = warrior_master()
    anchors = [(h["x"], h["y"]) for h in sorted(b["head"], key=lambda h: h["dir"])]
    H, W, feet = b["cellH"], b["cellW"], b["feetY"]
    cells, log = [None] * 8, []
    for d in range(8):
        if figs[d] is None:
            continue
        f, x, y, k, iou = fit_head(figs[d], master[d], anchors[d])
        sole = y + f.shape[0] - 1
        f2 = legs_to_feet(f, y, feet)
        cells[d] = place(f2, x, y, H, W)
        log.append("dir %d: scale %.3f head IoU %.3f at (%d, %d), soles %d -> %d (legs x%.3f)"
                   % (d, k, iou, x, y, sole, feet, (f2.shape[0] - int(f.shape[0] * WAIST)) / max(1.0, f.shape[0] - int(f.shape[0] * WAIST))))
    return cells, anchors, b, log
