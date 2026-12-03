"""Warrior V6.2 weapon sets (02/12/2026): key + measure the ChatGPT production art of the 10 sword + shield sets.

Source per set: Assets/ArtLibrary/classes/warrior/trickster-v6/weapons/set-NN/src/set-NN-chatgpt-*.png = ONE image, flat key colour
(#00FF00 or #FF00FF, detected from the border), sword upright tip up on the LEFT, shield front view on the RIGHT.
Output per set (same folder): sword.png / shield.png (keyed, trimmed, full source resolution) + meta.json (handle rows, grip).

Keying: alpha from the distance to the key colour (soft 2-step ramp), flood-filled from the border only so interior key-like pixels
survive, then despill of the key channel on semi-transparent rim pixels (no halo). Sword/shield = the two largest components.
"""
import json
import os

import numpy as np
from PIL import Image
from scipy import ndimage

ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), ".."))
SETS = os.path.join(ROOT, "Assets/ArtLibrary/classes/warrior/trickster-v6/weapons")


def key_colour(rgb):
    b = np.concatenate([rgb[:4].reshape(-1, 3), rgb[-4:].reshape(-1, 3), rgb[:, :4].reshape(-1, 3), rgb[:, -4:].reshape(-1, 3)])
    return np.median(b, axis=0)


def key_alpha(rgb):
    """Alpha in [0, 1]: 0 on the key colour connected to the border, ramp over the rim."""
    k = key_colour(rgb)
    green = k[1] > k[0] and k[1] > k[2]
    r, g, b = rgb[..., 0], rgb[..., 1], rgb[..., 2]
    # keyness: how much the key channel(s) dominate the others
    keyness = (g - np.maximum(r, b)) if green else (np.minimum(r, b) - g)
    a = np.clip((140.0 - keyness) / 70.0, 0, 1)
    # only key pixels connected to the border are background
    bg = a < 0.5
    lab, _ = ndimage.label(bg)
    border = set(np.unique(np.concatenate([lab[0], lab[-1], lab[:, 0], lab[:, -1]]))) - {0}
    outside = np.isin(lab, list(border))
    near = ndimage.binary_dilation(outside, iterations=3)
    a = np.where(outside, 0.0, np.where(near, a, 1.0))
    return a, green


def despill(rgb, a, green):
    out = rgb.copy()
    rim = a < 0.999
    if green:
        out[..., 1] = np.where(rim, np.minimum(out[..., 1], np.maximum(out[..., 0], out[..., 2])), out[..., 1])
    else:  # magenta: R and B are the key channels
        lim = out[..., 1] + 0.5 * np.abs(out[..., 0] - out[..., 2])
        out[..., 0] = np.where(rim, np.minimum(out[..., 0], np.maximum(lim, out[..., 1])), out[..., 0])
        out[..., 2] = np.where(rim, np.minimum(out[..., 2], np.maximum(lim, out[..., 1])), out[..., 2])
    return out


def cut(path):
    rgb = np.array(Image.open(path).convert("RGB")).astype(np.float32)
    a, green = key_alpha(rgb)
    rgb = despill(rgb, a, green)
    lab, n = ndimage.label(ndimage.binary_dilation(a > 0.5, iterations=4))
    sizes = ndimage.sum(np.ones_like(a), lab, range(1, n + 1))
    big = [i + 1 for i in np.argsort(sizes)[::-1][:2]]
    objs = []
    for li in big:
        m = (lab == li)
        ys, xs = np.where(m & (a > 0.02))
        y0, y1, x0, x1 = ys.min(), ys.max() + 1, xs.min(), xs.max() + 1
        al = (a * m)[y0:y1, x0:x1]
        objs.append((x0, np.dstack([rgb[y0:y1, x0:x1], al * 255]).clip(0, 255).astype(np.uint8)))
    objs.sort(key=lambda o: o[0])
    sword, shield = objs[0][1], objs[1][1]
    if shield.shape[0] / shield.shape[1] > sword.shape[0] / sword.shape[1]:  # the taller-thinner one is the sword
        sword, shield = shield, sword
    return sword, shield, ("green" if green else "magenta")


def handle(sword):
    """Handle rows of an upright sword: in the lowest 32 %, the longest run of rows whose opaque width is <= 1.35 x the narrowest
    (pommel / guard are wider). Returns (top, bottom, centre_x)."""
    a = sword[..., 3] > 128
    h = a.shape[0]
    widths = a.sum(1).astype(float)
    lo = int(h * 0.55)
    seg = widths[lo:h]
    ok = (seg > 0) & (seg <= 0.55 * seg.max())  # narrower than the guard
    # longest run of near-constant width (the wrapped handle); pommel tips / guard flares change width fast
    best, run = (0, 0), []
    for i, v in enumerate(list(ok) + [False]):
        if v and (not run or abs(seg[i] - np.median(seg[run])) <= 0.2 * np.median(seg[run])):
            run.append(i)
            continue
        if run and len(run) > best[1] - best[0]:
            best = (run[0], run[-1] + 1)
        run = [i] if v else []
    t, b = lo + best[0], lo + best[1]
    xs = [np.mean(np.where(a[y])[0]) for y in range(t, b) if a[y].any()]
    return t, b, float(np.median(xs))


def main(which=None):
    for n in range(1, 11):
        if which and n not in which:
            continue
        d = os.path.join(SETS, "set-%02d" % n)
        srcs = sorted(f for f in os.listdir(os.path.join(d, "src")) if f.endswith(".png")) if os.path.isdir(os.path.join(d, "src")) else []
        if not srcs:
            print("set %d: no source" % n)
            continue
        sword, shield, key = cut(os.path.join(d, "src", srcs[-1]))
        t, b, cx = handle(sword)
        Image.fromarray(sword, "RGBA").save(os.path.join(d, "sword.png"))
        Image.fromarray(shield, "RGBA").save(os.path.join(d, "shield.png"))
        meta = {"src": srcs[-1], "key": key, "sword_size": list(sword.shape[1::-1]), "shield_size": list(shield.shape[1::-1]),
                "handle_top": t, "handle_bottom": b, "handle_x": round(cx, 1)}
        with open(os.path.join(d, "meta.json"), "w", encoding="utf-8") as fh:
            json.dump(meta, fh, indent=1)
        print("set %d:" % n, meta)


if __name__ == "__main__":
    import sys
    main([int(x) for x in sys.argv[1:]] or None)
