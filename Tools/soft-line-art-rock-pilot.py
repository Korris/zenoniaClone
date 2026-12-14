"""Soft Line Art V2.0 PILOT (14/12/2026, ChatGPT: docs/reference/art-direction/soft-cel-demo/soft-line-art-question-chatgpt.txt): the big rock
cluster right of the Warrior start in Sunshore Beach 1 (ground chunk r0c1, world px ~1660-2140 x 540-830), `--soft-cel` twin only.

Rocks are painted into the ground chunk with a ~10 px dark outline. Per ChatGPT: outer line 30-40 % thinner, thick / thin following the light
(sun from the top right: lit side thinner, shadow side thicker), material colour (#89636A lit rock, #624651 shadow rock), outer contrast -20 %,
inner lines -30 % contrast, no blur. The outer part of the line is given back to the sand (cv2 inpaint from the sand around it, 1 px soft edge),
so each rock shrinks by ~1-4 px, its inside is untouched.

  python Tools/soft-line-art-rock-pilot.py [--thin 0.35] [--out PATH]      the pilot cluster only
  python Tools/soft-line-art-rock-pilot.py world [--overlay PATH]          V7.1 rollout on every rock of the 40 Beach 1 ground chunks
The untouched soft-cel chunk is kept once in Assets/ArtLibrary/soft-cel-demo/ground-before-line-pilot/ and always read from there.
"""
import os
import sys
import shutil
import numpy as np
import cv2
from PIL import Image
from scipy import ndimage

REPO = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
CHUNK = 'Sprites/village/tiles/sunshore-beach1-ground-r0c1.png'
TWIN = os.path.join(REPO, 'Assets/Resources/SoftCel', CHUNK)
KEEP = os.path.join(REPO, 'Assets/ArtLibrary/soft-cel-demo/ground-before-line-pilot/sunshore-beach1-ground-r0c1.png')
CX0 = 1440                                   # chunk r0c1 origin in world px
WIN = (1600, 520, 2170, 850)                 # world px window of the cluster (objects must lie fully inside)
LIGHT = np.array([0.6, -0.8])                # (x, y image coords): sun from the top right
LIT_LINE = np.array([0x89, 0x63, 0x6A]) / 255.0
SHADE_LINE = np.array([0x62, 0x46, 0x51]) / 255.0


def lum(rgb):
    return rgb @ np.array([.299, .587, .114])


def soften_rocks(win, keep, line, L, thin=0.35, ss=4):
    """V7.1 line pass on the rocks in `keep` (bool mask of whole rock objects) of an RGB window; returns the new window."""
    obj = ndimage.gaussian_filter(keep.astype(float), 1.2) > .5   # smooth the thresholded rim (no stair steps)
    # signed depth from a supersampled mask -> sub-pixel rim, anti-aliased by coverage below
    up = ndimage.zoom(ndimage.gaussian_filter(keep.astype(float), 1.2), ss, order=1) > .5
    d_in = ndimage.zoom(ndimage.distance_transform_edt(up) - ndimage.distance_transform_edt(~up), 1.0 / ss, order=1) / ss
    d_in = d_in[:obj.shape[0], :obj.shape[1]]
    # outer line = line pixels connected to the rim; its local width = depth where the line ends
    outer = line & obj & (d_in < 16)
    width = ndimage.grey_dilation(np.where(outer, d_in, 0), size=9)
    width = ndimage.median_filter(width, size=15)
    width = ndimage.gaussian_filter(width, 6)                 # a smooth field: the new rim must not wobble
    # outward normal from the smoothed rock mask -> light factor (+1 lit side, -1 shadow side)
    sm = ndimage.gaussian_filter(obj.astype(float), 4)
    gy, gx = np.gradient(sm)
    nrm = np.stack([-gx, -gy], -1)
    nrm /= np.maximum(np.linalg.norm(nrm, axis=-1, keepdims=True), 1e-6)
    lit = np.clip(nrm @ LIGHT, -1, 1)
    lit = ndimage.gaussian_filter(lit, 6)
    # ground under the removed rim: colour of the NEAREST real ground pixel (>= 3 px out), lightly smoothed, so sand stays sand and the
    # cast shadow stays shadow (V7.1, ChatGPT: never default the removed rim to sand)
    d_out = ndimage.distance_transform_edt(~obj)
    src = (~obj) & (d_out > 3)
    _, (iy, ix) = ndimage.distance_transform_edt(~src, return_indices=True)
    sand = win[iy, ix]
    sand = np.stack([ndimage.gaussian_filter(sand[..., c], 1.2) for c in range(3)], -1)
    # contact with the cast shadow (rock foot): cut at most 0.5 px there, 3 px protection band (V7.1)
    ls = lum(sand)
    contact = ndimage.grey_dilation((ls < ndimage.gaussian_filter(ls, 25) - 0.06).astype(float), size=7) > 0   # darker than the ground around = cast shadow
    contact = ndimage.gaussian_filter(contact.astype(float), 2)
    remove = width * thin * (1 + 0.45 * lit)                  # lit side ~50 % thinner, shadow side ~20 %
    remove = np.minimum(remove, np.maximum(width - 2.5, 0))   # never thinner than 2.5 px
    remove = remove * (1 - contact) + np.minimum(remove, 0.5) * contact
    gone = obj & (d_in <= remove)
    # anti-aliased edge between the new rim and the sand (coverage of the sub-pixel rim)
    edge_a = np.clip(d_in - remove + .5, 0, 1) * obj
    # old anti-alias fringe + line specks left outside the new rim: replaced only as far as they are darker than the sand there
    specks = line & ~obj & (d_out <= 8)
    dk, nd = ndimage.label((L < 0.6) & ~obj & (d_out > 1.5) & (d_out <= 14))   # tiny dark crumbs between rocks (old anti-alias)
    if nd:
        sz = ndimage.sum(np.ones_like(L), dk, range(1, nd + 1))
        specks |= np.isin(dk, 1 + np.nonzero(sz <= 12)[0])
    fringe = ((~obj) & (d_out <= 2.5)) | ndimage.binary_dilation(specks, iterations=1)
    fr_a = np.clip((lum(sand) - L) / 0.12, 0, 1) * fringe
    res = win.copy()
    # recolour the remaining outer line: material colour by side, contrast -20 % (blend 0.2 toward the rock face colour beside it)
    ol = outer & ~gone
    t = (lit[..., None] + 1) / 2
    mat = SHADE_LINE * (1 - t) + LIT_LINE * t
    newline = mat * 0.8 + win * 0.2                           # material colour, a little of the painted line kept (no flat sticker band)
    res = np.where(ol[..., None], newline, res)
    # inner lines (cracks between faces): contrast -30 % toward the face colour around them
    inner = line & obj & ~outer
    base = ndimage.median_filter(win, size=(9, 9, 1))
    res = np.where(inner[..., None], win + (base - win) * 0.30, res)
    # composite: sand where the rim was removed, AA edge
    a = edge_a[..., None]
    res = np.where(obj[..., None], res * a + sand * (1 - a), win * (1 - fr_a[..., None]) + sand * fr_a[..., None])
    return res, obj, width, remove, outer, lit


def run(thin=0.35, out=None):
    if not os.path.exists(KEEP):
        os.makedirs(os.path.dirname(KEEP), exist_ok=True)
        shutil.copyfile(TWIN, KEEP)
    rgba = np.asarray(Image.open(KEEP).convert('RGBA')).astype(np.float64) / 255
    x0, y0, x1, y1 = WIN[0] - CX0, WIN[1], WIN[2] - CX0, WIN[3]
    win = rgba[y0:y1, x0:x1, :3].copy()
    L = lum(win)
    line = L < 0.40                                           # dark outline + inner lines (~0.3); cast shadows on sand stay above
    obj = ndimage.binary_fill_holes(line)                     # rock = everything enclosed by its outline
    lab, n = ndimage.label(obj)
    keep = np.zeros_like(obj)
    for i in range(1, n + 1):                                 # whole objects only, not cut by the window, not specks
        ys, xs = np.nonzero(lab == i)
        if len(ys) > 60 and ys.min() > 2 and xs.min() > 2 and ys.max() < obj.shape[0] - 3 and xs.max() < obj.shape[1] - 3:
            keep |= lab == i
    res, obj, width, remove, outer, lit = soften_rocks(win, keep, line, L, thin)
    out_rgba = rgba.copy()
    out_rgba[y0:y1, x0:x1, :3] = res
    dst = out or TWIN
    Image.fromarray((np.clip(out_rgba, 0, 1) * 255 + .5).astype(np.uint8), 'RGBA').save(dst, optimize=True)
    print('rocks %d, outer line width median %.1f px, removed median %.1f px (lit %.1f / shadow %.1f) -> %s' % (
        ndimage.label(obj)[1], np.median(width[outer]), np.median(remove[outer]),
        np.median(remove[outer & (lit > .3)]) if (outer & (lit > .3)).any() else 0,
        np.median(remove[outer & (lit < -.3)]) if (outer & (lit < -.3)).any() else 0, dst))
    return dst

TILES = os.path.join(REPO, 'Assets/Resources/SoftCel/Sprites/village/tiles')
KEEP_DIR = os.path.dirname(KEEP)
CW, CH, MARGIN = 1440, 960, 420
# not rock although their shaded sides are rock-coloured (world px x0, y0, x1, y1): shipwreck + whale bones, the wooden bridge
NOT_ROCK = [(1700, 950, 3250, 1520), (5170, 3380, 5900, 3720)]


def _chunk(r, c, src_dir):
    p = os.path.join(src_dir, 'sunshore-beach1-ground-r%dc%d.png' % (r, c))
    return np.asarray(Image.open(p).convert('RGBA')).astype(np.float64) / 255 if os.path.exists(p) else None


def is_rock(comp, win, line):
    """Rock faces (green grass pixels ignored): warm tan with mauve shade (measured 14/12: rocks B/R 0.52-0.55, G/R 0.73, mauve 12-35 %;
    shipwreck wood B/R 0.39, bones G/R 0.89, bridge G/R 0.83, all < 4 % mauve). Every object shares the same mauve-brown outline, so the
    outline cannot tell them apart."""
    f = win[comp & ~line]
    f = f[~(f[:, 1] > f[:, 0])]
    if len(f) < 40:
        return False
    m = np.median(f, 0)
    mauve = (f[:, 2] >= f[:, 1] * 0.95).mean()
    return 0.45 <= m[2] / m[0] <= 0.65 and 0.62 <= m[1] / m[0] <= 0.80 and mauve >= 0.08


def select_rocks(win, line):
    """Rock mask without object filling (rock chains run for whole chunks and touch wood, bridges, grass): split the window into the cells
    between dark lines; rock faces are cells coloured like rock (tan, B/R 0.45-0.66, G/R 0.62-0.79, not dark), cream tops
    and mauve shade cells join when they touch a rock face; the rock = those cells + the dark lines within 12 px of them. Big cells, green, blue
    (water) and wood-coloured (B/R < 0.42) cells are not rock."""
    cells, n = ndimage.label(~line)
    if not n:
        return np.zeros_like(line)
    idx = np.arange(1, n + 1)
    area = ndimage.sum(np.ones(line.shape), cells, idx)
    med = np.stack([ndimage.median(win[..., c], cells, idx) for c in range(3)], -1)
    r, g, b = med[:, 0], med[:, 1], med[:, 2]
    br, gr = b / np.maximum(r, 1e-4), g / np.maximum(r, 1e-4)
    lumc = med @ np.array([.299, .587, .114])
    warm = (r >= g) & (r > b)
    # measured 14/12: rock face 227,164,123 (B/R .54 G/R .72), sand 247,202,131 (G/R .82), wood 244,182,90 (B/R .37), wood shade 153,104,92 (dark)
    core = (area >= 30) & (area < 250000) & warm & (br >= 0.45) & (br <= 0.66) & (gr >= 0.62) & (gr <= 0.805) & (lumc > 0.5)
    join = (area >= 10) & (area < 6000) & warm & (((br > 0.66) & (gr > 0.79) & (lumc > 0.75)) | (b >= g * 0.95))   # cream tops, mauve shade
    rock = np.isin(cells, idx[core])
    near = ndimage.binary_dilation(rock, iterations=10)
    cr_ids = np.unique(cells[near & np.isin(cells, idx[join])])
    rock |= np.isin(cells, cr_ids[cr_ids > 0])
    rock |= line & ndimage.binary_dilation(rock, iterations=12)
    return ndimage.binary_opening(rock, iterations=1) | (rock & line)


def world(thin=0.35, overlay=None):
    """Every rock of the Beach 1 ground (40 chunks) from the pre-pilot copies; each chunk is processed in a window with a 420 px margin so a
    rock crossing a chunk edge is seen whole. Rocks are picked per cell by colour (select_rocks), minus the NOT_ROCK boxes; --overlay writes a
    check picture (green = treated, red = other dark-outlined objects left alone)."""
    os.makedirs(KEEP_DIR, exist_ok=True)
    for r in range(8):
        for c in range(5):
            n = 'sunshore-beach1-ground-r%dc%d.png' % (r, c)
            if not os.path.exists(os.path.join(KEEP_DIR, n)):
                shutil.copyfile(os.path.join(TILES, n), os.path.join(KEEP_DIR, n))
    ov = Image.new('RGB', (CW * 5 // 4, CH * 8 // 4)) if overlay else None
    for r in range(8):
        for c in range(5):
            x0, y0 = max(0, c * CW - MARGIN), max(0, r * CH - MARGIN)
            x1, y1 = min(5 * CW, (c + 1) * CW + MARGIN), min(8 * CH, (r + 1) * CH + MARGIN)
            big = np.zeros((y1 - y0, x1 - x0, 4))
            for rr in range(y0 // CH, (y1 - 1) // CH + 1):
                for cc in range(x0 // CW, (x1 - 1) // CW + 1):
                    ch = _chunk(rr, cc, KEEP_DIR)
                    gx0, gy0 = cc * CW, rr * CH
                    sx0, sy0 = max(x0, gx0), max(y0, gy0)
                    sx1, sy1 = min(x1, gx0 + CW), min(y1, gy0 + CH)
                    big[sy0 - y0:sy1 - y0, sx0 - x0:sx1 - x0] = ch[sy0 - gy0:sy1 - gy0, sx0 - gx0:sx1 - gx0]
            win = big[..., :3]
            L = lum(win)
            line = L < 0.40
            keep = select_rocks(win, line)
            for bx0, by0, bx1, by1 in NOT_ROCK:
                keep[max(0, by0 - y0):max(0, by1 - y0), max(0, bx0 - x0):max(0, bx1 - x0)] = False
            obj = ndimage.binary_fill_holes(line)
            res, *_ = soften_rocks(win, keep, line, L, thin, ss=2)
            cx0, cy0 = c * CW - x0, r * CH - y0
            out = _chunk(r, c, KEEP_DIR).copy()
            out[..., :3] = res[cy0:cy0 + CH, cx0:cx0 + CW]
            Image.fromarray((np.clip(out, 0, 1) * 255 + .5).astype(np.uint8), 'RGBA').save(os.path.join(TILES, 'sunshore-beach1-ground-r%dc%d.png' % (r, c)), optimize=True)
            if ov is not None:
                vis = out[..., :3].copy()
                k = keep[cy0:cy0 + CH, cx0:cx0 + CW]
                rej = obj[cy0:cy0 + CH, cx0:cx0 + CW] & ~k
                vis[k] = vis[k] * .6 + np.array([0, .4, 0])
                vis[rej] = vis[rej] * .6 + np.array([.4, 0, 0])
                ov.paste(Image.fromarray((vis * 255).astype(np.uint8)).resize((CW // 4, CH // 4)), (c * CW // 4, r * CH // 4))
            print('r%dc%d rocks %d' % (r, c, ndimage.label(keep[cy0:cy0 + CH, cx0:cx0 + CW])[1]), flush=True)
    if ov is not None:
        ov.save(overlay)


if __name__ == '__main__':
    a = sys.argv[1:]
    if a and a[0] == 'world':
        world(overlay=a[a.index('--overlay') + 1] if '--overlay' in a else None)
        sys.exit(0)
    run(float(a[a.index('--thin') + 1]) if '--thin' in a else 0.35, a[a.index('--out') + 1] if '--out' in a else None)
